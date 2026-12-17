# Otimização do site da PrimeTech (14/12/2026)

Aspeto visual verificado: capturas antes/depois (computador 1440x900 e telemóvel 390x844) de
index, sobre, produto, contactos, termos e privacidade são idênticas pixel a pixel.

## Cópia de segurança
- Tag git `backup-antes-otimizacao-2026-12-14` (estado antes das mudanças).
  Para voltar: `git checkout backup-antes-otimizacao-2026-12-14 -- site-empresa index.html`
- Pasta `D:\downloads\escola\PAP\PrimeTechCorporate_backup_2026-12-14` (index.html, site-empresa e busstrack).

## Imagens
- `site-empresa/img/apple-touch-icon.png`: 1024x1024 → 180x180 (tamanho usado pelo iOS), 19,7 KB → 4,7 KB.
- Ícones das páginas: `decoding="async"`; em Sobre nós e Contactos também `loading="lazy"`
  (já tinham width/height, por isso não há saltos na página). O logótipo do topo não foi atrasado.
- Os SVG dos ícones/fundos ficaram como estavam: quase todo o tamanho deles é um bloco de metadados
  de proveniência (C2PA) que não foi removido.

## Scripts
- `js/script.js` e `js/inicio.js` passam a carregar com `defer` (mantém a ordem; não bloqueiam o HTML).

## SEO
- Todas as páginas públicas: `link rel="canonical"`, `meta robots`, Open Graph (título, descrição,
  URL, idioma pt_PT) e `twitter:card`.
- Título do início: "PrimeTech Corporate - Tecnologia que simplifica o dia a dia".
- Descrições mais completas em Sobre nós, Produto e Termos.
- Cabeçalhos: os títulos dos cartões passaram de `h3` para `h2` (já não se salta do h1 para o h3);
  o CSS foi ajustado para manterem exatamente o mesmo estilo.
- `painel.html` (ferramenta interna) fica com `noindex, nofollow`.
- `index.html` da raiz: `lang="pt-PT"`, título, descrição, cor do tema e favicon.
- Alt das imagens: os ícones são decorativos (o texto ao lado já diz o mesmo) e mantêm `alt=""`,
  que é o correto para acessibilidade; o logótipo está dentro de um link com `aria-label`.

## Nota
- Ao mesmo tempo correu outra tarefa de otimização que também mexeu no `busstrack/` (scripts com defer,
  poster do vídeo em WebP, CSS sem uso removido) e fez o commit 5489e14, que já inclui as mudanças
  do site da empresa descritas acima. O estado anterior a tudo isto está na tag de backup (commit c4e3b68).
