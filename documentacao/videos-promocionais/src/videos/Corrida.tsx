import type {ReactNode} from 'react';
import {AbsoluteFill, useCurrentFrame} from 'remotion';
import {Assinatura, AutocarroLado, COR, ENTRAR, IR, Linhas, SAIR, v} from '../comum';

const TINTA = '#17202C', CHAO = 1420;
type Pose = {tronco: number; coxaA: number; pernaA: number; coxaB: number; pernaB: number; bracoA: number; maoA: number; bracoB: number; maoB: number; salto?: number};

const fim = (x: number, y: number, a: number, c: number): [number, number] => [x + Math.sin((a * Math.PI) / 180) * c, y + Math.cos((a * Math.PI) / 180) * c];
const T = (p: [number, number][]) => 'M' + p.map((q) => q.map((n) => n.toFixed(1)).join(' ')).join('L');

/** Boneco articulado. A anca fica em (0,-150); os ângulos contam-se a partir da vertical para baixo, positivos para a frente. */
const Boneco: React.FC<{p: Pose; olhos?: 'normal' | 'aflito' | 'feliz'; naMao?: ReactNode; suor?: boolean}> = ({p, olhos = 'normal', naMao, suor}) => {
  const anca: [number, number] = [0, -150 - (p.salto ?? 0)];
  const ombro = fim(anca[0], anca[1], 180 - p.tronco, 128);
  const cabeca = fim(anca[0], anca[1], 180 - p.tronco, 196);
  const perna = (c: number, j: number) => { const k = fim(...anca, c, 78); const t = fim(...k, j, 78); return [anca, k, t, [t[0] + 24, t[1]] as [number, number]]; };
  const braco = (c: number, j: number) => { const k = fim(...ombro, c, 60); return [ombro, k, fim(...k, j, 58)]; };
  const A = braco(p.bracoA, p.maoA), B = braco(p.bracoB, p.maoB);
  return (
    <g fill="none" stroke={TINTA} strokeWidth={24} strokeLinecap="round" strokeLinejoin="round">
      <path d={T(B)} stroke="#3B4858" /><path d={T(perna(p.coxaB, p.pernaB))} stroke="#3B4858" />
      <g transform={`translate(${ombro[0]} ${ombro[1]}) rotate(${p.tronco})`}><rect x={-62} y={-6} width={52} height={92} rx={20} fill="#E5533D" stroke="none" /><rect x={-56} y={34} width={40} height={36} rx={9} fill="#B93C29" stroke="none" /></g>
      <path d={T([ombro, anca])} strokeWidth={34} /><path d={T(perna(p.coxaA, p.pernaA))} />
      <circle cx={cabeca[0]} cy={cabeca[1]} r={50} fill="#fff" strokeWidth={13} />
      <g transform={`translate(${cabeca[0]} ${cabeca[1]})`} stroke="none" fill={TINTA}>
        {olhos === 'feliz' ? <g fill="none" stroke={TINTA} strokeWidth={7}><path d="M4-10q7-10 14 0" /><path d="M26-10q6-10 12 0" /><path d="M8 12q14 16 28 0" /></g>
          : <g><circle cx={11} cy={-8} r={olhos === 'aflito' ? 7 : 6} /><circle cx={33} cy={-8} r={olhos === 'aflito' ? 7 : 6} />{olhos === 'aflito' ? <ellipse cx={24} cy={18} rx={9} ry={12} /> : <rect x={12} y={14} width={22} height={6} rx={3} />}</g>}
      </g>
      {suor && <g stroke="none" fill="#0096C7"><path d={`M${cabeca[0] - 58} ${cabeca[1] - 34}q-16 18 0 24q14-6 0-24z`} /><path d={`M${cabeca[0] - 84} ${cabeca[1] - 2}q-12 14 0 19q11-5 0-19z`} /></g>}
      <path d={T(A)} />
      {naMao && <g transform={`translate(${A[2][0]} ${A[2][1]})`} stroke="none">{naMao}</g>}
    </g>
  );
};

