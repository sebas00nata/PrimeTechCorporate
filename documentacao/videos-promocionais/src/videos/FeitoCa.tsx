import type {CSSProperties, ReactNode} from 'react';
import {AbsoluteFill, useCurrentFrame, useVideoConfig} from 'remotion';
import {Assinatura, COR, ENTRAR, IR, Pessoa, SAIR, v} from '../comum';

const CORES = ['#0D4F6D', '#0096C7', '#38BDF8', '#5B7A8C'];

/** Uma frase enorme de cada vez; as palavras chegam uma a uma. */
const Frase: React.FC<{de: number; ate: number; t: ReactNode[]; tamanho: number; cor?: string; estilo?: CSSProperties}> = ({de, ate, t, tamanho, cor = COR.azul, estilo}) => {
  const f = useCurrentFrame();
  if (f < de || f >= ate) return null;
  const sai = v(f, [ate - 7, ate], [0, 1], ENTRAR);
  return (
    <div style={{position: 'absolute', fontFamily: 'Inter', fontWeight: 800, fontSize: tamanho, lineHeight: 1, letterSpacing: '-0.045em', color: cor, whiteSpace: 'pre', opacity: 1 - sai, ...estilo}}>
      {t.map((l, i) => { const e = v(f, [de + i * 7, de + i * 7 + 14]); return <div key={i} style={{translate: `${(1 - e) * -70}px 0`, opacity: Math.min(1, e * 1.6)}}>{l}</div>; })}
    </div>
  );
};

