import {AbsoluteFill, Img, interpolate, staticFile, useCurrentFrame} from 'remotion';
import {COR, IR, PRENDER, SAIR} from '../marca';
import {Frase} from './Texto';

// Ecrãs verdadeiros da app (Android), captados no emulador e sem conta.
const L = 400;
const A = (L * 2400) / 1080;

/** 8 s: três ecrãs da app, um de cada vez. */
export const App: React.FC = () => {
  const f = useCurrentFrame();
  const entra = interpolate(f, [0, 24], [0, 1], {...PRENDER, easing: SAIR});
  const ecra = interpolate(f, [78, 96, 158, 176], [0, 1, 1, 2], {...PRENDER, easing: IR});
  // O telemóvel é mais alto do que o vídeo: sobe devagar para mostrar o que interessa.
  const sobe = interpolate(f, [24, 78, 96, 150, 176, 230], [40, -40, 40, -70, 0, -30], PRENDER);
  return (
    <AbsoluteFill style={{backgroundColor: COR.fundo}}>
      <div style={{position: 'absolute', left: 770, top: 40 + sobe + (1 - entra) * 500, width: L + 24, height: A + 24, borderRadius: 62, background: '#05090F',
        boxShadow: `0 0 0 2px ${COR.berma}`}}>
        <div style={{position: 'absolute', left: 12, top: 12, width: L, height: A, borderRadius: 50, overflow: 'hidden', background: COR.fundo}}>
          {['inicio', 'autocarros', 'mapa'].map((n, i) => (
            <Img key={n} src={staticFile(`app/${n}.png`)} style={{position: 'absolute', width: L, height: A, translate: `${(i - ecra) * L}px 0`}} />
          ))}
        </div>
      </div>
      <Frase de={14} ate={84} y={230} largura={600}>A app mostra os próximos autocarros e quantos minutos faltam</Frase>
      <Frase de={94} ate={164} y={230} largura={600}>Escolhes de onde partes, para onde vais e em que dia</Frase>
      <Frase de={174} y={230} largura={600}>E vês as linhas e as paragens no mapa</Frase>
    </AbsoluteFill>
  );
};
