-- =====================================================================
-- Teste do modo condutor e do tempo real (003). Colar no SQL Editor e carregar em Run.
-- Corre dentro de uma transação que é desfeita no fim: não deixa nada na base de dados.
-- Resultado certo: "Success. No rows returned". Se algo falhar, aparece um erro "FALHOU: …".
-- Precisa dos horários importados (viagem 901-U-0-0515-1).
-- =====================================================================
begin;

insert into auth.users (id, email, raw_user_meta_data) values
	('00000000-0000-4000-b000-000000000001', '901@condutores.busstrack.invalid', '{}'),
	('00000000-0000-4000-b000-000000000002', '902@condutores.busstrack.invalid', '{}');

insert into public.condutores (utilizador_id, numero, nome) values
	('00000000-0000-4000-b000-000000000001', 'T901', 'Condutor Teste 1'),
	('00000000-0000-4000-b000-000000000002', 'T902', 'Condutor Teste 2');

insert into public.autocarros (numero_frota, matricula) values ('T-001', 'TT-00-01');

insert into public.servicos (data, viagem_id, autocarro_id, condutor_id)
select current_date, v.id, a.id, c.id
from public.viagens v, public.autocarros a, public.condutores c
where v.codigo = '901-U-0-0515-1' and a.numero_frota = 'T-001' and c.numero = 'T901';

select set_config('teste.servico', (select id::text from public.servicos s join public.condutores c on c.id = s.condutor_id where c.numero = 'T901'), true);

-- ---------- condutor 1, serviço ainda planeado ----------
set local role authenticated;
select set_config('request.jwt.claims', '{"sub": "00000000-0000-4000-b000-000000000001", "role": "authenticated"}', true);

do $$
declare
	srv bigint := current_setting('teste.servico')::bigint;
begin
	if public.condutor_atual() is null then
		raise exception 'FALHOU: condutor_atual() devia reconhecer o condutor 1';
	end if;
	if not exists (select 1 from public.servicos where id = srv) then
		raise exception 'FALHOU: o condutor 1 não vê o seu serviço';
	end if;
	-- Samora Correia (Estação): em cima do traçado da 901.
	begin
		insert into public.posicoes (servico_id, lat, lon) values (srv, 38.9314538, -8.876187);
		raise exception 'FALHOU: enviou posição com o serviço só planeado';
	exception when insufficient_privilege then null;
	end;
end $$;

-- ---------- condutor 2 não mexe no serviço do 1 ----------
select set_config('request.jwt.claims', '{"sub": "00000000-0000-4000-b000-000000000002", "role": "authenticated"}', true);
do $$
begin
	begin
		perform public.iniciar_servico(current_setting('teste.servico')::bigint);
		raise exception 'FALHOU: o condutor 2 iniciou o serviço do condutor 1';
	exception when raise_exception then
		if sqlerrm <> 'servico_invalido' then raise; end if;
	end;
	if exists (select 1 from public.servicos where id = current_setting('teste.servico')::bigint) then
		raise exception 'FALHOU: o condutor 2 vê o serviço do condutor 1';
	end if;
end $$;

-- ---------- condutor 1 inicia e envia posições ----------
select set_config('request.jwt.claims', '{"sub": "00000000-0000-4000-b000-000000000001", "role": "authenticated"}', true);
do $$
declare
	srv bigint := current_setting('teste.servico')::bigint;
begin
	perform public.iniciar_servico(srv);
	if (select estado from public.servicos where id = srv) <> 'em_curso' then
		raise exception 'FALHOU: o serviço devia estar em curso';
	end if;

	insert into public.posicoes (servico_id, registada_em, lat, lon) values (srv, now() - interval '2 hours', 38.9314538, -8.876187);
	if (select count(*) from public.posicao_atual where servico_id = srv) <> 1 then
		raise exception 'FALHOU: posicao_atual devia ter o autocarro';
	end if;

	-- 2 km em 10 s (720 km/h): impossível.
	begin
		insert into public.posicoes (servico_id, registada_em, lat, lon)
		values (srv, now() - interval '2 hours' + interval '10 seconds', 38.9494538, -8.876187);
		raise exception 'FALHOU: aceitou uma posição a 720 km/h';
	exception when raise_exception then
		if sqlerrm <> 'posicao_impossivel' then raise; end if;
	end;

	-- Uma hora depois, a ~5 km a sul de Samora, longe do traçado da 901: impossível.
	begin
		insert into public.posicoes (servico_id, registada_em, lat, lon)
		values (srv, now() - interval '1 hour', 38.88, -8.87);
		raise exception 'FALHOU: aceitou uma posição longe do traçado';
	exception when raise_exception then
		if sqlerrm <> 'posicao_impossivel' then raise; end if;
	end;

	-- Hora no futuro: impossível.
	begin
		insert into public.posicoes (servico_id, registada_em, lat, lon) values (srv, now() + interval '10 minutes', 38.9314538, -8.876187);
		raise exception 'FALHOU: aceitou uma posição no futuro';
	exception when raise_exception then
		if sqlerrm <> 'posicao_impossivel' then raise; end if;
	end;

	-- O condutor não lê o histórico das posições.
	if exists (select 1 from public.posicoes) then
		raise exception 'FALHOU: o condutor lê o histórico das posições';
	end if;
end $$;

-- ---------- quem não tem sessão ----------
set local role anon;
select set_config('request.jwt.claims', '{"role": "anon"}', true);
do $$
begin
	if (select count(*) from public.posicao_atual) < 1 then
		raise exception 'FALHOU: os passageiros não veem a posição atual';
	end if;
	if exists (select 1 from public.posicoes) or exists (select 1 from public.condutores) or exists (select 1 from public.servicos) then
		raise exception 'FALHOU: quem não tem sessão vê posições, condutores ou serviços';
	end if;
	begin
		insert into public.posicao_atual (servico_id, linha, viagem_codigo, lat, lon, registada_em)
		values (current_setting('teste.servico')::bigint, '901', 'x', 0, 0, now());
		raise exception 'FALHOU: quem não tem sessão escreveu em posicao_atual';
	exception when insufficient_privilege then null;
	end;
end $$;

-- ---------- condutor 1 termina ----------
set local role authenticated;
select set_config('request.jwt.claims', '{"sub": "00000000-0000-4000-b000-000000000001", "role": "authenticated"}', true);
do $$
declare
	srv bigint := current_setting('teste.servico')::bigint;
begin
	perform public.terminar_servico(srv);
	if exists (select 1 from public.posicao_atual where servico_id = srv) then
		raise exception 'FALHOU: ao terminar, o autocarro devia sair de posicao_atual';
	end if;
end $$;

-- ---------- um condutor não se apaga ----------
reset role;
do $$
begin
	begin
		delete from auth.users where id = '00000000-0000-4000-b000-000000000001';
		raise exception 'FALHOU: apagou a conta de um condutor';
	exception when foreign_key_violation then null;
	end;
end $$;

rollback;
