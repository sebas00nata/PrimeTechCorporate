import {loadFont} from '@remotion/fonts';
import {getLength, getPointAtLength} from '@remotion/paths';
import type {CSSProperties, ReactNode} from 'react';
import {AbsoluteFill, Easing, Img, interpolate, staticFile, useCurrentFrame, useVideoConfig} from 'remotion';
import agua from './agua.json';
import linhas from './linhas.json';
import qr from './qr.json';

const letra = (family: string, ficheiro: string, weight: string) =>
  loadFont({family, url: staticFile(`letras/${ficheiro}-latin-${weight}-normal.woff2`), weight});
letra('Sora', 'sora', '400');
letra('Sora', 'sora', '600');
letra('Sora', 'sora', '800');
letra('Inter', 'inter', '700');
letra('Inter', 'inter', '800');
letra('Archivo Narrow', 'archivo-narrow', '400');
letra('Archivo Narrow', 'archivo-narrow', '700');
letra('Bricolage Grotesque', 'bricolage-grotesque', '800');
letra('JetBrains Mono', 'jetbrains-mono', '500');

/** Paleta do guia da marca do BussTrack (documentacao/marca-busstrack). */
export const COR = {
  azul: '#0D4F6D', rota: '#00B4D8', ceu: '#38BDF8', noite: '#0B1B2A', fundo: '#0B1220', aco: '#5B7A8C',
  texto: '#F5F9FF', suave: '#A0B4CA', atraso: '#F5B54A',
} as const;

export const SAIR = Easing.bezier(0.16, 1, 0.3, 1);
export const IR = Easing.bezier(0.65, 0, 0.35, 1);
export const ENTRAR = Easing.bezier(0.7, 0, 0.84, 0);
export const RECTA = Easing.linear;

/** Vai de `x[0]` a `x[1]` entre os fotogramas `q[0]` e `q[1]`, e fica preso nas pontas. */
export const v = (f: number, q: [number, number], x: [number, number] = [0, 1], easing = SAIR) =>
  interpolate(f, q, x, {extrapolateLeft: 'clamp', extrapolateRight: 'clamp', easing});

/** Aparece em `a`, fica, e desaparece em `b`. */
export const visivel = (f: number, a: number, b: number, d = 8) => v(f, [a, a + d]) * (1 - v(f, [b - d, b], [0, 1], IR));

export const virgula = (n: number) => n.toFixed(1).replace('.', ',');

/** Número pseudoaleatório fixo para cada índice (o vídeo tem de sair sempre igual). */
export const acaso = (i: number, s = 1) => { const x = Math.sin(i * 127.1 + s * 311.7) * 43758.5453; return x - Math.floor(x); };

/* ---------- Texto ---------- */

/** Cada linha sobe de trás de uma máscara. Uma string por linha, para o corte ser escolhido e não calhar. */
export const Linhas: React.FC<{de: number; ate?: number; linhas: ReactNode[]; tamanho: number; cor?: string; passo?: number; estilo?: CSSProperties; espaco?: number}> =
  ({de, ate = 1e6, linhas: ls, tamanho, cor = COR.texto, passo = 4, estilo, espaco = 1.14}) => {
    const f = useCurrentFrame();
    if (f < de || f >= ate) return null;
    const sai = v(f, [ate - 8, ate], [0, 1], ENTRAR);
    return (
      <div style={{position: 'absolute', fontFamily: 'Sora', fontWeight: 600, fontSize: tamanho, lineHeight: espaco, color: cor, letterSpacing: '-0.02em', whiteSpace: 'pre', ...estilo}}>
        {ls.map((l, i) => {
          const e = v(f, [de + i * passo, de + i * passo + 16]);
          return (
            <div key={i} style={{overflow: 'hidden', paddingBottom: tamanho * 0.12, marginBottom: -tamanho * 0.12}}>
              <div style={{translate: `0 ${(1 - e) * 115 - sai * 115}%`}}>{l}</div>
            </div>
          );
        })}
      </div>
    );
  };

/* ---------- Marca ---------- */