const correr = (f: number, r = 0.62): Pose => {
  const a = f * r, s = Math.sin(a), c = Math.cos(a);
  return {tronco: 14, coxaA: 12 + s * 52, pernaA: 12 + s * 52 - 46 + c * 42, coxaB: 12 - s * 52, pernaB: 12 - s * 52 - 46 - c * 42, bracoA: -s * 58, maoA: -s * 58 + 78, bracoB: s * 58, maoB: s * 58 + 78, salto: Math.abs(c) * 20};
};
const andar = (f: number): Pose => {
  const s = Math.sin(f * 0.26), c = Math.cos(f * 0.26);
  return {tronco: 2, coxaA: s * 26, pernaA: s * 26 - 12 + c * 12, coxaB: -s * 26, pernaB: -s * 26 - 12 - c * 12, bracoA: 28, maoA: 118, bracoB: s * 26, maoB: s * 26 + 14, salto: Math.abs(c) * 5};
};
const PARADO: Pose = {tronco: 0, coxaA: 5, pernaA: 0, coxaB: -5, pernaB: -4, bracoA: 28, maoA: 118, bracoB: -8, maoB: 4};
const CANSADO: Pose = {tronco: 48, coxaA: 24, pernaA: -14, coxaB: -6, pernaB: -10, bracoA: 10, maoA: -4, bracoB: 16, maoB: 2};
const SENTADO: Pose = {tronco: -6, coxaA: 84, pernaA: 28, coxaB: 74, pernaB: 14, bracoA: 72, maoA: 96, bracoB: -34, maoB: -84};

const Cafe = <g><path d="M-14-26H16L12 16H-10Z" fill="#fff" stroke={TINTA} strokeWidth={6} /><rect x={-18} y={-36} width={38} height={12} rx={4} fill="#0096C7" /></g>;
const Riscos: React.FC<{f: number; x: number; y: number}> = ({f, x, y}) => (
  <g stroke={TINTA} strokeWidth={9} strokeLinecap="round">{[0, 1, 2, 3].map((i) => { const k = ((f * 13 + i * 71) % 180); return <path key={i} d={`M${x - k} ${y + i * 72}h-${64 + (i % 2) * 44}`} opacity={1 - k / 180} />; })}</g>
);
const Fumo: React.FC<{f: number; x: number; y: number; cor?: string}> = ({f, x, y, cor = '#fff'}) => (
  <g fill={cor}>{Array.from({length: 9}, (_, i) => { const k = ((f * 1.0 + i * 3.1) % 28) / 28; return <circle key={i} cx={x - k * 330} cy={y - Math.sin(i * 2.1) * 34 * k - k * 26} r={14 + k * 52} opacity={0.95 * (1 - k)} />; })}</g>
);

const Autocarro: React.FC<{x: number; f: number; porta?: number; dentro?: ReactNode; abana?: number}> = ({x, f, porta = 0, dentro, abana = 0}) => (
  <g transform={`translate(${x} ${CHAO + Math.sin(f * 1.1) * abana}) scale(1.75)`}><AutocarroLado corpo={COR.azul} faixa={COR.ceu} vidro="#D5EFFA" numero="901" anda={x / 1.75} porta={porta} dentro={dentro} /></g>
);

/** Um touro de desenho animado: estamos no Ribatejo. */
const Touro: React.FC<{f: number}> = ({f}) => {
  const s = Math.sin(f * 0.75);
  return (
    <g>
      {[[-120, s], [-84, -s], [96, -s], [132, s]].map(([x, k], i) => <path key={i} d={`M${x} -120L${x + k * 46} -58L${x + k * 62 - 14} -4`} stroke={i % 2 ? '#231A16' : '#3A2C25'} strokeWidth={30} strokeLinecap="round" strokeLinejoin="round" fill="none" />)}
      <path d={`M-160-190q-60 ${20 + s * 30}-70 ${76 + s * 18}`} stroke="#231A16" strokeWidth={13} fill="none" strokeLinecap="round" />
      <path d="M-170-190q10-70 110-64q70-26 130-26q86 0 104 74q8 74-54 106H-110q-68-14-60-90z" fill="#231A16" />
      <g transform={`translate(196 -196) rotate(${8 + s * 6})`}><path d="M-46-44q50-30 88 4q34 40 34 70q-6 34-44 26q-60-8-84-50z" fill="#33261F" /><path d="M6-52q-4-54 44-66q-10 34 2 62z" fill="#F4EBD8" /><path d="M-26-46q-34-32-12-74q10 36 36 56z" fill="#F4EBD8" /><circle cx={28} cy={-8} r={8} fill="#fff" /><circle cx={30} cy={-7} r={4} fill="#000" /><ellipse cx={58} cy={34} rx={9} ry={7} fill="#C98F86" /></g>
    </g>
  );
};