/** 9. Feito cá: 18 s, 90 por minuto (20 fotogramas por tempo). */
export const FeitoCa: React.FC = () => {
  const f = useCurrentFrame();
  const {width, height} = useVideoConfig();
  const deitado = width > height;
  const chao = deitado ? 900 : 1440;
  const G = deitado ? 170 : 176;
  const x = deitado ? 140 : 84, y = deitado ? 170 : 220;
  // A estrada é a linha do chão: desenha-se no início e acompanha o vídeo todo.
  const estrada = v(f, [0, 30], [0, 1], IR);
  const anda = v(f, [80, 110], [0, 1], IR); // três de Samora Correia, um do Porto Alto
  const junta = v(f, [180, 206], [0, 1], IR);
  const base = deitado ? 1050 : 200;
  const passo = deitado ? 150 : 170;
  const pares = deitado ? [1010, 1120, 1230, 1640] : [150, 260, 370, 790];
  const telefone = v(f, [304, 322], [0, 1], SAIR);
  return (
    <AbsoluteFill style={{background: '#fff'}}>
      <svg width={width} height={height} style={{position: 'absolute'}}>
        <path d={`M0 ${chao + 10}H${width}`} stroke={COR.azul} strokeWidth={14} strokeDasharray={`${width * estrada} ${width}`} />
        {/* duas terras */}
        {f >= 84 && f < 188 && [['Samora Correia', deitado ? 1120 : 260], ['Porto Alto', deitado ? 1640 : 790]].map(([n, cx], i) => {
          const e = v(f, [96 + i * 10, 112 + i * 10]) * (1 - v(f, [178, 187], [0, 1], IR));
          return <g key={n as string} transform={`translate(${cx} ${chao - 330})`} opacity={e}><path d="M0 0C-34-42-60-66-60-104a60 60 0 0 1 120 0C60-66 34-42 0 0Z" fill={COR.rota} transform={`translate(0 ${(1 - e) * -60})`} /><circle cy={-104} r={23} fill="#fff" transform={`translate(0 ${(1 - e) * -60})`} /><text y={64} textAnchor="middle" fontFamily="Inter" fontWeight={700} fontSize={46} letterSpacing="-0.02em" fill={COR.azul}>{n}</text></g>;
        })}
        {/* quatro colegas */}
        {CORES.map((c, i) => {
          const e = v(f, [8 + i * 7, 26 + i * 7]);
          const p0 = base + i * passo;
          const p2 = (deitado ? 1000 : 130) + i * (deitado ? 96 : 104);
          const px = p0 + (pares[i] - p0) * anda + (p2 - pares[i]) * junta;
          const passoDado = (anda > 0 && anda < 1) || (junta > 0 && junta < 1) ? Math.abs(Math.sin(f * 0.55 + i)) * 14 : 0;
          return <g key={c} transform={`translate(${px} ${chao - passoDado + (1 - e) * 60}) scale(${2.35 - junta * 0.55})`} opacity={e * (1 - v(f, [384, 398], [0, 1], IR))}><Pessoa cor={c} /></g>;
        })}
        {/* a paragem e o relógio da espera */}
        {f >= 196 && f < 398 && (() => {
          const e = v(f, [200, 218]) * (1 - v(f, [384, 398], [0, 1], IR));
          const px = deitado ? 1500 : 720;
          return <g transform={`translate(${px} ${chao + (1 - e) * 500})`}><rect x={-9} y={-420} width={18} height={424} fill={COR.azul} /><rect x={-66} y={-540} width={132} height={132} rx={34} fill={COR.rota} /><g transform="translate(0 -470) scale(3.3)"><rect x={-10} y={-10} width={20} height={17} rx={4} fill="#fff" /><rect x={-7} y={-6} width={14} height={7} rx={1.5} fill={COR.rota} /><circle cx={-5} cy={9} r={2} fill="#fff" /><circle cx={5} cy={9} r={2} fill="#fff" /></g></g>;
        })()}
        {/* e um telemóvel com a resposta */}
        {f >= 304 && f < 398 && (
          <g transform={`translate(${deitado ? 1710 : 930} ${chao - 210 + (1 - telefone) * 300}) rotate(6)`} opacity={telefone * (1 - v(f, [384, 398], [0, 1], IR))}>
            <rect x={-82} y={-168} width={164} height={336} rx={30} fill={COR.noite} /><rect x={-68} y={-146} width={136} height={292} rx={18} fill="#10314A" />
            {[0, 1, 2].map((i) => <g key={i} transform={`translate(-56 ${-116 + i * 84})`}><rect width={112} height={66} rx={14} fill="#1B4B69" /><rect x={12} y={20} width={34} height={26} rx={8} fill={i ? COR.atraso : COR.ceu} /><rect x={56} y={20} width={44} height={9} rx={4} fill="#fff" /><rect x={56} y={37} width={28} height={8} rx={4} fill="#8FB6CB" /></g>)}
          </g>
        )}
      </svg>
      <Frase de={-16} ate={80} t={['Quatro', 'colegas.']} tamanho={G * 1.16} estilo={{left: x - 6, top: y}} />
      <Frase de={82} ate={180} t={['Duas', 'terras.']} tamanho={G * 1.16} estilo={{left: x - 6, top: y}} />
      <Frase de={184} ate={300} t={['O mesmo', 'problema:']} tamanho={G} estilo={{left: x - 4, top: y}} />
      <Frase de={216} ate={300} t={['esperar às cegas.']} tamanho={G * 0.62} cor="#B4481E" estilo={{left: x, top: y + G * 2.2}} />
      <Frase de={302} ate={390} t={['Fizemos', 'uma app.']} tamanho={G} estilo={{left: x - 4, top: y}} />
      {f >= 390 && (
        <AbsoluteFill style={{background: COR.azul, clipPath: `inset(${(1 - v(f, [390, 402], [0, 1], IR)) * 100}% 0 0 0)`}}>
          <Frase de={396} ate={454} t={['Feita cá,', 'para quem', 'é de cá.']} tamanho={G * 1.06} cor="#fff" estilo={{left: x, top: deitado ? 250 : 620}} />
        </AbsoluteFill>
      )}
      <Assinatura de={450} frase={['Feito em Samora Correia', 'e Porto Alto.']} fundo="#fff" tinta={COR.azul} destaque="#0B8DB8" suave={COR.aco} />
    </AbsoluteFill>
  );
};