/** O símbolo do kit (busstrack-simbolo-*.svg), sem alterações de forma. */
export const SimboloBuss: React.FC<{largura: number; corpo?: string; destaque?: string}> = ({largura, corpo = '#fff', destaque = COR.ceu}) => (
  <svg width={largura} height={(largura * 86) / 126} viewBox="0 -3 126 86" style={{overflow: 'visible'}}>
    <defs>
      <clipPath id="bc"><path d="M28 30H104C113 30 119 36 121 44L124 56V64C124 67.5 121.5 70 118 70H28C24.7 70 22 67.3 22 64V36C22 32.7 24.7 30 28 30Z" /></clipPath>
      <mask id="bm" maskUnits="userSpaceOnUse" x="0" y="-4" width="130" height="90">
        <rect x="0" y="-4" width="130" height="90" fill="#fff" />
        <g fill="#000">
          <rect x="29" y="36" width="20" height="13" rx="2.5" /><rect x="53" y="36" width="20" height="13" rx="2.5" /><rect x="77" y="36" width="20" height="13" rx="2.5" />
          <path d="M101 36H104C109 36 113 39.5 114.6 44L116.4 49H101Z" /><rect x="117" y="60" width="5" height="3.5" rx="1.2" />
          <circle cx="42" cy="70" r="10" /><circle cx="102" cy="70" r="10" />
        </g>
        <path d="M88 32C84 27 78 21 78 14a10 10 0 0 1 20 0c0 7-6 13-10 18z" fill="#000" stroke="#000" strokeWidth="3" strokeLinejoin="round" />
      </mask>
    </defs>
    <g stroke={destaque} strokeWidth="3.5" strokeLinecap="round"><path d="M8 41H16" /><path d="M2 51H16" /><path d="M10 61H16" /></g>
    <g mask="url(#bm)">
      <path d="M28 30H104C113 30 119 36 121 44L124 56V64C124 67.5 121.5 70 118 70H28C24.7 70 22 67.3 22 64V36C22 32.7 24.7 30 28 30Z" fill={corpo} />
      <rect x="20" y="54" width="106" height="4" fill={destaque} clipPath="url(#bc)" />
    </g>
    <path fill={corpo} fillRule="evenodd" d="M34 70a8 8 0 1 0 16 0a8 8 0 1 0 -16 0ZM39 70a3 3 0 1 0 6 0a3 3 0 1 0 -6 0ZM94 70a8 8 0 1 0 16 0a8 8 0 1 0 -16 0ZM99 70a3 3 0 1 0 6 0a3 3 0 1 0 -6 0Z" />
    <path fill={destaque} fillRule="evenodd" d="M88 32C84 27 78 21 78 14a10 10 0 0 1 20 0c0 7-6 13-10 18zM84.4 14a3.6 3.6 0 1 0 7.2 0a3.6 3.6 0 1 0 -7.2 0Z" />
  </svg>
);

const P_BASE = 'M208 863V367A222 222 0 0 1 430 145H594A222 222 0 0 1 816 367V465A222 222 0 0 1 594 687H480V527H594A62 62 0 0 0 656 465V367A62 62 0 0 0 594 305H430A62 62 0 0 0 368 367V863Z';
const P_PONTA = 'M656 367H816V465A222 222 0 0 1 594 687H480V527H594A62 62 0 0 0 656 465Z';

/** O P da PrimeTech no quadrado branco, como no site da empresa. */
export const MarcaPrimeTech: React.FC<{lado: number}> = ({lado}) => (
  <svg width={lado} height={lado} viewBox="0 0 400 400">
    <defs><linearGradient id="ponta" gradientUnits="userSpaceOnUse" x1="0" y1="367" x2="0" y2="687"><stop offset="0" stopColor="#0E1C2B" /><stop offset=".47" stopColor="#0399CC" /><stop offset="1" stopColor="#38BDF8" /></linearGradient></defs>
    <rect width="400" height="400" rx="110" fill="#fff" />
    <g transform="translate(200 200) scale(.36) translate(-512 -504)"><path d={P_BASE} fill="#0E1C2B" /><path d={P_PONTA} fill="url(#ponta)" /></g>
  </svg>
);

