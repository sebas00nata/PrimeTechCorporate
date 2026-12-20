-- =====================================================================
-- Teste da área da equipa no PrimeTech Hub (005). Colar no SQL Editor e carregar em Run.
-- Corre dentro de uma transação que é desfeita no fim: não deixa nada na base de dados.
-- Resultado certo: sem erros. Se algo falhar, aparece um erro "FALHOU: …".
-- =====================================================================
begin;

-- Ajuda: corre um comando e confirma que falha com o código de erro esperado
-- (42501 = sem permissão ou bloqueado pelas regras de acesso; 23514 = valor recusado).
create function pg_temp.espera_estado(comando text, estado text) returns void
language plpgsql as $$
begin
	begin
		execute comando;
	exception when others then
		if sqlstate = estado then
			return;
		end if;
		raise exception 'FALHOU: "%" deu "%" (%), esperado o código %', comando, sqlerrm, sqlstate, estado;
	end;
	raise exception 'FALHOU: "%" devia falhar com o código %', comando, estado;
end;
$$;

-- Ajuda: mudar de conta.
create function pg_temp.como(conta uuid) returns void
language plpgsql as $$
begin
	perform set_config('request.jwt.claims', json_build_object('sub', conta, 'role', 'authenticated')::text, true);
end;
$$;

-- Contas de teste: C (CEO) e P (passageiro, sem cargo).
insert into auth.users (id, email, raw_user_meta_data) values
	('00000000-0000-4000-b000-0000000005c1', 'equipa-ceo-teste@example.com', '{"nome": "Carla Equipa"}'),
	('00000000-0000-4000-b000-0000000005b1', 'equipa-pass-teste@example.com', '{"nome": "Paulo Passageiro"}');
update public.perfis set cargo = 'CEO' where id = '00000000-0000-4000-b000-0000000005c1';

grant execute on function pg_temp.espera_estado(text, text) to anon, authenticated;
grant execute on function pg_temp.como(uuid) to anon, authenticated;

-- ---------- sem sessão: nada ----------
set local role anon;
select set_config('request.jwt.claims', '{"role": "anon"}', true);
do $$
begin
	perform pg_temp.espera_estado('select * from public.equipa_eventos', '42501');
	perform pg_temp.espera_estado('select * from public.equipa_tarefas', '42501');
	perform pg_temp.espera_estado('select * from public.equipa_avisos', '42501');
	perform pg_temp.espera_estado('select * from public.equipa_membros()', '42501');
end $$;

-- ---------- a CEO cria um de cada (para o passageiro tentar ver) ----------
set local role authenticated;
select pg_temp.como('00000000-0000-4000-b000-0000000005c1');
do $$
begin
	insert into public.equipa_eventos (titulo, tipo, inicio) values ('Reunião de teste', 'reuniao', '2027-01-10 10:00+00');
	insert into public.equipa_tarefas (titulo) values ('Tarefa de teste');
	insert into public.equipa_avisos (texto) values ('Aviso de teste');
end $$;

-- ---------- passageiro: não vê nem escreve ----------
select pg_temp.como('00000000-0000-4000-b000-0000000005b1');
do $$
begin
	if exists (select 1 from public.equipa_eventos) or exists (select 1 from public.equipa_tarefas)
			or exists (select 1 from public.equipa_avisos) then
		raise exception 'FALHOU: um passageiro conseguiu ver dados da equipa';
	end if;
	perform pg_temp.espera_estado($q$insert into public.equipa_eventos (titulo, tipo, inicio) values ('x', 'reuniao', now())$q$, '42501');
	perform pg_temp.espera_estado($q$insert into public.equipa_tarefas (titulo) values ('x')$q$, '42501');
	perform pg_temp.espera_estado($q$insert into public.equipa_avisos (texto) values ('x')$q$, '42501');
	perform pg_temp.espera_estado('select * from public.equipa_membros()', '42501');
	update public.equipa_tarefas set estado = 'feito' where true;
	delete from public.equipa_avisos where true;
end $$;

-- ---------- a CEO: lê, muda e apaga; regras dos valores ----------
select pg_temp.como('00000000-0000-4000-b000-0000000005c1');
do $$
declare
	ev bigint;
	ta bigint;
	antes timestamptz;