const Cena: React.FC<{de: number; ate: number; fundo: string; children: (f: number) => ReactNode}> = ({de, ate, fundo, children}) => {
  const f = useCurrentFrame();
  if (f < de || f >= ate + 8) return null;
  return (
    <AbsoluteFill style={{background: fundo, clipPath: de ? `inset(0 0 0 ${(1 - v(f, [de, de + 8], [0, 1], IR)) * 100}%)` : undefined}}>
      <svg width={1080} height={1920}>
        <path d={`M0 ${CHAO + 8}H1080`} stroke={TINTA} strokeWidth={12} />
        <g stroke={TINTA} strokeWidth={9} strokeLinecap="round" opacity={0.35}>{[0, 1, 2, 3, 4].map((i) => <path key={i} d={`M${80 + i * 230} ${CHAO + 70 + (i % 2) * 60}h${70 + (i % 3) * 30}`} />)}</g>
        {children(f - de)}
      </svg>
    </AbsoluteFill>
  );
};

/** 7. A corrida: 20 s, 150 por minuto (12 fotogramas por tempo). */
export const Corrida: React.FC = () => {
  const f = useCurrentFrame();
  const Titulo = (p: {de: number; ate: number; n: string; t: string[]}) => (
    <>
      <Linhas de={p.de} ate={p.ate} linhas={[p.n]} tamanho={52} cor={TINTA} estilo={{left: 90, top: 200}} />
      <Linhas de={p.de + 4} ate={p.ate} linhas={p.t} tamanho={112} cor={TINTA} espaco={1.02} estilo={{left: 86, top: 284, fontFamily: 'Bricolage Grotesque', fontWeight: 800}} />
    </>
  );
  return (
    <AbsoluteFill style={{background: '#FFD25A'}}>
      <Cena de={0} ate={72} fundo="#FFD25A">{(t) => (
        <><Autocarro x={820 + v(t, [40, 72], [0, 420], ENTRAR)} f={t} abana={2} /><Riscos f={t} x={150} y={CHAO - 330} /><g transform={`translate(${330 + Math.sin(t * 0.12) * 14} ${CHAO}) scale(1.28)`}><Boneco p={correr(t)} olhos="aflito" suor /></g></>
      )}</Cena>
      <Cena de={72} ate={156} fundo="#FFD25A">{(t) => {
        const cai = v(t, [44, 54], [0, 1], SAIR);
        return <><Autocarro x={800 + v(t, [22, 60], [0, 900], ENTRAR)} f={t} abana={2} /><Fumo f={t} x={610 + v(t, [22, 60], [0, 900], ENTRAR)} y={CHAO - 40} cor="#8D7A45" />
          <g transform={`translate(${v(t, [0, 40], [140, 470])} ${CHAO}) scale(1.28)`}><Boneco p={cai > 0.3 ? {...CANSADO, tronco: 48 + Math.sin(t * 0.5) * 4} : correr(t + 72, 0.7)} olhos="aflito" suor /></g></>;
      }}</Cena>
      <Cena de={156} ate={252} fundo="#7FD3EE">{(t) => {
        const x = v(t, [6, 58], [-260, 560], IR) + v(t, [58, 84], [0, 1100], ENTRAR);
        const y = -Math.max(0, Math.sin(v(t, [52, 92], [0, 1], (n) => n) * Math.PI)) * 420;
        return <><Autocarro x={650 + v(t, [30, 74], [0, 260], IR)} f={t} abana={1} /><Fumo f={t} x={x - 90} y={CHAO - 150 + y} />
          <g transform={`translate(${x} ${CHAO + y}) rotate(${y * 0.05}) scale(1.28)`}>
            {/* cadeira de escritório */}
            <g stroke={TINTA} strokeWidth={13} strokeLinecap="round" fill="none"><path d="M-6-104V-46M-60-24L-6-46L48-24" /><path d="M-62-118H52" stroke="#6B4FA0" strokeWidth={26} /><path d="M-66-128L-84-250" stroke="#6B4FA0" strokeWidth={24} /></g>
            <circle cx={-60} cy={-12} r={12} fill={TINTA} /><circle cx={48} cy={-12} r={12} fill={TINTA} />
            <g transform="translate(0 26)"><Boneco p={SENTADO} olhos="aflito" /></g>
            {/* extintor */}
            <g transform="translate(-88 -196) rotate(-90)"><rect x={-20} y={-44} width={40} height={92} rx={16} fill="#D8392B" /><rect x={-9} y={-64} width={18} height={24} fill={TINTA} /></g>
          </g></>;
      }}</Cena>
      <Cena de={252} ate={348} fundo="#F39A6B">{(t) => {
        const foge = v(t, [50, 88], [0, 1300], ENTRAR); // o touro vira-se para o outro lado
        return <><Autocarro x={830 + v(t, [30, 80], [0, 620], ENTRAR)} f={t} abana={2} /><Riscos f={t} x={foge ? 1500 : 130} y={CHAO - 420} />
          <g transform={`translate(${v(t, [0, 46], [-240, 350]) - foge} ${CHAO - Math.abs(Math.sin(t * 0.38)) * 26}) scale(${foge ? -1.28 : 1.28} 1.28)`}>
            <g transform="translate(-10 -104)"><Boneco p={{...SENTADO, tronco: 4 + Math.sin(t * 0.5) * 12, bracoB: -150 + Math.sin(t * 0.6) * 24, maoB: -170, coxaA: 40, pernaA: -8, coxaB: 34, pernaB: -14}} olhos="aflito" suor /></g>
            <Touro f={t} />
          </g></>;
      }}</Cena>
      <Cena de={348} ate={508} fundo="#CDEFD9">{(t) => {
        const chega = v(t, [30, 76], [-520, 545], SAIR), sai = v(t, [128, 160], [0, 1250], ENTRAR);
        const entrou = t >= 112;
        const xb = chega + sai;
        const pe = v(t, [92, 112], [0, 1], IR);
        const porta = v(t, [78, 88], [0, 1], IR) * (1 - v(t, [114, 124], [0, 1], IR));
        return <>
          <g><rect x={966} y={CHAO - 430} width={16} height={436} fill={TINTA} /><rect x={914} y={CHAO - 540} width={120} height={120} rx={30} fill={COR.rota} /><g transform={`translate(974 ${CHAO - 484}) scale(3)`}><rect x={-10} y={-10} width={20} height={17} rx={4} fill="#fff" /><rect x={-7} y={-6} width={14} height={7} rx={1.5} fill={COR.rota} /></g></g>
          <Autocarro x={xb} f={t} porta={porta} abana={t > 76 && t < 126 ? 0 : 1.5} dentro={entrou ? <g transform="translate(37 -112)"><circle r={20} fill="#fff" stroke={TINTA} strokeWidth={6} /><path d="M2-4q3-5 6 0M10-4q3-5 6 0M4 6q6 6 11 0" stroke={TINTA} strokeWidth={3} fill="none" strokeLinecap="round" /></g> : null} />
          {!entrou && <g transform={`translate(${v(t, [0, 44], [60, 850], (n) => n) - pe * 110} ${CHAO - pe * 26}) scale(${1.28 - pe * 0.22})`} opacity={1 - v(t, [106, 112])}><Boneco p={t < 44 ? andar(t) : PARADO} olhos="feliz" naMao={Cafe} /></g>}
        </>;
      }}</Cena>

      <Linhas de={-20} ate={70} linhas={['Todos', 'conhecemos', 'esta corrida.']} tamanho={132} cor={TINTA} espaco={1.02} estilo={{left: 84, top: 210, fontFamily: 'Bricolage Grotesque', fontWeight: 800}} />
      <Titulo de={76} ate={154} n="Tentativa 1" t={['A correr.']} />
      <Titulo de={160} ate={250} n="Tentativa 2" t={['A jato.']} />
      <Titulo de={256} ate={346} n="Tentativa 3" t={['À moda do', 'Ribatejo.']} />
      <Titulo de={352} ate={432} n="Tentativa 4" t={['Viu a hora', 'na app.']} />
      <Linhas de={436} ate={508} linhas={['Com tempo', 'para o café.']} tamanho={112} cor={TINTA} espaco={1.02} estilo={{left: 86, top: 284, fontFamily: 'Bricolage Grotesque', fontWeight: 800}} />
      <Assinatura de={510} frase={['Chega antes', 'do autocarro.']} fundo="#FFD25A" tinta={COR.azul} destaque="#00728F" suave="#5F5326" />
    </AbsoluteFill>
  );
};