export const Qr: React.FC<{lado: number}> = ({lado}) => {
  const n = qr.linhas.length, m = 3; // margem branca à volta, para o telemóvel o encontrar
  return (
    <svg width={lado} height={lado} viewBox={`${-m} ${-m} ${n + 2 * m} ${n + 2 * m}`} shapeRendering="crispEdges">
      <rect x={-m} y={-m} width={n + 2 * m} height={n + 2 * m} rx={2.4} fill="#fff" shapeRendering="auto" />
      {qr.linhas.flatMap((l, y) => [...l].map((c, x) => (c === '1' ? <rect key={`${x}-${y}`} x={x} y={y} width={1} height={1} fill={COR.noite} /> : null)))}
    </svg>
  );
};

/** O fecho comum a todos os vídeos: o autocarro chega, o nome aparece, uma frase própria e o QR do site. */
export const Assinatura: React.FC<{de: number; frase: ReactNode[]; fundo?: string; tinta?: string; destaque?: string; suave?: string; selo?: ReactNode; nota?: string}> =
  ({de, frase, fundo = COR.fundo, tinta = '#fff', destaque = COR.ceu, suave = COR.suave, selo, nota}) => {
    const f = useCurrentFrame() - de;
    const {width, height} = useVideoConfig();
    if (f < 0) return null;
    const deitado = width > height;
    const x = deitado ? 170 : 96;
    const topo = deitado ? 210 : 470;
    const chega = v(f, [2, 28]);
    const e = v(f, [30, 48]);
    return (
      <AbsoluteFill style={{background: fundo, clipPath: `inset(0 ${(1 - v(f, [0, 14], [0, 1], IR)) * 100}% 0 0)`}}>
        <div style={{position: 'absolute', left: x, top: topo, translate: `${(1 - chega) * -760}px 0`}}>
          <SimboloBuss largura={330} corpo={tinta} destaque={destaque} />
        </div>
        <Linhas de={14} linhas={[<>Buss<span style={{color: destaque}}>Track</span></>]} tamanho={deitado ? 150 : 158} cor={tinta}
          estilo={{left: x, top: topo + 246, fontFamily: 'Inter', fontWeight: 800}} />
        <Linhas de={22} linhas={frase} tamanho={62} cor={tinta} estilo={{left: x, top: topo + (deitado ? 444 : 460)}} />
        <div style={{position: 'absolute', opacity: e, display: 'flex', alignItems: 'center',
          ...(deitado ? {right: 170, top: 330, flexDirection: 'column', gap: 26} : {left: x, top: topo + 690, gap: 34})}}>
          <Qr lado={deitado ? 330 : 236} />
          <div style={{fontFamily: 'Sora', fontWeight: 600, fontSize: 38, lineHeight: 1.25, color: tinta, textAlign: deitado ? 'center' : 'left'}}>
            Conhece o site<br /><span style={{fontWeight: 400, color: suave}}>do BussTrack</span>
          </div>
        </div>
        <div style={{position: 'absolute', left: x, top: deitado ? 830 : topo + 988, opacity: e, display: 'flex', alignItems: 'center', gap: 18}}>
          <MarcaPrimeTech lado={58} />
          <span style={{fontFamily: 'Inter', fontWeight: 700, fontSize: 40, letterSpacing: '-0.02em', color: tinta}}>PrimeTech</span>
          {nota && <span style={{fontFamily: 'Sora', fontWeight: 400, fontSize: 26, color: suave, marginLeft: 14}}>{nota}</span>}
        </div>
        {selo && <div style={{position: 'absolute', left: x, top: deitado ? 110 : 330}}>{selo}</div>}
      </AbsoluteFill>
    );
  };

/* ---------- Coisas que se desenham ---------- */

/** Figura simples, com os pés em (0,0) e cerca de 100 de altura. */
export const Pessoa: React.FC<{cor: string}> = ({cor}) => (
  <g fill={cor}>
    <circle cy={-86} r={14} />
    <path d="M-15-68H15a7 7 0 0 1 7 7v27a5 5 0 0 1-9 0v30a4 4 0 0 1-4 4H2v-28h-4V0h-7a4 4 0 0 1-4-4v-30a5 5 0 0 1-9 0v-27a7 7 0 0 1 7-7z" />
  </g>
);

