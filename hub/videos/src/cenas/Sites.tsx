import {AbsoluteFill, Img, interpolate, staticFile, useCurrentFrame} from 'remotion';
import {COR, PRENDER, SAIR} from '../marca';
import {Frase} from './Texto';

const Janela: React.FC<{de: number; ficheiro: string; x: number; y: number}> = ({de, ficheiro, x, y}) => {
  const f = useCurrentFrame();
  const e = interpolate(f, [de, de + 26], [0, 1], {...PRENDER, easing: SAIR});
  return (
    <div style={{position: 'absolute', left: x, top: y + (1 - e) * 120, width: 620, opacity: e, borderRadius: 16, overflow: 'hidden', background: '#16233A',
      boxShadow: `0 0 0 2px ${COR.berma}, 0 18px 40px rgba(0,0,0,.45)`}}>
      <div style={{height: 30, display: 'flex', alignItems: 'center', gap: 8, paddingLeft: 14}}>
        {[0, 1, 2].map((i) => <div key={i} style={{width: 11, height: 11, borderRadius: 6, background: COR.berma}} />)}
      </div>
      <Img src={staticFile(`sites/${ficheiro}.png`)} style={{width: 620, display: 'block'}} />
    </div>
  );
};

/** 4,5 s: os dois sites. */
export const Sites: React.FC = () => (
  <AbsoluteFill style={{backgroundColor: COR.fundo}}>
    <Janela de={2} ficheiro="empresa" x={490} y={40} />
    <Janela de={22} ficheiro="busstrack" x={620} y={262} />
    <Frase de={8} y={150} largura={400}>Dois sites: o da empresa e o da app</Frase>
    <Frase de={40} y={360} largura={400} tamanho={30} peso={400} cor={COR.suave}>A conta que crias no site serve também na app.</Frase>
  </AbsoluteFill>
);
