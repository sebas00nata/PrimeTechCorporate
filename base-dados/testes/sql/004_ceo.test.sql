-- =====================================================================
-- Teste do Painel do CEO (004). Colar no SQL Editor e carregar em Run.
-- Corre dentro de uma transação que é desfeita no fim: não deixa nada na base de dados.
-- Resultado certo: sem erros (aparece só a última linha de resultados).
-- Se algo falhar, aparece um erro "FALHOU: …".
-- =====================================================================
begin;

-- Ajuda: corre um comando e confirma que dá o erro esperado.
-- "sem_permissao" também aceita "permission denied" (quem não tem sessão nem chega à função).
create function pg_temp.espera_erro(comando text, esperado text) returns void
language plpgsql as $$
begin
	begin
		execute comando;
	exception when others then
		if sqlerrm = esperado or (esperado = 'sem_permissao' and sqlstate = '42501') then
			return;
		end if;
		raise exception 'FALHOU: "%" deu "%" (esperado "%")', comando, sqlerrm, esperado;
	end;
	raise exception 'FALHOU: "%" devia dar "%"', comando, esperado;
end;
$$;

-- Ajuda: mudar de conta.
create function pg_temp.como(conta uuid) returns void
language plpgsql as $$
begin
	perform set_config('request.jwt.claims', json_build_object('sub', conta, 'role', 'authenticated')::text, true);
end;
$$;

-- Contas de teste: C (CEO), A (administrador sem cargo), P (Premium em experiência), Q (nome esquisito).
insert into auth.users (id, email, raw_user_meta_data, last_sign_in_at) values
	('00000000-0000-4000-b000-0000000000c1', 'ceo-teste@example.com', '{"nome": "Carla Teste"}', now()),
	('00000000-0000-4000-b000-0000000000a1', 'admin-teste@example.com', '{"nome": "Artur Teste"}', null),
	('00000000-0000-4000-b000-0000000000b1', 'premium-teste@example.com', '{"nome": "Paula Teste", "plano": "premium"}', now() - interval '20 days'),
	('00000000-0000-4000-b000-0000000000d1', 'esquisito-teste@example.com', '{"nome": "100%_real\\x"}', null);
update public.perfis set cargo = 'CEO' where id = '00000000-0000-4000-b000-0000000000c1';
insert into public.administradores (utilizador_id) values
	('00000000-0000-4000-b000-0000000000c1'), ('00000000-0000-4000-b000-0000000000a1')
on conflict do nothing;
insert into public.favoritas (utilizador_id, linha) values ('00000000-0000-4000-b000-0000000000b1', '903');

grant execute on function pg_temp.espera_erro(text, text) to anon, authenticated;
grant execute on function pg_temp.como(uuid) to anon, authenticated;

-- ---------- quem não é CEO: nada ----------
set local role authenticated;
do $$
declare
	conta uuid;
	f text;
begin
	foreach conta in array array['00000000-0000-4000-b000-0000000000b1', '00000000-0000-4000-b000-0000000000a1']::uuid[] loop
		perform pg_temp.como(conta);
		if public.e_ceo() then
			raise exception 'FALHOU: % não devia ser CEO', conta;
		end if;
		foreach f in array array['select public.ceo_resumo()', 'select * from public.ceo_contas()',
				'select * from public.ceo_registos_por_dia()', 'select * from public.ceo_linhas_favoritas()',
				'select * from public.ceo_linhas_resumo()', 'select * from public.ceo_atividade()'] loop
			perform pg_temp.espera_erro(f, 'sem_permissao');
		end loop;
	end loop;
end $$;

set local role anon;
select set_config('request.jwt.claims', '{"role": "anon"}', true);
do $$
begin
	perform pg_temp.espera_erro('select public.ceo_resumo()', 'sem_permissao');
	perform pg_temp.espera_erro('select * from public.ceo_contas()', 'sem_permissao');
end $$;

-- ---------- como a CEO ----------
set local role authenticated;
select pg_temp.como('00000000-0000-4000-b000-0000000000c1');
do $$
declare
	r jsonb;
	n int;
	t bigint;