/** Autocarro de lado, virado para a direita. Rodas no chão em y=0; 440 de comprimento, com o centro em x=0. */
export const AutocarroLado: React.FC<{corpo?: string; faixa?: string; vidro?: string; numero?: string; anda?: number; porta?: number; tinta?: string; farol?: number; dentro?: ReactNode}> =
  ({corpo = '#fff', faixa = COR.rota, vidro = '#CFE8F2', numero, anda = 0, porta = 0, tinta = COR.noite, farol = 0, dentro}) => (
    <g>
      {farol > 0 && <g opacity={0.5 * farol}><defs><linearGradient id="luzes"><stop offset="0" stopColor="#FFE9A8" /><stop offset="1" stopColor="#FFE9A8" stopOpacity="0" /></linearGradient></defs><path d="M218-52L620-92V6L270 6Z" fill="url(#luzes)" /></g>}
      <path d="M-206-172H176c22 0 36 12 40 34l8 56v46a12 12 0 0 1-12 12H-206a14 14 0 0 1-14-14v-120a14 14 0 0 1 14-14z" fill={corpo} />
      <rect x={-220} y={-66} width={444} height={14} fill={faixa} />
      {[-204, -134, -64, 6].map((x) => <rect key={x} x={x} y={-154} width={62} height={62} rx={8} fill={vidro} />)}
      {dentro}
      <path d="M150-154H174c12 0 20 7 23 20l7 42H150z" fill={vidro} />
      {/* a porta abre para dentro: vê-se o escuro */}
      <rect x={80} y={-154} width={58} height={128} rx={6} fill={tinta} opacity={0.85} />
      <rect x={80} y={-154} width={28 * (1 - porta) + 2} height={128} rx={5} fill={vidro} />
      <rect x={138 - (28 * (1 - porta) + 2)} y={-154} width={28 * (1 - porta) + 2} height={128} rx={5} fill={vidro} />
      {numero && (
        <g><rect x={140} y={-196} width={78} height={34} rx={7} fill={tinta} /><text x={179} y={-171} textAnchor="middle" fontFamily="Sora" fontWeight={600} fontSize={26} fill="#FFD25A">{numero}</text></g>
      )}
      <rect x={210} y={-54} width={14} height={16} rx={4} fill="#FFE9A8" />
      {[-134, 128].map((x) => (
        <g key={x} transform={`translate(${x} -26)`}>
          <circle r={31} fill={tinta} /><circle r={14} fill="#D9E3EA" />
          <g transform={`rotate(${anda / 0.45})`} fill={tinta}>{[0, 90, 180, 270].map((a) => <circle key={a} r={2.6} cx={8.5} transform={`rotate(${a})`} />)}</g>
        </g>
      ))}
    </g>
  );

/** Autocarro visto de frente: o marcador do mapa da app. */
export const Marcador: React.FC<{lado: number; cor?: string; fundo?: string}> = ({lado, cor = COR.ceu, fundo = COR.fundo}) => (
  <g transform={`translate(${-lado / 2} ${-lado / 2})`}>
    <rect x={-lado * 0.05} y={-lado * 0.05} width={lado * 1.1} height={lado * 1.1} rx={lado * 0.3} fill={fundo} />
    <rect width={lado} height={lado} rx={lado * 0.26} fill={cor} />
    <g transform={`translate(${lado * 0.18} ${lado * 0.18}) scale(${(lado * 0.64) / 24})`} fill="#fff">
      <rect x="4" y="2.5" width="16" height="16" rx="3.4" /><rect x="8" y="3.6" width="8" height="1.3" rx=".65" fill={cor} /><rect x="6" y="6" width="12" height="6" rx="1.3" fill={cor} />
      <rect x="6.2" y="14.2" width="2.8" height="1.7" rx=".85" fill={cor} /><rect x="15" y="14.2" width="2.8" height="1.7" rx=".85" fill={cor} />
      <rect x="5.6" y="18" width="3.2" height="3.4" rx="1" /><rect x="15.2" y="18" width="3.2" height="3.4" rx="1" />
    </g>
  </g>
);

