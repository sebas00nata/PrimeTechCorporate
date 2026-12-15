-- =====================================================================
-- Teste das contas (002). Colar no SQL Editor e carregar em Run.
-- Corre dentro de uma transação que é desfeita no fim: não deixa nada na base de dados.
-- Resultado certo: "Success. No rows returned". Se algo falhar, aparece um erro "FALHOU: …".
-- =====================================================================
begin;

-- Duas contas de teste (A escolheu Gratuito, B escolheu Premium).
insert into auth.users (id, email, raw_user_meta_data) values
	('00000000-0000-4000-a000-00000000000a', 'teste-a@example.com', '{"nome": "Ana Teste", "plano": "gratuito"}'),
	('00000000-0000-4000-a000-00000000000b', 'teste-b@example.com', '{"nome": "Bruno Teste", "plano": "premium"}');

-- Uma conta que tenta escolher o próprio cargo no registo (não pode).
insert into auth.users (id, email, raw_user_meta_data) values
	('00000000-0000-4000-a000-00000000000d', 'teste-d@example.com', '{"nome": "Duarte Teste", "cargo": "CEO"}');

-- Uma conta de condutor não ganha perfil.
insert into auth.users (id, email, raw_user_meta_data) values
	('00000000-0000-4000-a000-0000000000c1', '123@condutores.busstrack.invalid', '{}');

do $$
begin
	if (select nome from public.perfis where id = '00000000-0000-4000-a000-00000000000a') is distinct from 'Ana Teste' then
		raise exception 'FALHOU: o perfil da A não foi criado com o nome dos metadados';
	end if;
	if (select experiencia_ate from public.perfis where id = '00000000-0000-4000-a000-00000000000a') is not null then
		raise exception 'FALHOU: a A (Gratuito) não devia ter experiência Premium';
	end if;
	if abs(extract(epoch from (select experiencia_ate from public.perfis where id = '00000000-0000-4000-a000-00000000000b') - (now() + interval '7 days'))) > 5 then
		raise exception 'FALHOU: o B (Premium) devia ter 7 dias de experiência';
	end if;
	if (select plano from public.perfis where id = '00000000-0000-4000-a000-00000000000b') <> 'gratuito' then
		raise exception 'FALHOU: o plano guardado do B devia continuar gratuito';
	end if;
	if (select cargo from public.perfis where id = '00000000-0000-4000-a000-00000000000d') is not null then
		raise exception 'FALHOU: o cargo não pode vir dos dados do registo';
	end if;
	if exists (select 1 from public.perfis where id = '00000000-0000-4000-a000-0000000000c1') then
		raise exception 'FALHOU: a conta de condutor não devia ter perfil';
	end if;
end $$;

-- ---------- cargos: só no SQL Editor (dono da base de dados) ----------
do $$
begin
	perform public.dar_cargo('Bruno Teste', 'CEO', true);
	if (select cargo from public.perfis where id = '00000000-0000-4000-a000-00000000000b') is distinct from 'CEO' then
		raise exception 'FALHOU: dar_cargo não pôs o cargo';
	end if;
	if not exists (select 1 from public.administradores where utilizador_id = '00000000-0000-4000-a000-00000000000b') then
		raise exception 'FALHOU: dar_cargo devia pôr o B nos administradores';
	end if;
	-- Repetir não dá erro nem duplica.
	perform public.dar_cargo('Bruno Teste', 'CEO', true);

	-- Nome que não existe: erro claro.
	begin
		perform public.dar_cargo('Ninguém Assim', 'CEO', true);
		raise exception 'FALHOU: dar_cargo aceitou um nome que não existe';
	exception when raise_exception then
		if sqlerrm <> 'conta_nao_encontrada' then raise; end if;
	end;

	-- Dois perfis com o mesmo nome: recusa (não adivinha qual é).
	update public.perfis set nome = 'Duarte Teste' where id = '00000000-0000-4000-a000-00000000000a';
	begin
		perform public.dar_cargo('Duarte Teste', 'CEO', false);
		raise exception 'FALHOU: dar_cargo aceitou um nome repetido';
	exception when raise_exception then
		if sqlerrm <> 'nome_repetido' then raise; end if;
	end;
	update public.perfis set nome = 'Ana Teste' where id = '00000000-0000-4000-a000-00000000000a';
end $$;

-- ---------- como o B ----------
set local role authenticated;
select set_config('request.jwt.claims', '{"sub": "00000000-0000-4000-a000-00000000000b", "role": "authenticated"}', true);

do $$
begin
	if (select plano from public.meu_perfil()) <> 'premium' then
		raise exception 'FALHOU: durante a experiência, meu_perfil() devia dizer premium';
	end if;
	if (select cargo from public.meu_perfil()) is distinct from 'CEO' then
		raise exception 'FALHOU: meu_perfil() devia mostrar o cargo do B';
	end if;
	if not public.e_admin() then
		raise exception 'FALHOU: o B (CEO) devia ser administrador';
	end if;
	-- Nenhum cliente dá cargos, nem a si próprio.
	begin
		perform public.dar_cargo('Bruno Teste', 'Diretor', false);
		raise exception 'FALHOU: uma conta conseguiu chamar dar_cargo';
	exception when insufficient_privilege then null;
	end;
end $$;

-- ---------- como a A ----------
select set_config('request.jwt.claims', '{"sub": "00000000-0000-4000-a000-00000000000a", "role": "authenticated"}', true);

do $$
declare
	c1 text;
	c2 text;
	ficaram text[];
