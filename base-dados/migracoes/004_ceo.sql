-- =====================================================================
-- BussTrack · 004 · Painel do CEO (busstrack/ceo.html)
-- Só contas com o cargo CEO usam estas funções: cada uma verifica-o no servidor
-- antes de fazer seja o que for. As tabelas não ganham regras novas.
-- Pode correr-se mais de uma vez (não apaga dados).
-- =====================================================================

-- ---------------------------------------------------------------------
-- Quem é CEO
-- ---------------------------------------------------------------------
create or replace function public.e_ceo()
returns boolean
language sql stable security definer
set search_path = ''
as $$
	select exists (select 1 from public.perfis where id = auth.uid() and cargo = 'CEO');
$$;
revoke execute on function public.e_ceo() from public, anon;
grant execute on function public.e_ceo() to authenticated;

-- Para por no início de cada função do painel.
create or replace function public.ceo_exigir()
returns void
language plpgsql stable security definer
set search_path = ''
as $$
begin
	if not public.e_ceo() then
		raise exception 'sem_permissao';
	end if;
end;
$$;
revoke execute on function public.ceo_exigir() from public, anon, authenticated;

-- ---------------------------------------------------------------------
-- Registo do que os CEOs fazem no painel (só as funções escrevem e leem)
-- ---------------------------------------------------------------------
create table if not exists public.ceo_registo (
	id bigint generated always as identity primary key,
	quando timestamptz not null default now(),
	ceo_id uuid references auth.users (id) on delete set null,
	acao text not null,
	conta_id uuid,
	detalhe jsonb not null default '{}'::jsonb
);
alter table public.ceo_registo enable row level security;
revoke all on public.ceo_registo from anon, authenticated;

-- ---------------------------------------------------------------------
-- Leituras
-- ---------------------------------------------------------------------

-- Os números do separador "Resumo".
create or replace function public.ceo_resumo()
returns jsonb
language plpgsql stable security definer
set search_path = ''
as $$
declare
	r jsonb;
begin
	perform public.ceo_exigir();

	select jsonb_build_object(
		'contas', (select count(*) from public.perfis),
		'novas_7d', (select count(*) from public.perfis where criado_em > now() - interval '7 days'),
		'novas_30d', (select count(*) from public.perfis where criado_em > now() - interval '30 days'),
		'ativas_7d', (select count(*) from public.perfis p join auth.users u on u.id = p.id
			where u.last_sign_in_at > now() - interval '7 days'),
		'premium_pago', (select count(*) from public.perfis where plano = 'premium'),
		'em_experiencia', (select count(*) from public.perfis where plano = 'gratuito' and experiencia_ate > now()),
		'gratuitas', (select count(*) from public.perfis
			where plano = 'gratuito' and (experiencia_ate is null or experiencia_ate <= now())),
		'contas_com_favoritas', (select count(distinct f.utilizador_id) from public.favoritas f
			join public.perfis p on p.id = f.utilizador_id),
		'favoritas', (select count(*) from public.favoritas f join public.perfis p on p.id = f.utilizador_id),
		'ceos', (select count(*) from public.perfis where cargo = 'CEO'),
		'administradores', (select count(*) from public.administradores),
		'linhas', (select count(*) from public.linhas),
		'paragens', (select count(*) from public.paragens),
		'viagens_ativas', (select count(*) from public.viagens where ativa),
		'versao_horarios', (select versao from public.versao_horarios limit 1),
		'horarios_atualizados_em', (select atualizado_em from public.versao_horarios limit 1)
	) into r;
	return r;
end;
$$;

-- A lista do separador "Contas", com pesquisa (à letra), filtros e páginas.
-- p_plano: '' | 'premium' (pago) | 'experiencia' | 'gratuito'   ·   p_cargo: '' | 'com' | 'sem'
drop function if exists public.ceo_contas(text, text, text, int, int);
create function public.ceo_contas(
	p_pesquisa text default '',
	p_plano text default '',
	p_cargo text default '',
	p_limite int default 25,
	p_inicio int default 0
)
returns table (
	id uuid, nome text, email text, plano text, plano_efetivo text, experiencia_ate timestamptz,
	cargo text, administrador boolean, criado_em timestamptz, ultimo_acesso timestamptz,
	favoritas int, total bigint
)
language plpgsql stable security definer
set search_path = ''
as $$
#variable_conflict use_column
declare
	padrao text;