begin
	-- O que o passageiro tentou mudar ou apagar ficou igual.
	if (select estado from public.equipa_tarefas where titulo = 'Tarefa de teste') <> 'por_fazer' then
		raise exception 'FALHOU: o passageiro mudou uma tarefa';
	end if;
	if not exists (select 1 from public.equipa_avisos where texto = 'Aviso de teste') then
		raise exception 'FALHOU: o passageiro apagou um aviso';
	end if;

	-- Quem criou fica registado.
	if (select criado_por from public.equipa_eventos where titulo = 'Reunião de teste') <> '00000000-0000-4000-b000-0000000005c1' then
		raise exception 'FALHOU: criado_por devia ser a CEO';
	end if;

	insert into public.equipa_eventos (titulo, tipo, inicio, fim, dia_todo, participantes)
	values ('Entrega do relatório', 'entrega', '2027-01-12 00:00+00', '2027-01-12 01:00+00', true,
		array['00000000-0000-4000-b000-0000000005c1']::uuid[])
	returning id into ev;
	insert into public.equipa_tarefas (titulo, responsavel, prazo, atualizado_em)
	values ('Rever slides', '00000000-0000-4000-b000-0000000005c1', '2027-01-15', '2000-01-01')
	returning id into ta;

	-- Mudar põe a hora da mudança.
	select atualizado_em into antes from public.equipa_tarefas where id = ta;
	update public.equipa_tarefas set estado = 'em_curso' where id = ta;
	if (select atualizado_em from public.equipa_tarefas where id = ta) <= antes then
		raise exception 'FALHOU: atualizado_em não mudou ao atualizar a tarefa';
	end if;

	delete from public.equipa_eventos where id = ev;
	delete from public.equipa_tarefas where id = ta;
	if exists (select 1 from public.equipa_eventos where id = ev) or exists (select 1 from public.equipa_tarefas where id = ta) then
		raise exception 'FALHOU: a CEO não conseguiu apagar';
	end if;

	-- Quem criou não se muda depois.
	update public.equipa_avisos set criado_por = '00000000-0000-4000-b000-0000000005b1' where texto = 'Aviso de teste';
	if (select criado_por from public.equipa_avisos where texto = 'Aviso de teste') <> '00000000-0000-4000-b000-0000000005c1' then
		raise exception 'FALHOU: foi possível mudar quem criou um aviso';
	end if;

	-- Não se pode criar em nome de outra pessoa.
	perform pg_temp.espera_estado($q$insert into public.equipa_avisos (texto, criado_por)
		values ('falso', '00000000-0000-4000-b000-0000000005b1')$q$, '42501');

	-- Valores recusados.
	perform pg_temp.espera_estado($q$insert into public.equipa_eventos (titulo, tipo, inicio) values ('  ', 'reuniao', now())$q$, '23514');
	perform pg_temp.espera_estado($q$insert into public.equipa_eventos (titulo, tipo, inicio) values ('Festa', 'festa', now())$q$, '23514');
	perform pg_temp.espera_estado($q$insert into public.equipa_eventos (titulo, tipo, inicio, fim)
		values ('Ao contrário', 'outro', '2027-01-10 10:00+00', '2027-01-10 09:00+00')$q$, '23514');
	perform pg_temp.espera_estado($q$insert into public.equipa_tarefas (titulo, estado) values ('x', 'pronto')$q$, '23514');
	perform pg_temp.espera_estado(format('insert into public.equipa_avisos (texto) values (%L)', repeat('a', 281)), '23514');

	-- Membros da equipa: só os CEOs, com o nome.
	if not exists (select 1 from public.equipa_membros() where id = '00000000-0000-4000-b000-0000000005c1' and nome = 'Carla Equipa') then
		raise exception 'FALHOU: equipa_membros devia ter a Carla';
	end if;
	if exists (select 1 from public.equipa_membros() where id = '00000000-0000-4000-b000-0000000005b1') then
		raise exception 'FALHOU: equipa_membros não devia ter passageiros';
	end if;
end $$;

reset role;
rollback;
