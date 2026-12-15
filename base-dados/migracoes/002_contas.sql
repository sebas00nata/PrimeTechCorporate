-- =====================================================================
-- BussTrack · 002 · Contas (perfis, favoritas, códigos para passar a sessão para a app)
-- As contas são as do Supabase Auth: as mesmas no site e na app.
-- Pode correr-se mais de uma vez. Precisa do 001.
-- =====================================================================

create extension if not exists pgcrypto with schema extensions;

-- ---------------------------------------------------------------------
-- Perfis: um por conta. O utilizador só muda o nome.
-- ---------------------------------------------------------------------
create table if not exists public.perfis (
	id uuid primary key references auth.users (id) on delete cascade,
	nome text not null check (char_length(btrim(nome)) between 1 and 80),
	plano text not null default 'gratuito' check (plano in ('gratuito', 'premium')),
	-- Escolher Premium ao criar conta dá 7 dias de experiência (sem pagamentos ainda).
	experiencia_ate timestamptz,
	criado_em timestamptz not null default now()
);
alter table public.perfis enable row level security;

-- Cargo na PrimeTech Corporate (ex.: "CEO"). Vazio nos passageiros. Só o servidor o põe:
-- nunca vem dos dados do registo, que quem cria a conta escreve como quer.
alter table public.perfis add column if not exists cargo text
	check (cargo is null or char_length(btrim(cargo)) between 1 and 60);

drop policy if exists "o próprio lê" on public.perfis;
create policy "o próprio lê" on public.perfis for select to authenticated using (id = auth.uid());
drop policy if exists "o próprio muda o nome" on public.perfis;
create policy "o próprio muda o nome" on public.perfis for update to authenticated using (id = auth.uid()) with check (id = auth.uid());

-- O plano, a experiência e o cargo só os muda o servidor.
-- Os projetos novos do Supabase não dão permissões às tabelas novas: dão-se aqui.
revoke insert, update, delete on public.perfis from anon, authenticated;
grant select on public.perfis to authenticated;
grant update (nome) on public.perfis to authenticated;

-- Cria o perfil quando a conta nasce (no site ou na app).
create or replace function public.criar_perfil()
returns trigger
language plpgsql security definer
set search_path = ''
as $$
declare
	nome_escrito text := nullif(btrim(coalesce(new.raw_user_meta_data ->> 'nome', '')), '');
begin
	-- As contas dos condutores não são de passageiros: não têm perfil.
	if new.email like '%@condutores.busstrack.invalid' then
		return new;
	end if;

	insert into public.perfis (id, nome, experiencia_ate)
	values (
		new.id,
		left(coalesce(nome_escrito, split_part(new.email, '@', 1), 'Passageiro'), 80),
		case when new.raw_user_meta_data ->> 'plano' = 'premium' then now() + interval '7 days' end
	)
	on conflict (id) do nothing;
	return new;
end;
$$;

drop trigger if exists contas_criar_perfil on auth.users;
create trigger contas_criar_perfil
	after insert on auth.users
	for each row execute function public.criar_perfil();

-- O perfil de quem pede, com o plano efetivo (Premium durante a experiência) e o cargo.
-- O "drop" é preciso porque a lista de colunas devolvidas mudou (juntou-se o cargo).
drop function if exists public.meu_perfil();
create function public.meu_perfil()
returns table (nome text, plano text, experiencia_ate timestamptz, cargo text)
language sql stable security definer
set search_path = ''
as $$
	select p.nome,
		case when p.plano = 'premium' or p.experiencia_ate > now() then 'premium' else 'gratuito' end,
		p.experiencia_ate,
		p.cargo
	from public.perfis p
	where p.id = auth.uid();
$$;
revoke execute on function public.meu_perfil() from public, anon;
grant execute on function public.meu_perfil() to authenticated;

-- Dá um cargo da empresa a uma conta, procurada pelo nome do perfil (assim não é preciso
-- escrever emails nos ficheiros). Com admin = true, a conta também passa a administradora.
-- Só se corre no SQL Editor (dono da base de dados): nenhum cliente a pode chamar.
-- Exemplo: select public.dar_cargo('Sebastião Torres', 'CEO', true);
create or replace function public.dar_cargo(p_nome text, p_cargo text, p_admin boolean)
returns uuid
language plpgsql security definer
set search_path = ''
as $$
declare
	encontrados uuid[];
	conta uuid;
begin
	select array_agg(p.id) into encontrados
	from public.perfis p
	where lower(btrim(p.nome)) = lower(btrim(p_nome));

	if encontrados is null then
		raise exception 'conta_nao_encontrada';
	elsif cardinality(encontrados) > 1 then
		raise exception 'nome_repetido';
	end if;
	conta := encontrados[1];

	update public.perfis set cargo = nullif(btrim(p_cargo), '') where id = conta;
	if p_admin then
		insert into public.administradores (utilizador_id) values (conta)
		on conflict (utilizador_id) do nothing;
	end if;
	return conta;
