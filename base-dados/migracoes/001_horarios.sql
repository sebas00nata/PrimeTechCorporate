-- =====================================================================
-- BussTrack · 001 · Horários (linhas, paragens, viagens, horas, notas)
-- Modelo ao estilo GTFS. Todos leem; só os administradores escrevem.
-- Pode correr-se mais de uma vez (não apaga dados).
-- =====================================================================

create extension if not exists postgis with schema extensions;

-- ---------------------------------------------------------------------
-- Administradores (quem pode escrever horários, autocarros, condutores…)
-- ---------------------------------------------------------------------
create table if not exists public.administradores (
	utilizador_id uuid primary key references auth.users (id) on delete cascade,
	criado_em timestamptz not null default now()
);
alter table public.administradores enable row level security;
-- Sem políticas: nenhum cliente lê nem escreve. Acrescenta-se no painel (Table Editor).

create or replace function public.e_admin()
returns boolean
language sql stable security definer
set search_path = ''
as $$
	select exists (select 1 from public.administradores where utilizador_id = auth.uid());
$$;

-- ---------------------------------------------------------------------
-- Tabelas dos horários
-- ---------------------------------------------------------------------
create table if not exists public.linhas (
	id smallint generated always as identity primary key,
	numero text not null unique,
	nome text not null,
	cor text not null check (cor ~ '^#[0-9A-Fa-f]{6}$'),
	-- Traçado pelas estradas, no sentido da ida: [[lat, lon], …]
	tracado jsonb not null default '[]'::jsonb,
	-- O mesmo traçado em PostGIS (preenchido pelo trigger), para medir distâncias às posições GPS.
	tracado_geo extensions.geography(LineString, 4326),
	ordem smallint not null default 0
);

create table if not exists public.paragens (
	id integer generated always as identity primary key,
	nome text not null,
	-- "Porto Alto (São Lourenço)" → "Porto Alto"
	localidade text generated always as (split_part(nome, ' (', 1)) stored,
	lat double precision not null check (lat between -90 and 90),
	lon double precision not null check (lon between -180 and 180),
	-- Só as paragens tiradas do OpenStreetMap:
	osm_id bigint unique,
	rua text,
	abrigo boolean,
	banco boolean
);
-- As paragens dos horários identificam-se pelo nome (as do OSM podem repetir nomes).
create unique index if not exists paragens_nome_horarios on public.paragens (nome) where osm_id is null;

create table if not exists public.percurso_paragens (
	linha_id smallint not null references public.linhas (id) on delete cascade,
	sentido smallint not null check (sentido in (0, 1)),   -- 0 = ida, 1 = volta
	ordem integer not null,                                 -- 10, 20, 30…
	paragem_id integer not null references public.paragens (id),
	primary key (linha_id, sentido, ordem)
);

create table if not exists public.notas (
	codigo char(1) primary key check (codigo ~ '^[A-Z]$'),
	texto text not null,
	mostrar boolean not null default true
);

create table if not exists public.viagens (
	id integer generated always as identity primary key,
	codigo text not null unique,                            -- ex.: 901-U-0-0735-2
	linha_id smallint not null references public.linhas (id),
	sentido smallint not null check (sentido in (0, 1)),
	dias text not null check (dias in ('uteis', 'fds')),
	notas text not null default '' check (notas ~ '^[A-Z]*$'),
	ativa boolean not null default true
);
create index if not exists viagens_linha on public.viagens (linha_id);

create table if not exists public.horas (
	viagem_id integer not null references public.viagens (id) on delete cascade,
	seq smallint not null,
	paragem_id integer not null references public.paragens (id),
	-- Minutos desde a meia-noite; passam de 1440 quando a viagem atravessa a meia-noite.
	minutos integer not null check (minutos between 0 and 2879),
	primary key (viagem_id, seq)
);
create index if not exists horas_paragem on public.horas (paragem_id);

create table if not exists public.versao_horarios (
	id boolean primary key default true check (id),
	versao integer not null default 0,
	atualizado_em timestamptz not null default now(),
	fonte text
);
insert into public.versao_horarios (id) values (true) on conflict (id) do nothing;

