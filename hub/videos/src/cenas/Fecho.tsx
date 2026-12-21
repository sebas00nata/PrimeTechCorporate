import {AbsoluteFill, Img, interpolate, staticFile, useCurrentFrame} from 'remotion';
import {COR, IR, Marca, PRENDER, SAIR} from '../marca';
import {Frase} from './Texto';

/** 4 s: o último fotograma fica parado no Hub, por isso tem de valer como imagem. */
export const Fecho: React.FC = () => {
  const f = useCurrentFrame();
  const linha = interpolate(f, [0, 40], [0, 1], {...PRENDER, easing: IR});
  const logo = interpolate(f, [10, 34], [0, 1], {...PRENDER, easing: SAIR});
  const marca = interpolate(f, [44, 60], [0, 1], {...PRENDER, easing: SAIR});
  return (
    <AbsoluteFill style={{backgroundColor: COR.fundo}}>
      <svg width={1280} height={720} style={{position: 'absolute'}}>
        <rect y={474} width={1280} height={64} fill={COR.estrada} />
        <line x1={0} x2={1280} y1={506} y2={506} stroke="#fff" strokeOpacity={0.35} strokeWidth={3} strokeDasharray="28 24" />
        <line x1={0} x2={1280 * linha} y1={506} y2={506} stroke={COR.ceu} strokeWidth={9} />
      </svg>
      <Img src={staticFile('busstrack-horizontal-negativo.svg')} style={{position: 'absolute', left: 64, top: 84, width: 760, opacity: logo}} />
      <Frase de={24} x={76} y={316} largura={900} tamanho={42}>Os autocarros de Samora Correia e arredores, no telemóvel</Frase>
      <div style={{position: 'absolute', left: 76, bottom: 72, display: 'flex', alignItems: 'center', gap: 14, opacity: marca}}>
        <Marca lado={50} />
        <span style={{fontFamily: 'Inter', fontWeight: 700, fontSize: 32, letterSpacing: '-0.02em', color: '#fff'}}>PrimeTech</span>
      </div>
    </AbsoluteFill>
  );
};
