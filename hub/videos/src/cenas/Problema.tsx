import {AbsoluteFill, interpolate, useCurrentFrame} from 'remotion';
import {COR, IR, PRENDER} from '../marca';
import {Frase} from './Texto';

/** 5,5 s: o relógio avança e a estrada continua vazia. */
export const Problema: React.FC = () => {
  const f = useCurrentFrame();
  const minutos = Math.floor(interpolate(f, [20, 125], [0, 23], {...PRENDER, easing: IR}));
  const total = 7 * 60 + 2 + minutos;
  const hora = `${String(Math.floor(total / 60)).padStart(2, '0')}:${String(total % 60).padStart(2, '0')}`;
  const linha = interpolate(f, [132, 165], [0, 1400], {...PRENDER, easing: IR});
  return (
    <AbsoluteFill style={{backgroundColor: COR.fundo}}>
      <svg width={1280} height={720}>
        {/* estrada */}
        <rect y={540} width={1280} height={112} fill={COR.estrada} />
        <rect y={537} width={1280} height={3} fill={COR.berma} />
        <rect y={652} width={1280} height={3} fill={COR.berma} />
        <line x1={0} x2={1280} y1={596} y2={596} stroke="#fff" strokeOpacity={0.35} strokeWidth={4} strokeDasharray="34 30" />
        <line x1={0} x2={linha} y1={596} y2={596} stroke={COR.ceu} strokeWidth={14} />
        {/* paragem */}
        <g transform="translate(1000 0)">
          <rect x={-5} y={280} width={10} height={258} rx={5} fill={COR.berma} />
          <rect x={-46} y={222} width={92} height={92} rx={22} fill={COR.rota} />
          <g transform="translate(-30 238) scale(2.5)" fill="#fff">
            <rect x="4" y="2.5" width="16" height="16" rx="3.4" />
            <rect x="6" y="6" width="12" height="6" rx="1.3" fill={COR.rota} />
            <rect x="6.2" y="14.2" width="2.8" height="1.7" rx=".85" fill={COR.rota} />
            <rect x="15" y="14.2" width="2.8" height="1.7" rx=".85" fill={COR.rota} />
            <rect x="5.6" y="18" width="3.2" height="3.4" rx="1" />
            <rect x="15.2" y="18" width="3.2" height="3.4" rx="1" />
          </g>
        </g>
        {/* quem espera */}
        <g fill={COR.suave}>
          <circle cx={882} cy={384} r={22} />
          <rect x={856} y={414} width={52} height={74} rx={22} />
          <rect x={860} y={456} width={20} height={82} rx={9} />
          <rect x={884} y={456} width={20} height={82} rx={9} />
        </g>
      </svg>
      <div style={{position: 'absolute', left: 72, top: 84, fontFamily: 'Sora', fontWeight: 600, fontSize: 132, letterSpacing: '-0.04em',
        fontVariantNumeric: 'tabular-nums', color: minutos > 12 ? COR.atraso : COR.texto}}>{hora}</div>
      <Frase de={14} y={282} largura={660}>Esperar na paragem sem saber quando vem o autocarro.</Frase>
    </AbsoluteFill>
  );
};