begin
	if not public.e_ceo() then
		raise exception 'FALHOU: a C devia ser CEO';
	end if;

	r := public.ceo_resumo();
	if (r ->> 'ceos')::int < 1 or (r ->> 'contas')::int < 4 or (r ->> 'em_experiencia')::int < 1
			or (r ->> 'ativas_7d')::int < 1 or (r ->> 'administradores')::int < 2 or (r ->> 'linhas')::int < 1 then
		raise exception 'FALHOU: ceo_resumo com números errados: %', r;
	end if;
	if (r ->> 'favoritas')::int < 1 or not (r ? 'versao_horarios') or not (r ? 'novas_7d') then
		raise exception 'FALHOU: ceo_resumo sem favoritas ou chaves em falta: %', r;
	end if;

	-- Pesquisa à letra: %, _ e \ não são "qualquer coisa".
	select count(*) into n from public.ceo_contas('100%_real\x');
	if n <> 1 or (select nome from public.ceo_contas('100%_real\x')) <> '100%_real\x' then
		raise exception 'FALHOU: a pesquisa "100%%_real\\x" devia dar só a Q (deu %)', n;
	end if;
	if exists (select 1 from public.ceo_contas('%') where nome <> '100%_real\x') then
		raise exception 'FALHOU: pesquisar "%%" devolveu contas sem %% no nome';
	end if;
	if not exists (select 1 from public.ceo_contas('premium-teste@')) then
		raise exception 'FALHOU: a pesquisa por email não encontrou a P';
	end if;

	-- Filtros.
	if not exists (select 1 from public.ceo_contas('', 'experiencia') where nome = 'Paula Teste' and plano_efetivo = 'premium') then
		raise exception 'FALHOU: o filtro "experiencia" devia incluir a P com plano efetivo premium';
	end if;
	if not exists (select 1 from public.ceo_contas('', '', 'com') where nome = 'Carla Teste' and administrador)
			or exists (select 1 from public.ceo_contas('', '', 'com') where nome = 'Paula Teste') then
		raise exception 'FALHOU: o filtro "com cargo" está errado';
	end if;
	if (select favoritas from public.ceo_contas('Paula Teste')) <> 1 then
		raise exception 'FALHOU: a P devia ter 1 favorita';
	end if;
	if (select ultimo_acesso from public.ceo_contas('Artur Teste')) is not null then
		raise exception 'FALHOU: o A nunca entrou, ultimo_acesso devia ser vazio';
	end if;

	-- Valores fora do intervalo não rebentam.
	select count(*), min(total) into n, t from public.ceo_contas('', '', '', 0, -5);
	if n <> 1 or t < 4 then
		raise exception 'FALHOU: limite 0 devia dar 1 linha com o total (deu % / %)', n, t;
	end if;
	if (select count(distinct total) from public.ceo_contas('', '', '', 2, 0)) <> 1 then
		raise exception 'FALHOU: o total devia ser igual em todas as linhas';
	end if;

	select count(*) into n from public.ceo_registos_por_dia(500);
	if n <> 90 then
		raise exception 'FALHOU: ceo_registos_por_dia(500) devia dar 90 dias (deu %)', n;
	end if;
	if (select novas from public.ceo_registos_por_dia(7) where dia = (now() at time zone 'Europe/Lisbon')::date) < 4 then
		raise exception 'FALHOU: hoje devia ter pelo menos 4 contas novas';
	end if;

	if (select numero from public.ceo_linhas_favoritas() limit 1) <> '903' then
		raise exception 'FALHOU: a 903 devia ser a linha mais favorita';
	end if;

	if exists (select 1 from public.ceo_linhas_resumo() where viagens_uteis + viagens_fds = 0 or paragens = 0)
			or (select count(*) from public.ceo_linhas_resumo()) <> (select count(*) from public.linhas) then
		raise exception 'FALHOU: ceo_linhas_resumo devia ter uma linha por linha, com viagens e paragens';
	end if;

	perform * from public.ceo_atividade(100000);
end $$;

-- =====================================================================
-- Ações (cargos, planos, apagar) e o registo
-- =====================================================================
reset role;
-- Um segundo CEO possível (D).
insert into auth.users (id, email, raw_user_meta_data) values
	('00000000-0000-4000-b000-0000000000e1', 'ceo2-teste@example.com', '{"nome": "Duarte Teste"}');

-- Quem não é CEO não faz nada.
set local role authenticated;
do $$
declare
	conta uuid;
begin
	foreach conta in array array['00000000-0000-4000-b000-0000000000b1', '00000000-0000-4000-b000-0000000000a1']::uuid[] loop
		perform pg_temp.como(conta);
		perform pg_temp.espera_erro($q$select public.ceo_definir_cargo('00000000-0000-4000-b000-0000000000d1', 'CEO', true)$q$, 'sem_permissao');
		perform pg_temp.espera_erro($q$select public.ceo_definir_plano('00000000-0000-4000-b000-0000000000d1', 'premium')$q$, 'sem_permissao');
		perform pg_temp.espera_erro($q$select public.ceo_apagar_conta('00000000-0000-4000-b000-0000000000d1')$q$, 'sem_permissao');
	end loop;
end $$;

-- Como a CEO (C).
select pg_temp.como('00000000-0000-4000-b000-0000000000c1');
do $$
declare
	p uuid := '00000000-0000-4000-b000-0000000000b1';
	q uuid := '00000000-0000-4000-b000-0000000000d1';
	d uuid := '00000000-0000-4000-b000-0000000000e1';
	c uuid := '00000000-0000-4000-b000-0000000000c1';