export type Ecra = 'inicio' | 'autocarros' | 'mapa' | 'horarios';
/** Captura verdadeira da app. A dos horários foi tirada a outra hora: leva a barra de cima das outras. */
export const ImagemApp: React.FC<{ecra: Ecra; largura: number; estilo?: CSSProperties}> = ({ecra, largura, estilo}) => (
  <div style={{position: 'relative', width: largura, height: (largura * 2400) / 1080, overflow: 'hidden', ...estilo}}>
    <Img src={staticFile(`app/${ecra}.png`)} style={{width: '100%', display: 'block'}} />
    {ecra === 'horarios' && (
      <div style={{position: 'absolute', left: 0, top: 0, width: '100%', height: (largura * 130) / 1080, overflow: 'hidden'}}>
        <Img src={staticFile('app/autocarros.png')} style={{width: '100%', display: 'block'}} />
      </div>
    )}
  </div>
);

/** Telemóvel de frente, com o ecrã dado. */
export const Telemovel: React.FC<{largura: number; children: ReactNode; aro?: string; estilo?: CSSProperties}> = ({largura, children, aro = '#27384C', estilo}) => (
  <div style={{position: 'absolute', width: largura, height: (largura * 2400) / 1080, borderRadius: largura * 0.13, padding: largura * 0.028, boxSizing: 'content-box', background: '#05090F',
    boxShadow: `0 0 0 ${largura * 0.006}px ${aro}`, ...estilo}}>
    <div style={{width: largura, height: (largura * 2400) / 1080, borderRadius: largura * 0.105, overflow: 'hidden', position: 'relative', background: COR.fundo}}>{children}</div>
  </div>
);

/* ---------- Percursos verdadeiros ---------- */

const M = 2000; // Mercator simples: 1 grau de longitude = 2000
const X = (lon: number) => (lon + 9.3) * M;
const Y = (lat: number) => (39.3 - lat) * (M / Math.cos((38.98 * Math.PI) / 180));
const caminho = (p: number[][], lonPrimeiro: boolean) =>
  'M' + p.map(([a, b]) => (lonPrimeiro ? `${X(a).toFixed(1)} ${Y(b).toFixed(1)}` : `${X(b).toFixed(1)} ${Y(a).toFixed(1)}`)).join('L');

export type Percurso = {numero: string; cor: string; d: string; total: number; caixa: {x: number; y: number; w: number; h: number}; paragens: {nome: string; x: number; y: number; onde: number}[]};
export const PERCURSOS: Percurso[] = linhas.map((l) => {
  const pts = l.percurso.map(([la, lo]) => [X(lo), Y(la)]);
  const xs = pts.map((p) => p[0]), ys = pts.map((p) => p[1]);
  const d = caminho(l.percurso, false);
  // comprimentos somados ponto a ponto, para saber onde fica cada paragem no percurso
  const soma = [0];
  for (let i = 1; i < pts.length; i++) soma.push(soma[i - 1] + Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]));
  return {
    numero: l.numero, cor: l.cor, d, total: getLength(d),
    caixa: {x: Math.min(...xs), y: Math.min(...ys), w: Math.max(...xs) - Math.min(...xs), h: Math.max(...ys) - Math.min(...ys)},
    paragens: (l.paragens as [string, number, number][]).map(([nome, la, lo]) => {
      let m = 0, dist = Infinity;
      pts.forEach((p, i) => { const q = Math.hypot(p[0] - X(lo), p[1] - Y(la)); if (q < dist) { dist = q; m = i; } });
      return {nome, x: pts[m][0], y: pts[m][1], onde: soma[m] / soma[soma.length - 1]};
    }),
  };
});
export const linha = (n: string) => PERCURSOS.find((p) => p.numero === n)!;
export const pontoEm = (p: Percurso, onde: number) => getPointAtLength(p.d, Math.max(0.01, Math.min(p.total * onde, p.total - 0.01)))!;
export const AGUA = {
  estuario: caminho(agua.estuario, true) + 'Z', ilhas: agua.ilhas.map((i) => caminho(i, true) + 'Z'), rios: agua.rios.map((r) => caminho(r, true)),
};
export const CreditoMapa: React.FC<{cor?: string; estilo?: CSSProperties}> = ({cor = COR.suave, estilo}) => (
  <div style={{position: 'absolute', fontFamily: 'Sora', fontSize: 24, color: cor, ...estilo}}>© contribuidores do OpenStreetMap</div>
);
