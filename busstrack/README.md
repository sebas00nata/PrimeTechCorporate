# Site do BussTrack

Site do produto BussTrack: apresenta a app, deixa criar conta e entrar, e tem o painel do CEO.

**Publicado em:** https://sebas00nata.github.io/PrimeTechCorporate/busstrack/

> [!CAUTION]
> Não mudes o nome desta pasta. O endereço acima está nos QR codes e é para onde o Supabase manda as
> pessoas depois de entrarem na conta (`js/supabase.js`).

## Páginas

| Página | O que faz |
|---|---|
| `index.html` | Página principal do produto (secções, planos Gratuito/Premium, vídeo) |
| `login.html` | Criar conta e entrar (código por email ou palavra-passe) |
| `redefinir.html` | Escolher uma palavra-passe nova a partir do link do email |
| `app.html` | Área da conta: abre a app já com a sessão (`busstrack://entrar`) |
| `ceo.html` | Painel do CEO: números, contas, cargos e registo de mudanças (só contas com o cargo CEO) |

## Scripts (`js/`)

| Ficheiro | Para quê |
|---|---|
| `supabase.js` | Ligação ao Supabase (só a chave pública) e endereço de regresso depois do login |
| `conta.js` | Criar conta, entrar, sair, apagar conta |
| `conta-inicio.js` | No início, só carrega o código das contas a quem já tem sessão |
| `redefinir.js` | Palavra-passe nova |
| `ceo.js` | Painel do CEO |
| `script.js` | Comportamento geral da página principal |
| `animacoes.js` | Animações com GSAP |
| `tema.js` / `idioma.js` | Modo claro/escuro e língua |
| `cursor.js` | Cursor em pontinho |
| `escala.js` | Ajuste a ecrãs muito grandes (4K) |

## Outras pastas

- `imagens/`: favicons, imagem de partilha (`og-image.jpg`), fundos e vídeos.
- O kit completo do logótipo está em [`../documentacao/marca-busstrack/`](../documentacao/marca-busstrack/).

Para testar no computador: abrir `index.html` com a extensão *Live Server* do VS Code.