-- ---------------------------------------------------------------------
-- Traçado em PostGIS a partir do JSON
-- ---------------------------------------------------------------------
create or replace function public.preencher_tracado_geo()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
	if jsonb_array_length(new.tracado) >= 2 then
		new.tracado_geo := (
			select extensions.st_setsrid(
				extensions.st_makeline(
					array_agg(extensions.st_makepoint((p.ponto ->> 1)::float8, (p.ponto ->> 0)::float8) order by p.i)
				), 4326)::extensions.geography
			from jsonb_array_elements(new.tracado) with ordinality as p (ponto, i)
		);
	else
		new.tracado_geo := null;
	end if;
	return new;
end;
$$;

drop trigger if exists linhas_tracado_geo on public.linhas;
create trigger linhas_tracado_geo
	before insert or update of tracado on public.linhas
	for each row execute function public.preencher_tracado_geo();

-- ---------------------------------------------------------------------
-- Regras (RLS): todos leem, só administradores escrevem
-- Os projetos novos do Supabase não dão permissões às tabelas novas: dão-se aqui
-- (o grant abre a porta; as regras RLS dizem quem passa).
-- ---------------------------------------------------------------------
do $$
declare
	t text;
begin
	foreach t in array array['linhas', 'paragens', 'percurso_paragens', 'notas', 'viagens', 'horas', 'versao_horarios'] loop
		execute format('alter table public.%I enable row level security', t);
		execute format('grant select on public.%I to anon, authenticated', t);
		execute format('grant insert, update, delete on public.%I to authenticated', t);
		execute format('drop policy if exists "todos leem" on public.%I', t);
		execute format('create policy "todos leem" on public.%I for select to anon, authenticated using (true)', t);
		execute format('drop policy if exists "administradores escrevem" on public.%I', t);
		execute format('create policy "administradores escrevem" on public.%I for all to authenticated using (public.e_admin()) with check (public.e_admin())', t);
	end loop;
end;
$$;

-- ---------------------------------------------------------------------
-- dados_app(): tudo o que a app precisa, num só JSON (a app guarda-o como cópia)
-- ---------------------------------------------------------------------
create or replace function public.dados_app()
returns jsonb
language sql stable
set search_path = ''
as $$
	select jsonb_build_object(
		'versao', (select versao from public.versao_horarios),
		'fonte', (select fonte from public.versao_horarios),
		'notas', coalesce((
			select jsonb_object_agg(n.codigo, jsonb_build_object('texto', n.texto, 'mostrar', n.mostrar))
			from public.notas n), '{}'::jsonb),
		'linhas', coalesce((
			select jsonb_agg(jsonb_build_object(
				'numero', l.numero,
				'nome', l.nome,
				'cor', l.cor,
				'tracado', l.tracado,
				'paragens', coalesce((
					select jsonb_agg(jsonb_build_object('nome', p.nome, 'lat', p.lat, 'lon', p.lon) order by pp.ordem)
					from public.percurso_paragens pp
					join public.paragens p on p.id = pp.paragem_id
					where pp.linha_id = l.id and pp.sentido = 0), '[]'::jsonb),
				'viagens', coalesce((
					select jsonb_agg(jsonb_build_object(
						'codigo', v.codigo,
						'dias', v.dias,
						'sentido', v.sentido,
						'notas', v.notas,
						'horas', coalesce((
							select jsonb_agg(jsonb_build_array(p.nome, h.minutos) order by h.seq)
							from public.horas h
							join public.paragens p on p.id = h.paragem_id
							where h.viagem_id = v.id), '[]'::jsonb)
					) order by v.id)
					from public.viagens v
					where v.linha_id = l.id and v.ativa), '[]'::jsonb)
			) order by l.ordem, l.numero)
			from public.linhas l), '[]'::jsonb),
		'paragens_mapa', coalesce((
			select jsonb_agg(jsonb_build_object(
				'osm_id', p.osm_id, 'nome', p.nome, 'rua', p.rua,
				'lat', p.lat, 'lon', p.lon, 'abrigo', p.abrigo, 'banco', p.banco) order by p.id)
			from public.paragens p
			where p.osm_id is not null), '[]'::jsonb)
	);
$$;

grant execute on function public.dados_app() to anon, authenticated;

-- A API (PostgREST) volta a ler as tabelas e funções novas.
notify pgrst, 'reload schema';