begin
	-- O plano não se muda pelo cliente.
	begin
		update public.perfis set plano = 'premium' where id = auth.uid();
		raise exception 'FALHOU: a A conseguiu mudar o próprio plano';
	exception when insufficient_privilege then null;
	end;

	-- O cargo também não.
	begin
		update public.perfis set cargo = 'CEO' where id = auth.uid();
		raise exception 'FALHOU: a A conseguiu dar a si própria um cargo';
	exception when insufficient_privilege then null;
	end;
	if (select cargo from public.meu_perfil()) is not null then
		raise exception 'FALHOU: a A não devia ter cargo';
	end if;

	-- O nome muda-se.
	update public.perfis set nome = 'Ana' where id = auth.uid();
	if (select nome from public.perfis where id = auth.uid()) <> 'Ana' then
		raise exception 'FALHOU: a A não conseguiu mudar o nome';
	end if;

	if (select plano from public.meu_perfil()) <> 'gratuito' then
		raise exception 'FALHOU: a A devia ter plano gratuito';
	end if;

	-- Não vê o perfil do B.
	if exists (select 1 from public.perfis where id = '00000000-0000-4000-a000-00000000000b') then
		raise exception 'FALHOU: a A vê o perfil do B';
	end if;

	-- Favoritas: linhas desconhecidas são ignoradas.
	ficaram := public.guardar_favoritas(array['901', '999']);
	if ficaram <> array['901'] then
		raise exception 'FALHOU: guardar_favoritas devia devolver {901}, devolveu %', ficaram;
	end if;
	ficaram := public.guardar_favoritas(array['903', '942']);
	if ficaram <> array['903', '942'] then
		raise exception 'FALHOU: guardar_favoritas devia substituir a lista, devolveu %', ficaram;
	end if;
	if public.as_minhas_favoritas() <> array['903', '942'] then
		raise exception 'FALHOU: as_minhas_favoritas devia devolver {903,942}, devolveu %', public.as_minhas_favoritas();
	end if;

	-- Códigos: diferentes, com 43 caracteres.
	c1 := public.criar_codigo_app();
	c2 := public.criar_codigo_app();
	if c1 = c2 or length(c1) <> 43 or c1 !~ '^[A-Za-z0-9_-]{43}$' then
		raise exception 'FALHOU: códigos inválidos (% / %)', c1, c2;
	end if;
	perform set_config('teste.codigo', c1, true);

	-- A tabela dos códigos não se lê.
	begin
		perform 1 from public.codigos_app;
		raise exception 'FALHOU: a A conseguiu ler codigos_app';
	exception when insufficient_privilege then null;
	end;

	-- trocar_codigo_app é só para o servidor.
	begin
		perform public.trocar_codigo_app(c1);
		raise exception 'FALHOU: a A conseguiu chamar trocar_codigo_app';
	exception when insufficient_privilege then null;
	end;

	-- Mais de 5 códigos no mesmo minuto: recusado.
	perform public.criar_codigo_app();
	perform public.criar_codigo_app();
	perform public.criar_codigo_app();
	begin
		perform public.criar_codigo_app();
		raise exception 'FALHOU: o 6.º código no mesmo minuto devia ser recusado';
	exception when raise_exception then
		if sqlerrm <> 'demasiados_codigos' then raise; end if;
	end;
end $$;

-- ---------- como o B outra vez: não vê as favoritas da A ----------
select set_config('request.jwt.claims', '{"sub": "00000000-0000-4000-a000-00000000000b", "role": "authenticated"}', true);
do $$
begin
	if exists (select 1 from public.favoritas) or public.as_minhas_favoritas() <> '{}' then
		raise exception 'FALHOU: o B vê as favoritas da A';
	end if;
end $$;

-- ---------- quem não tem sessão ----------
set local role anon;
select set_config('request.jwt.claims', '{"role": "anon"}', true);
do $$
begin
	-- Sem permissão nenhuma (o normal nos projetos novos) ou sem linhas: as duas servem.
	begin
		if exists (select 1 from public.perfis) or exists (select 1 from public.favoritas) then
			raise exception 'FALHOU: quem não tem sessão vê perfis ou favoritas';
		end if;
	exception when insufficient_privilege then null;
	end;
	begin
		perform public.criar_codigo_app();
		raise exception 'FALHOU: quem não tem sessão conseguiu criar um código';
	exception when insufficient_privilege then null;
	end;
end $$;

-- ---------- como o servidor (Edge Function) ----------
reset role;
insert into public.codigos_app (hash, utilizador_id, expira_em)
values (encode(extensions.digest('codigo-velho', 'sha256'), 'hex'), '00000000-0000-4000-a000-00000000000a', now() - interval '1 second');

set local role service_role;
do $$
begin
	if public.trocar_codigo_app(current_setting('teste.codigo')) is distinct from '00000000-0000-4000-a000-00000000000a'::uuid then
		raise exception 'FALHOU: trocar_codigo_app devia devolver a conta da A';
	end if;
	if public.trocar_codigo_app(current_setting('teste.codigo')) is not null then
		raise exception 'FALHOU: o mesmo código serviu duas vezes';
	end if;
	if public.trocar_codigo_app('codigo-velho') is not null then
		raise exception 'FALHOU: um código expirado foi aceite';
	end if;
	if public.trocar_codigo_app('nao-existe') is not null then
		raise exception 'FALHOU: um código inventado foi aceite';
	end if;
end $$;

reset role;
rollback;