begin
	-- Tornar CEO põe também nos administradores.
	perform public.ceo_definir_cargo(p, 'CEO', true);
	if not exists (select 1 from public.ceo_contas('Paula Teste') where cargo = 'CEO' and administrador) then
		raise exception 'FALHOU: a P devia ser CEO e administradora';
	end if;
	if (select acao || '/' || conta_nome from public.ceo_atividade(1)) <> 'definir_cargo/Paula Teste' then
		raise exception 'FALHOU: a atividade devia começar por definir_cargo da Paula';
	end if;

	-- A si próprio, não.
	perform pg_temp.espera_erro(format('select public.ceo_definir_cargo(%L, null, false)', c), 'nao_pode_a_si_proprio');

	-- Tirar o cargo tira dos administradores (com p_admin falso).
	perform public.ceo_definir_cargo(p, null, false);
	if not exists (select 1 from public.ceo_contas('Paula Teste') where cargo is null and not administrador) then
		raise exception 'FALHOU: a P devia ficar sem cargo e sem administração';
	end if;

	-- Outro cargo, com administração.
	perform public.ceo_definir_cargo(p, '  Diretora  ', true);
	if not exists (select 1 from public.ceo_contas('Paula Teste') where cargo = 'Diretora' and administrador) then
		raise exception 'FALHOU: a P devia ser Diretora e administradora';
	end if;
	perform public.ceo_definir_cargo(p, '', false);
	if exists (select 1 from public.ceo_contas('Paula Teste') where cargo is not null) then
		raise exception 'FALHOU: cargo vazio devia tirar o cargo';
	end if;

	-- Conta que não existe.
	perform pg_temp.espera_erro($q$select public.ceo_definir_cargo('00000000-0000-4000-b000-000000000999', 'CEO', true)$q$, 'conta_nao_encontrada');

	-- Planos.
	perform public.ceo_definir_plano(q, 'premium');
	if (select plano from public.ceo_contas('100%_real\x')) <> 'premium' then
		raise exception 'FALHOU: a Q devia ficar com Premium';
	end if;
	perform pg_temp.espera_erro(format('select public.ceo_definir_plano(%L, %L)', q, 'ouro'), 'plano_invalido');

	-- Apagar.
	perform public.ceo_apagar_conta(q);
	if exists (select 1 from public.ceo_contas('100%_real\x')) then
		raise exception 'FALHOU: a Q devia ter sido apagada';
	end if;
	perform pg_temp.espera_erro(format('select public.ceo_apagar_conta(%L)', c), 'nao_pode_a_si_proprio');

	-- Contas com cargo não se apagam.
	perform public.ceo_definir_cargo(d, 'CEO', true);
	perform pg_temp.espera_erro(format('select public.ceo_apagar_conta(%L)', d), 'conta_com_cargo');
end $$;

-- Como o segundo CEO (D): tira o cargo à C.
select pg_temp.como('00000000-0000-4000-b000-0000000000e1');
do $$
begin
	perform public.ceo_definir_cargo('00000000-0000-4000-b000-0000000000c1', null, false);
end $$;

-- A C perde o acesso logo.
select pg_temp.como('00000000-0000-4000-b000-0000000000c1');
do $$
begin
	perform pg_temp.espera_erro('select public.ceo_resumo()', 'sem_permissao');
end $$;

-- Como o dono da base de dados: confirmar o resultado e o registo.
reset role;
do $$
declare
	acoes text[];
begin
	if (select count(*) from public.perfis where cargo = 'CEO') = 0 then
		raise exception 'FALHOU: ficou sem nenhum CEO';
	end if;
	if exists (select 1 from auth.users where id = '00000000-0000-4000-b000-0000000000d1') then
		raise exception 'FALHOU: a conta Q devia ter saído de auth.users';
	end if;
	if exists (select 1 from public.administradores where utilizador_id = '00000000-0000-4000-b000-0000000000c1') then
		raise exception 'FALHOU: a C sem cargo devia ter saído dos administradores';
	end if;

	select array_agg(acao order by id) into acoes from public.ceo_registo
	where ceo_id in ('00000000-0000-4000-b000-0000000000c1', '00000000-0000-4000-b000-0000000000e1');
	if acoes is distinct from array['definir_cargo', 'definir_cargo', 'definir_cargo', 'definir_cargo',
			'definir_plano', 'apagar_conta', 'definir_cargo', 'definir_cargo'] then
		raise exception 'FALHOU: registo errado: %', acoes;
	end if;
	if (select detalhe ->> 'nome' from public.ceo_registo where acao = 'apagar_conta'
			and conta_id = '00000000-0000-4000-b000-0000000000d1') <> '100%_real\x' then
		raise exception 'FALHOU: o registo de apagar devia guardar o nome da conta';
	end if;
	-- Todas as mudanças guardam o nome da conta (a atividade lê-se mesmo depois de a apagar).
	if exists (select 1 from public.ceo_registo
			where ceo_id in ('00000000-0000-4000-b000-0000000000c1', '00000000-0000-4000-b000-0000000000e1')
			and coalesce(detalhe ->> 'nome', '') = '') then
		raise exception 'FALHOU: há mudanças no registo sem o nome da conta';
	end if;
end $$;

reset role;
rollback;
