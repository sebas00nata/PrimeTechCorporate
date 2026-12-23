# Vídeos promocionais do BussTrack

Dez vídeos curtos, cada um com o seu conceito, feitos em código com o [Remotion](https://www.remotion.dev).
Todos são verticais (1080×1920, 30 imagens por segundo). O 1, o 8 e o 9 têm também uma versão horizontal
(1920×1080), montada de propósito para esse formato.

| # | Vídeo | Duração | A ideia |
|---|---|---|---|
| 1 | Os números | 15 s | 97 pessoas do nosso questionário; 72 já esperaram sem saber |
| 2 | A conversa | 18 s | O grupo tenta adivinhar o 901 até alguém abrir a app |
| 3 | O papel | 18 s | A tabela cheia de letras, riscada até sobrar o autocarro certo |
| 4 | Um dia na lezíria | 20 s | Da madrugada à meia-noite, a horas verdadeiras |
| 5 | Cinco linhas | 15 s | 901, 903, 902, 919 e 942, com os percursos verdadeiros |
| 6 | Sem rede | 12 s | Cai a rede, ficam os horários |
| 7 | A corrida | 20 s | Três maneiras de perder o autocarro e uma de o apanhar |
| 8 | O produto | 20 s | A app em 3D, com os ecrãs verdadeiros |
| 9 | Feito cá | 18 s | Quem fez isto e porquê |
| 10 | A seguir | 15 s | O autocarro no mapa em tempo real, **em desenvolvimento** |

Os MP4 não ficam no repositório: são grandes e gravam-se de novo quando for preciso.

## Usar

```
npm install
npm run estudio                                  # ver e afinar no browser
npm run finais                                   # som + os 13 MP4, em out/finais
node ver.mjs 07-a-corrida=0,120,300              # fotogramas soltos, em out/07-a-corrida
node finais.mjs out/finais 07-a-corrida          # gravar só um
node verificar.mjs                               # conferir os MP4 gravados
```

## O que está onde

- `src/videos/`: um ficheiro por vídeo. `src/comum.tsx`: marca, assinatura com QR, telemóvel, autocarro, percursos.
- `som.mjs`: faz a música e os efeitos, só com contas. Os números são os fotogramas das cenas: se uma cena mudar de sítio, muda-se lá também.
- `public/app/`: capturas da app (segunda-feira, 21 de dezembro, 11:47).

## Regras para mexer

- Só se promete o que a app já faz. O tempo real aparece apenas no vídeo 10, sempre com «em desenvolvimento».
- As horas têm de bater certo com `app/BussTrack/Resources/Raw/horarios_ribatejana.json`.
- Onde há mapa, há «© contribuidores do OpenStreetMap». Onde há horas, «Horários públicos da Ribatejana».

## Origem e licenças

- Letras: Sora, Inter, Archivo Narrow, Bricolage Grotesque e JetBrains Mono, licença SIL OFL (textos em `public/letras/`).
- Percursos e rios: © contribuidores do OpenStreetMap (ODbL).
- Horários: horários públicos da Ribatejana.
- Som e desenhos: originais, feitos neste código.
- Remotion: tem [licença própria](https://www.remotion.dev/license), gratuita para pessoas e empresas até três pessoas.
