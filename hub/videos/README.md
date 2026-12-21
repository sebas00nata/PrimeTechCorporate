# Vídeos do PrimeTech Hub

Os vídeos que aparecem no Início do [PrimeTech Hub](../README.md), feitos em código com o [Remotion](https://www.remotion.dev) (React).

| Vídeo | Duração | O que mostra |
|---|---|---|
| [`finais/abertura.mp4`](finais/abertura.mp4) | 4 s | O autocarro percorre uma estrada em forma de P, e a estrada passa a ser o logótipo da PrimeTech |
| [`finais/apresentacao.mp4`](finais/apresentacao.mp4) | 29 s | O BussTrack em meio minuto: a espera na paragem, a linha 901 no mapa, a app e os dois sites |

São MP4 (H.264, 1280×720, 30 imagens por segundo), sem som, que o Windows 10 e 11 tocam sem instalar nada. Ao lado de cada um está um `.png` com o último fotograma: é a imagem que fica parada no Hub.

## Mudar um vídeo

Precisa do Node.js. Nesta pasta:

```powershell
npm ci
npm run estudio   # abre o editor no browser, para ver e acertar
npm run finais    # refaz os vídeos e as imagens em finais/
```

Para refazer só um: `npm run finais -- abertura`.

- `src/marca.tsx`: cores, letras, logótipo e o ícone do autocarro.
- `src/Abertura.tsx`: a abertura.
- `src/Apresentacao.tsx` e `src/cenas/`: a apresentação, uma cena por ficheiro.
- `src/linhas.json` e `src/agua.json`: os percursos das linhas (os mesmos da app) e os rios.
- `public/app/` e `public/sites/`: imagens verdadeiras da app e dos sites.

Só entram no git o código e os vídeos finais. Cada versão nova de um vídeo fica para sempre no histórico do repositório, por isso convém gravar só as que são para usar.

## Como o Hub os mostra

- `hub/PrimeTechHub/Ui/VideoVista.cs`: toca um vídeo uma vez e fica na imagem. O leitor de vídeo só existe enquanto toca, por isso parado não gasta processador.
- `hub/PrimeTechHub/Ui/VideoFicheiro.cs`: procura o `.mp4` e o `.png` nesta pasta.
- `hub/PrimeTechHub/MainWindow.Videos.cs`: a abertura toca uma vez de cada vez que se abre o Hub; depois aparece o botão **Ver o BussTrack em 30 segundos**.

Se faltar um vídeo, se ele não abrir ou se o Windows tiver as animações desligadas, vê-se a imagem. A apresentação toca sempre que a pessoa a pede.

## Origens e licenças

- **Percursos, paragens e rios:** © contribuidores do [OpenStreetMap](https://www.openstreetmap.org/copyright) (licença ODbL). Os percursos foram calculados com o OSRM.
- **Letras:** [Sora](public/letras/LICENCA-Sora-OFL.txt) e [Inter](public/letras/LICENCA-Inter-OFL.txt), com licença SIL Open Font.
- **Logótipos e imagens da app e dos sites:** nossos. As imagens da app foram tiradas num emulador, sem conta.
- **Remotion:** licença própria, grátis para uma pessoa a título individual e para equipas até 3 pessoas ([condições](https://www.remotion.dev/docs/license)). Só interessa a quem faz os vídeos, não a quem usa o Hub.
