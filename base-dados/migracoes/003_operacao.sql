-- =====================================================================
-- BussTrack · 003 · Modo condutor e tempo real (só as tabelas e as regras)
-- Os ecrãs do condutor, o envio do GPS e o simulador vêm com o spec do modo condutor.
-- Pode correr-se mais de uma vez. Precisa do 001.
-- =====================================================================

create table if not exists public.autocarros (
	id integer generated always as identity primary key,
	numero_frota text not null unique,
	matricula text not null unique,
	ativo boolean not null default true
);

-- Um condutor nunca se apaga, desativa-se (o registo de quem fez cada viagem fica).
-- Por isso a conta do Auth não se pode apagar enquanto houver condutor (on delete restrict).
create table if not exists public.condutores (
	id bigint generated always as identity primary key,
	utilizador_id uuid not null unique references auth.users (id) on delete restrict,
	numero text not null unique,
	nome text not null,
	ativo boolean not null default true,
	criado_em timestamptz not null default now()
);

-- O serviço do dia: viagem + autocarro + condutor.
create table if not exists public.servicos (
	id bigint generated always as identity primary key,
	data date not null,
	viagem_id integer not null references public.viagens (id) on delete restrict,
	autocarro_id integer references public.autocarros (id) on delete restrict,
	condutor_id bigint not null references public.condutores (id) on delete restrict,
	estado text not null default 'planeado' check (estado in ('planeado', 'em_curso', 'terminado', 'cancelado')),
	iniciado_em timestamptz,
	terminado_em timestamptz,
	simulado boolean not null default false
);
create index if not exists servicos_condutor on public.servicos (condutor_id, data);

create table if not exists public.posicoes (
	id bigint generated always as identity primary key,
	servico_id bigint not null references public.servicos (id) on delete restrict,
	registada_em timestamptz not null default now(),
	lat double precision not null check (lat between -90 and 90),
	lon double precision not null check (lon between -180 and 180),
	velocidade real,   -- km/h, dada pelo GPS
	rumo real,         -- graus
	precisao real      -- metros
);
create index if not exists posicoes_servico on public.posicoes (servico_id, registada_em desc);

-- A única coisa que os passageiros veem do tempo real: onde está cada autocarro em curso.
-- Não diz quem é o condutor.
create table if not exists public.posicao_atual (
	servico_id bigint primary key references public.servicos (id) on delete cascade,
	linha text not null,
	viagem_codigo text not null,
	lat double precision not null,
	lon double precision not null,
	registada_em timestamptz not null
);

-- ---------------------------------------------------------------------
-- Funções
-- ---------------------------------------------------------------------

-- O condutor (ativo) da sessão, ou null.
create or replace function public.condutor_atual()
returns bigint
language sql stable security definer
set search_path = ''
as $$
	select c.id from public.condutores c where c.utilizador_id = auth.uid() and c.ativo;
$$;

create or replace function public.iniciar_servico(p_servico bigint)
returns void
language plpgsql security definer
set search_path = ''
as $$
begin
	update public.servicos s
	set estado = 'em_curso', iniciado_em = now()
	where s.id = p_servico and s.condutor_id = public.condutor_atual() and s.estado = 'planeado';
	if not found then
		raise exception 'servico_invalido';
	end if;
end;
$$;

create or replace function public.terminar_servico(p_servico bigint)
returns void
language plpgsql security definer
set search_path = ''
as $$
begin
	update public.servicos s
	set estado = 'terminado', terminado_em = now()
	where s.id = p_servico and s.condutor_id = public.condutor_atual() and s.estado = 'em_curso';
	if not found then
		raise exception 'servico_invalido';
	end if;
	delete from public.posicao_atual where servico_id = p_servico;
end;
$$;

revoke execute on function public.iniciar_servico(bigint) from public, anon;
revoke execute on function public.terminar_servico(bigint) from public, anon;
grant execute on function public.iniciar_servico(bigint) to authenticated;
grant execute on function public.terminar_servico(bigint) to authenticated;

-- Deita fora posições impossíveis e atualiza posicao_atual.
-- Limites: 130 km/h desde a posição anterior; 500 m do traçado da linha (provisório:
-- revê-se no spec do modo condutor, depois de medir o GPS a sério).
create or replace function public.validar_posicao()
returns trigger
language plpgsql security definer
set search_path = ''
as $$
declare
	srv record;
	anterior record;
	ponto extensions.geography := extensions.st_setsrid(extensions.st_makepoint(new.lon, new.lat), 4326)::extensions.geography;
	segundos double precision;
	metros double precision;
