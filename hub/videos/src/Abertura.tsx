import {getLength, getPointAtLength} from '@remotion/paths';
import {AbsoluteFill, interpolate, interpolateColors, useCurrentFrame} from 'remotion';
import {Autocarro, COR, IR, P_BASE, P_LINHA, P_PONTA, PRENDER, SAIR} from './marca';

// O caminho completo: a estrada entra por baixo do ecrã e continua no P.
const CAMINHO = P_LINHA.replace('M288 863', 'M288 2100');
const TOTAL = getLength(CAMINHO);

/** 4 s: o autocarro percorre a estrada, a estrada é o P, o P passa a logótipo. */
export const Abertura: React.FC = () => {
  const f = useCurrentFrame();
  const andado = interpolate(f, [4, 58], [0, 1], {...PRENDER, easing: IR}) * TOTAL;
  const onde = getPointAtLength(CAMINHO, Math.min(andado, TOTAL - 0.01)) ?? {x: 480, y: 607};
  const cauda = interpolate(f, [58, 72], [2100, 863], {...PRENDER, easing: IR}); // a estrada recolhe até à base do P
  const vira = interpolate(f, [66, 82], [0, 1], {...PRENDER, easing: IR}); // estrada -> logótipo
  const nome = interpolate(f, [78, 104], [0, 1], {...PRENDER, easing: SAIR});
  const lado = interpolate(vira, [0, 1], [0.62, 0.2354]);
  const x = interpolate(nome, [0, 1], [640, 306]);
  // O logótipo acaba um pouco acima do meio: por baixo fica o botão do Hub.
  const y = interpolate(nome, [0, 1], [360, 318]);
  return (
    <AbsoluteFill style={{backgroundColor: COR.fundo}}>
      <svg width={1280} height={720}>
        <defs>
          <linearGradient id="pontaA" gradientUnits="userSpaceOnUse" x1="0" y1="367" x2="0" y2="687">
            <stop offset="0" stopColor="#0E1C2B" />
            <stop offset=".47" stopColor="#0399CC" />
            <stop offset="1" stopColor="#38BDF8" />
          </linearGradient>
        </defs>
        <g transform={`translate(${x} ${y})`}>
          <rect x={-130} y={-130} width={260} height={260} rx={72} fill="#fff" opacity={vira}
            transform={`scale(${interpolate(vira, [0, 1], [1.25, 1])})`} />
          <g transform={`scale(${lado}) translate(-512 -504)`}>
            <clipPath id="corte"><rect x={0} y={0} width={1024} height={cauda} /></clipPath>
            <g clipPath="url(#corte)">
              <path d={CAMINHO} fill="none" stroke={COR.berma} strokeWidth={172} opacity={1 - vira} />
              <path d={CAMINHO} fill="none" stroke={interpolateColors(vira, [0, 1], [COR.estrada, '#0E1C2B'])} strokeWidth={160} />
              <path d={CAMINHO} fill="none" stroke="#fff" strokeOpacity={0.35 * (1 - vira)} strokeWidth={7} strokeDasharray="44 40" />
              <path d={P_PONTA} fill="url(#pontaA)" opacity={vira} />
              <path d={CAMINHO} fill="none" stroke={COR.ceu} strokeWidth={26} strokeDasharray={`${andado} ${TOTAL}`} opacity={1 - vira} />
            </g>
            <path d={P_BASE} fill="#0E1C2B" opacity={vira === 1 ? 1 : 0} />
            <path d={P_PONTA} fill="url(#pontaA)" opacity={vira === 1 ? 1 : 0} />
            <g transform={`translate(${onde.x} ${onde.y}) scale(${1 - interpolate(f, [58, 70], [0, 1], PRENDER)})`}>
              <Autocarro lado={150} />
            </g>
          </g>
        </g>
      </svg>
      <div style={{position: 'absolute', left: 470, top: y - 360, height: 720, display: 'flex', alignItems: 'center', overflow: 'hidden'}}>
        <span style={{fontFamily: 'Inter', fontWeight: 700, fontSize: 128, letterSpacing: '-0.02em', color: '#fff',
          clipPath: `inset(-20% ${100 - nome * 100}% -20% 0)`}}>PrimeTech</span>
      </div>
    </AbsoluteFill>
  );
};