end;
$$;
revoke execute on function public.dar_cargo(text, text, boolean) from public, anon, authenticated;

-- ---------------------------------------------------------------------
-- Favoritas: linhas guardadas na conta
-- ---------------------------------------------------------------------
create table if not exists public.favoritas (
	utilizador_id uuid not null references auth.users (id) on delete cascade,
	linha text not null references public.linhas (numero) on update cascade on delete cascade,
	criada_em timestamptz not null default now(),
	primary key (utilizador_id, linha)
);
alter table public.favoritas enable row level security;

drop policy if exists "o próprio gere" on public.favoritas;
create policy "o próprio gere" on public.favoritas for all to authenticated
	using (utilizador_id = auth.uid()) with check (utilizador_id = auth.uid());
grant select, insert, delete on public.favoritas to authenticated;

-- Substitui as favoritas de quem pede pela lista dada (a app envia sempre a lista toda).
-- Números de linhas que não existem são ignorados. Devolve as que ficaram.
create or replace function public.guardar_favoritas(numeros text[])
returns text[]
language plpgsql security definer
set search_path = ''
as $$
declare
	eu uuid := auth.uid();
	ficaram text[];
begin
	if eu is null then
		raise exception 'sem_sessao' using errcode = '28000';
	end if;

	delete from public.favoritas f
	where f.utilizador_id = eu and not (f.linha = any (coalesce(numeros, '{}')));

	insert into public.favoritas (utilizador_id, linha)
	select eu, l.numero from public.linhas l where l.numero = any (coalesce(numeros, '{}'))
	on conflict do nothing;

	select coalesce(array_agg(f.linha order by f.linha), '{}') into ficaram
	from public.favoritas f where f.utilizador_id = eu;
	return ficaram;
end;
$$;
revoke execute on function public.guardar_favoritas(text[]) from public, anon;
grant execute on function public.guardar_favoritas(text[]) to authenticated;

-- As favoritas de quem pede, por ordem (a app junta-as às do telemóvel ao entrar).
create or replace function public.as_minhas_favoritas()
returns text[]
language sql stable security definer
set search_path = ''
as $$
	select coalesce(array_agg(f.linha order by f.linha), '{}')
	from public.favoritas f
	where f.utilizador_id = auth.uid();
$$;
revoke execute on function public.as_minhas_favoritas() from public, anon;
grant execute on function public.as_minhas_favoritas() to authenticated;

-- ---------------------------------------------------------------------
-- Códigos de uso único: passar a sessão do site para a app
-- ---------------------------------------------------------------------
create table if not exists public.codigos_app (
	hash text primary key,                                  -- SHA-256 (hex) do código; o código não se guarda
	utilizador_id uuid not null references auth.users (id) on delete cascade,
	criado_em timestamptz not null default now(),
	expira_em timestamptz not null,
	usado_em timestamptz
);
create index if not exists codigos_app_utilizador on public.codigos_app (utilizador_id, criado_em);
alter table public.codigos_app enable row level security;
-- Sem políticas: nenhum cliente lê nem escreve.
revoke all on public.codigos_app from anon, authenticated;

-- O site chama-a com a sessão iniciada. Devolve um código que vale 60 s e só se usa uma vez.
create or replace function public.criar_codigo_app()
returns text
language plpgsql security definer
set search_path = ''
as $$
declare
	eu uuid := auth.uid();
	codigo text;
begin
	if eu is null then
		raise exception 'sem_sessao' using errcode = '28000';
	end if;

	if (select count(*) from public.codigos_app c
		where c.utilizador_id = eu and c.criado_em > now() - interval '1 minute') >= 5 then
		raise exception 'demasiados_codigos';
	end if;

	delete from public.codigos_app c where c.utilizador_id = eu and c.expira_em < now();

	-- 32 bytes aleatórios em base64url (43 caracteres, sem "=").
	codigo := rtrim(translate(encode(extensions.gen_random_bytes(32), 'base64'), '+/', '-_'), '=');

	insert into public.codigos_app (hash, utilizador_id, expira_em)
	values (encode(extensions.digest(codigo, 'sha256'), 'hex'), eu, now() + interval '60 seconds');

	return codigo;
end;
$$;
revoke execute on function public.criar_codigo_app() from public, anon;
grant execute on function public.criar_codigo_app() to authenticated;

-- Só a Edge Function entrar-com-codigo (service_role) a chama. Marca o código como usado
-- numa só operação (dois pedidos ao mesmo tempo: só um ganha) e devolve a conta, ou null.
create or replace function public.trocar_codigo_app(codigo text)
returns uuid
language sql security definer
set search_path = ''
as $$
	update public.codigos_app c
	set usado_em = now()
	where c.hash = encode(extensions.digest(coalesce(codigo, ''), 'sha256'), 'hex')
		and c.usado_em is null
		and c.expira_em > now()
	returning c.utilizador_id;
$$;
revoke execute on function public.trocar_codigo_app(text) from public, anon, authenticated;
grant execute on function public.trocar_codigo_app(text) to service_role;

notify pgrst, 'reload schema';
