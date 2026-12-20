-- =====================================================================
-- BussTrack · 005 · Área da equipa no PrimeTech Hub (calendário, tarefas, avisos)
-- Só contas com o cargo CEO leem e escrevem (regras de acesso com public.e_ceo(), do 004).
-- Pode correr-se mais de uma vez (não apaga dados). Precisa do 004_ceo.sql.
-- =====================================================================

-- ---------------------------------------------------------------------
-- Tabelas
-- ---------------------------------------------------------------------
create table if not exists public.equipa_eventos (
	id bigint generated always as identity primary key,
	titulo text not null check (char_length(btrim(titulo)) between 1 and 120),
	tipo text not null default 'reuniao' check (tipo in ('reuniao', 'entrega', 'apresentacao', 'outro')),
	inicio timestamptz not null,
	fim timestamptz check (fim is null or fim >= inicio),
	dia_todo boolean not null default false,
	local text check (local is null or char_length(local) <= 120),
	notas text check (notas is null or char_length(notas) <= 1000),
	participantes uuid[] not null default '{}',
	criado_por uuid default auth.uid() references auth.users (id) on delete set null,
	criado_em timestamptz not null default now(),
	atualizado_em timestamptz not null default now()
);
create index if not exists equipa_eventos_inicio on public.equipa_eventos (inicio);

create table if not exists public.equipa_tarefas (
	id bigint generated always as identity primary key,
	titulo text not null check (char_length(btrim(titulo)) between 1 and 120),
	estado text not null default 'por_fazer' check (estado in ('por_fazer', 'em_curso', 'feito')),
	responsavel uuid references auth.users (id) on delete set null,
	prazo date,
	notas text check (notas is null or char_length(notas) <= 1000),
	criado_por uuid default auth.uid() references auth.users (id) on delete set null,
	criado_em timestamptz not null default now(),
	atualizado_em timestamptz not null default now()
);

create table if not exists public.equipa_avisos (
	id bigint generated always as identity primary key,
	texto text not null check (char_length(btrim(texto)) between 1 and 280),
	criado_por uuid default auth.uid() references auth.users (id) on delete set null,
	criado_em timestamptz not null default now()
);
create index if not exists equipa_avisos_criado_em on public.equipa_avisos (criado_em desc);

-- ---------------------------------------------------------------------
-- Hora da última mudança
-- ---------------------------------------------------------------------
create or replace function public.equipa_marcar_mudanca()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
	new.atualizado_em := now();
	return new;
end;
$$;

drop trigger if exists equipa_eventos_mudanca on public.equipa_eventos;
create trigger equipa_eventos_mudanca before update on public.equipa_eventos
	for each row execute function public.equipa_marcar_mudanca();
drop trigger if exists equipa_tarefas_mudanca on public.equipa_tarefas;
create trigger equipa_tarefas_mudanca before update on public.equipa_tarefas
	for each row execute function public.equipa_marcar_mudanca();

-- ---------------------------------------------------------------------
-- Regras de acesso: só CEOs; ao criar, "criado_por" tem de ser quem cria
-- ---------------------------------------------------------------------
do $$
declare
	t text;
begin
	foreach t in array array['equipa_eventos', 'equipa_tarefas', 'equipa_avisos'] loop
		execute format('alter table public.%I enable row level security', t);
		-- Começa do zero (em projetos antigos o Supabase dava tudo por omissão, até TRUNCATE) e dá só o preciso.
		execute format('revoke all on public.%I from anon, authenticated', t);
		execute format('grant select, insert, update, delete on public.%I to authenticated', t);

		execute format('drop policy if exists ceo_ler on public.%I', t);
		execute format('create policy ceo_ler on public.%I for select to authenticated using (public.e_ceo())', t);
		execute format('drop policy if exists ceo_criar on public.%I', t);
		execute format('create policy ceo_criar on public.%I for insert to authenticated
			with check (public.e_ceo() and criado_por = auth.uid())', t);
		execute format('drop policy if exists ceo_mudar on public.%I', t);
		execute format('create policy ceo_mudar on public.%I for update to authenticated
			using (public.e_ceo()) with check (public.e_ceo())', t);
		execute format('drop policy if exists ceo_apagar on public.%I', t);
		execute format('create policy ceo_apagar on public.%I for delete to authenticated using (public.e_ceo())', t);
	end loop;
end $$;

-- Quem criou e quando não se mudam depois (um "revoke" por coluna não chegava: a tabela toda pode mudar-se).
create or replace function public.equipa_manter_autor()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
	new.criado_por := old.criado_por;
	new.criado_em := old.criado_em;
	return new;
end;
$$;

do $$
declare
	t text;
begin
	foreach t in array array['equipa_eventos', 'equipa_tarefas', 'equipa_avisos'] loop
		execute format('drop trigger if exists equipa_autor on public.%I', t);
		execute format('create trigger equipa_autor before update on public.%I
			for each row execute function public.equipa_manter_autor()', t);
	end loop;
end $$;

-- ---------------------------------------------------------------------
-- Quem é da equipa (para "Quem vai" e "Responsável"), sem abrir a tabela dos perfis
-- ---------------------------------------------------------------------
create or replace function public.equipa_membros()
returns table (id uuid, nome text)
language plpgsql stable security definer
set search_path = ''
as $$
begin
	if not public.e_ceo() then
		raise exception 'sem_permissao' using errcode = '42501';
	end if;
	return query
		select p.id, p.nome from public.perfis p where p.cargo = 'CEO' order by p.nome;
end;
$$;
revoke execute on function public.equipa_membros() from public, anon;
grant execute on function public.equipa_membros() to authenticated;