begin
	if new.registada_em > now() + interval '1 minute' then
		raise exception 'posicao_impossivel' using detail = 'hora no futuro';
	end if;

	select s.id, l.numero as linha, v.codigo as viagem, l.tracado_geo
	into srv
	from public.servicos s
	join public.viagens v on v.id = s.viagem_id
	join public.linhas l on l.id = v.linha_id
	where s.id = new.servico_id;

	if srv.tracado_geo is not null and extensions.st_distance(srv.tracado_geo, ponto) > 500 then
		raise exception 'posicao_impossivel' using detail = 'longe do traçado';
	end if;

	select p.registada_em, p.lat, p.lon into anterior
	from public.posicoes p
	where p.servico_id = new.servico_id and p.registada_em <= new.registada_em
	order by p.registada_em desc
	limit 1;

	if found then
		metros := extensions.st_distance(
			extensions.st_setsrid(extensions.st_makepoint(anterior.lon, anterior.lat), 4326)::extensions.geography, ponto);
		segundos := greatest(extract(epoch from new.registada_em - anterior.registada_em), 1);
		if metros / segundos * 3.6 > 130 then
			raise exception 'posicao_impossivel' using detail = 'mais de 130 km/h';
		end if;
	end if;

	insert into public.posicao_atual (servico_id, linha, viagem_codigo, lat, lon, registada_em)
	values (new.servico_id, srv.linha, srv.viagem, new.lat, new.lon, new.registada_em)
	on conflict (servico_id) do update
		set lat = excluded.lat, lon = excluded.lon, registada_em = excluded.registada_em
		where public.posicao_atual.registada_em <= excluded.registada_em;

	return new;
end;
$$;

drop trigger if exists posicoes_validar on public.posicoes;
create trigger posicoes_validar
	before insert on public.posicoes
	for each row execute function public.validar_posicao();

-- ---------------------------------------------------------------------
-- Regras (RLS)
-- ---------------------------------------------------------------------
alter table public.autocarros enable row level security;
alter table public.condutores enable row level security;
alter table public.servicos enable row level security;
alter table public.posicoes enable row level security;
alter table public.posicao_atual enable row level security;

-- Os projetos novos do Supabase não dão permissões às tabelas novas: dão-se aqui
-- (o grant abre a porta; as regras RLS dizem quem passa).
grant select, insert, update, delete on public.autocarros, public.condutores, public.servicos to authenticated;
grant select, insert on public.posicoes to authenticated;
grant select on public.posicao_atual to anon, authenticated;

-- Autocarros: os condutores leem (para confirmar o autocarro); só a administração escreve.
drop policy if exists "condutores e administradores leem" on public.autocarros;
create policy "condutores e administradores leem" on public.autocarros for select to authenticated
	using (public.condutor_atual() is not null or public.e_admin());
drop policy if exists "administradores escrevem" on public.autocarros;
create policy "administradores escrevem" on public.autocarros for all to authenticated
	using (public.e_admin()) with check (public.e_admin());

-- Condutores: cada um lê o seu; só a administração gere.
drop policy if exists "o próprio e administradores leem" on public.condutores;
create policy "o próprio e administradores leem" on public.condutores for select to authenticated
	using (utilizador_id = auth.uid() or public.e_admin());
drop policy if exists "administradores escrevem" on public.condutores;
create policy "administradores escrevem" on public.condutores for all to authenticated
	using (public.e_admin()) with check (public.e_admin());

-- Serviços: o condutor lê os seus (muda o estado por iniciar_servico/terminar_servico).
drop policy if exists "o condutor e administradores leem" on public.servicos;
create policy "o condutor e administradores leem" on public.servicos for select to authenticated
	using (condutor_id = public.condutor_atual() or public.e_admin());
drop policy if exists "administradores escrevem" on public.servicos;
create policy "administradores escrevem" on public.servicos for all to authenticated
	using (public.e_admin()) with check (public.e_admin());

-- Posições: só o condutor do serviço, com o serviço em curso, envia; só a administração lê o histórico.
drop policy if exists "o condutor em serviço envia" on public.posicoes;
create policy "o condutor em serviço envia" on public.posicoes for insert to authenticated
	with check (exists (
		select 1 from public.servicos s
		where s.id = servico_id and s.condutor_id = public.condutor_atual() and s.estado = 'em_curso'));
drop policy if exists "administradores leem" on public.posicoes;
create policy "administradores leem" on public.posicoes for select to authenticated
	using (public.e_admin());

-- Posição atual: todos leem. Ninguém escreve diretamente (só o trigger).
drop policy if exists "todos leem" on public.posicao_atual;
create policy "todos leem" on public.posicao_atual for select to anon, authenticated using (true);
revoke insert, update, delete on public.posicao_atual from anon, authenticated;

-- ---------------------------------------------------------------------
-- Tempo real: a app subscreve as mudanças de posicao_atual
-- ---------------------------------------------------------------------
do $$
begin
	if not exists (
		select 1 from pg_publication_tables
		where pubname = 'supabase_realtime' and schemaname = 'public' and tablename = 'posicao_atual'
	) then
		alter publication supabase_realtime add table public.posicao_atual;
	end if;
end;
$$;

-- ---------------------------------------------------------------------
-- Apagar posições com mais de 30 dias (todos os dias às 03:30, hora do servidor/UTC)
-- ---------------------------------------------------------------------
create extension if not exists pg_cron;
select cron.schedule(
	'apagar-posicoes-antigas',
	'30 3 * * *',
	$$delete from public.posicoes where registada_em < now() - interval '30 days'$$
);

notify pgrst, 'reload schema';