begin
	perform public.ceo_exigir();

	-- %, _ e \ procuram-se à letra.
	padrao := '%' || replace(replace(replace(btrim(coalesce(p_pesquisa, '')), '\', '\\'), '%', '\%'), '_', '\_') || '%';

	return query
	select p.id, p.nome, u.email::text, p.plano,
		case when p.plano = 'premium' or p.experiencia_ate > now() then 'premium' else 'gratuito' end,
		p.experiencia_ate, p.cargo,
		exists (select 1 from public.administradores a where a.utilizador_id = p.id),
		p.criado_em, u.last_sign_in_at,
		(select count(*) from public.favoritas f where f.utilizador_id = p.id)::int,
		count(*) over ()
	from public.perfis p
	join auth.users u on u.id = p.id
	where (p.nome ilike padrao or u.email ilike padrao)
		and case coalesce(p_plano, '')
			when 'premium' then p.plano = 'premium'
			when 'experiencia' then p.plano = 'gratuito' and p.experiencia_ate > now()
			when 'gratuito' then p.plano = 'gratuito' and (p.experiencia_ate is null or p.experiencia_ate <= now())
			else true end
		and case coalesce(p_cargo, '')
			when 'com' then p.cargo is not null
			when 'sem' then p.cargo is null
			else true end
	order by p.criado_em desc, p.id
	limit greatest(1, least(1000, coalesce(p_limite, 25)))
	offset greatest(0, coalesce(p_inicio, 0));
end;
$$;

-- Contas novas por dia (hora de Lisboa), com os dias sem contas a zero.
drop function if exists public.ceo_registos_por_dia(int);
create function public.ceo_registos_por_dia(p_dias int default 30)
returns table (dia date, novas int)
language plpgsql stable security definer
set search_path = ''
as $$
#variable_conflict use_column
declare
	hoje date := (now() at time zone 'Europe/Lisbon')::date;
	n int := greatest(1, least(90, coalesce(p_dias, 30)));
begin
	perform public.ceo_exigir();

	return query
	select d.dia::date,
		(select count(*) from public.perfis p
			where (p.criado_em at time zone 'Europe/Lisbon')::date = d.dia::date)::int
	from generate_series(hoje - (n - 1), hoje, interval '1 day') as d (dia)
	order by 1;
end;
$$;

-- Quantas contas têm cada linha como favorita (mais favoritas primeiro).
drop function if exists public.ceo_linhas_favoritas();
create function public.ceo_linhas_favoritas()
returns table (numero text, nome text, cor text, contas int)
language plpgsql stable security definer
set search_path = ''
as $$
#variable_conflict use_column
begin
	perform public.ceo_exigir();

	return query
	select l.numero, l.nome, l.cor,
		(select count(*) from public.favoritas f join public.perfis p on p.id = f.utilizador_id
			where f.linha = l.numero)::int as n
	from public.linhas l
	order by n desc, l.ordem, l.numero;
end;
$$;

-- Os horários de cada linha: viagens, paragens, primeira e última partida (minutos desde a meia-noite).
drop function if exists public.ceo_linhas_resumo();
create function public.ceo_linhas_resumo()
returns table (
	numero text, nome text, cor text, viagens_uteis int, viagens_fds int,
	paragens int, primeira_partida int, ultima_partida int
)
language plpgsql stable security definer
set search_path = ''
as $$
#variable_conflict use_column
begin
	perform public.ceo_exigir();

	return query
	with partidas as (
		-- A hora de partida de cada viagem é a da sua primeira paragem.
		select v.linha_id, h.minutos
		from public.viagens v
		join public.horas h on h.viagem_id = v.id
		where v.ativa and h.seq = (select min(h2.seq) from public.horas h2 where h2.viagem_id = v.id)
	)
	select l.numero, l.nome, l.cor,
		(select count(*) from public.viagens v where v.linha_id = l.id and v.ativa and v.dias = 'uteis')::int,
		(select count(*) from public.viagens v where v.linha_id = l.id and v.ativa and v.dias = 'fds')::int,
		(select count(distinct h.paragem_id) from public.viagens v join public.horas h on h.viagem_id = v.id
			where v.linha_id = l.id and v.ativa)::int,
		(select min(pt.minutos) from partidas pt where pt.linha_id = l.id),
		(select max(pt.minutos) from partidas pt where pt.linha_id = l.id)
	from public.linhas l
	order by l.ordem, l.numero;
end;
$$;

-- As últimas ações dos CEOs, mais recente primeiro.
drop function if exists public.ceo_atividade(int);
create function public.ceo_atividade(p_limite int default 50)
returns table (quando timestamptz, acao text, ceo_nome text, conta_nome text, detalhe jsonb)
language plpgsql stable security definer
set search_path = ''
as $$
#variable_conflict use_column
begin
	perform public.ceo_exigir();

	return query
	select r.quando, r.acao, pc.nome, coalesce(pa.nome, r.detalhe ->> 'nome'), r.detalhe
	from public.ceo_registo r
	left join public.perfis pc on pc.id = r.ceo_id
	left join public.perfis pa on pa.id = r.conta_id
	order by r.quando desc, r.id desc
	limit greatest(1, least(200, coalesce(p_limite, 50)));
end;
$$;

-- ---------------------------------------------------------------------
-- Ações (todas ficam no registo)
-- ---------------------------------------------------------------------

-- Põe ou tira um cargo. Cargo vazio ou null = tirar. "CEO" põe sempre nos administradores.
-- Recusa tirar o CEO a si próprio e deixar a empresa sem nenhum CEO.
create or replace function public.ceo_definir_cargo(p_conta uuid, p_cargo text, p_admin boolean)
returns void
language plpgsql security definer
set search_path = ''
as $$
declare
	antes text;
	nome_conta text;   -- fica no registo: a atividade lê-se mesmo depois de a conta ser apagada
	depois text := nullif(btrim(coalesce(p_cargo, '')), '');
	admin boolean := coalesce(p_admin, false) or depois = 'CEO';
begin
	perform public.ceo_exigir();

	if depois is not null and char_length(depois) > 60 then
		raise exception 'cargo_invalido';
	end if;

	-- Bloqueia os CEOs enquanto decide: dois CEOs a tirarem-se o cargo ao mesmo tempo
	-- esperam um pelo outro, e o segundo já vê a contagem certa.
	perform 1 from public.perfis where cargo = 'CEO' for update;

	select p.cargo, p.nome into antes, nome_conta from public.perfis p where p.id = p_conta for update;
	if not found then
		raise exception 'conta_nao_encontrada';
	end if;

	if antes = 'CEO' and depois is distinct from 'CEO' then
		if p_conta = auth.uid() then
			raise exception 'nao_pode_a_si_proprio';
		end if;
		if (select count(*) from public.perfis where cargo = 'CEO' and id <> p_conta) = 0 then
			raise exception 'ultimo_ceo';
		end if;
	end if;

	update public.perfis set cargo = depois where id = p_conta;
	if admin then
		insert into public.administradores (utilizador_id) values (p_conta) on conflict (utilizador_id) do nothing;
	else
		delete from public.administradores where utilizador_id = p_conta;
	end if;

	insert into public.ceo_registo (ceo_id, acao, conta_id, detalhe)
	values (auth.uid(), 'definir_cargo', p_conta, jsonb_build_object('nome', nome_conta, 'antes', antes, 'depois', depois, 'admin', admin));
end;
$$;

-- Muda o plano guardado (ex.: oferecer Premium).
create or replace function public.ceo_definir_plano(p_conta uuid, p_plano text)
returns void
language plpgsql security definer
set search_path = ''
as $$
declare
	antes text;
	nome_conta text;
begin
	perform public.ceo_exigir();

	if p_plano is null or p_plano not in ('gratuito', 'premium') then
		raise exception 'plano_invalido';
	end if;

	select p.plano, p.nome into antes, nome_conta from public.perfis p where p.id = p_conta for update;
	if not found then
		raise exception 'conta_nao_encontrada';
	end if;

	update public.perfis set plano = p_plano where id = p_conta;

	insert into public.ceo_registo (ceo_id, acao, conta_id, detalhe)
	values (auth.uid(), 'definir_plano', p_conta, jsonb_build_object('nome', nome_conta, 'antes', antes, 'depois', p_plano));
end;
$$;

-- Apaga uma conta e tudo o que é dela (perfil e favoritas vão em cascata).
-- Recusa a própria conta e contas com cargo (tira-se o cargo primeiro).
create or replace function public.ceo_apagar_conta(p_conta uuid)
returns void
language plpgsql security definer
set search_path = ''
as $$
declare
	conta record;
begin
	perform public.ceo_exigir();

	if p_conta = auth.uid() then
		raise exception 'nao_pode_a_si_proprio';
	end if;

	select p.nome, p.cargo into conta from public.perfis p where p.id = p_conta for update;
	if not found then
		raise exception 'conta_nao_encontrada';
	end if;
	if conta.cargo is not null then
		raise exception 'conta_com_cargo';
	end if;

	-- O registo guarda o nome: depois de apagar, a conta deixa de existir.
	insert into public.ceo_registo (ceo_id, acao, conta_id, detalhe)
	values (auth.uid(), 'apagar_conta', p_conta, jsonb_build_object('nome', conta.nome));

	delete from auth.users where id = p_conta;
end;
$$;

-- ---------------------------------------------------------------------
-- Permissões: só quem tem sessão chega às funções (e elas exigem CEO)
-- ---------------------------------------------------------------------
do $$
declare
	f text;
begin
	foreach f in array array[
		'public.ceo_resumo()',
		'public.ceo_contas(text, text, text, int, int)',
		'public.ceo_registos_por_dia(int)',
		'public.ceo_linhas_favoritas()',
		'public.ceo_linhas_resumo()',
		'public.ceo_atividade(int)',
		'public.ceo_definir_cargo(uuid, text, boolean)',
		'public.ceo_definir_plano(uuid, text)',
		'public.ceo_apagar_conta(uuid)'
	] loop
		execute format('revoke execute on function %s from public, anon', f);
		execute format('grant execute on function %s to authenticated', f);
	end loop;
end;
$$;
