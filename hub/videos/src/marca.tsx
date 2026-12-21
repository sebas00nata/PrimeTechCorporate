import {loadFont} from '@remotion/fonts';
import {Easing, staticFile} from 'remotion';

loadFont({family: 'Sora', url: staticFile('letras/sora-latin-400-normal.woff2'), weight: '400'});
loadFont({family: 'Sora', url: staticFile('letras/sora-latin-600-normal.woff2'), weight: '600'});
loadFont({family: 'Inter', url: staticFile('letras/inter-latin-700-normal.woff2'), weight: '700'});

export const COR = {
  fundo: '#0B1220', // o fundo do Hub, para o vídeo não parecer colado
  noite: '#0E1C2B',
  estrada: '#1B2B45',
  berma: '#2C3E5C',
  rota: '#0096C7',
  ceu: '#38BDF8',
  texto: '#F5F9FF',
  suave: '#A0B4CA',
  atraso: '#F5B54A',
} as const;

export const SAIR = Easing.bezier(0.16, 1, 0.3, 1);
export const IR = Easing.bezier(0.65, 0, 0.35, 1);
export const PRENDER = {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'} as const;

/** O P da versão 5 é uma só linha com 160 de largura: serve de estrada na abertura. */
export const P_LINHA = 'M288 863V367A142 142 0 0 1 430 225H594A142 142 0 0 1 736 367V465A142 142 0 0 1 594 607H480';
/** O contorno oficial (site-empresa/img/logo.svg). */
export const P_BASE = 'M208 863V367A222 222 0 0 1 430 145H594A222 222 0 0 1 816 367V465A222 222 0 0 1 594 687H480V527H594A62 62 0 0 0 656 465V367A62 62 0 0 0 594 305H430A62 62 0 0 0 368 367V863Z';
export const P_PONTA = 'M656 367H816V465A222 222 0 0 1 594 687H480V527H594A62 62 0 0 0 656 465Z';

/** Autocarro visto de frente, igual ao marcador do mapa da app e da apresentação. */
export const Autocarro: React.FC<{lado: number; cor?: string}> = ({lado, cor = COR.ceu}) => (
  <g transform={`translate(${-lado / 2} ${-lado / 2})`}>
    <rect x={-lado * 0.05} y={-lado * 0.05} width={lado * 1.1} height={lado * 1.1} rx={lado * 0.3} fill={COR.fundo} />
    <rect width={lado} height={lado} rx={lado * 0.26} fill={cor} />
    <g transform={`translate(${lado * 0.18} ${lado * 0.18}) scale(${(lado * 0.64) / 24})`} fill="#fff">
      <rect x="4" y="2.5" width="16" height="16" rx="3.4" />
      <rect x="8" y="3.6" width="8" height="1.3" rx=".65" fill={cor} />
      <rect x="6" y="6" width="12" height="6" rx="1.3" fill={cor} />
      <rect x="6.2" y="14.2" width="2.8" height="1.7" rx=".85" fill={cor} />
      <rect x="15" y="14.2" width="2.8" height="1.7" rx=".85" fill={cor} />
      <rect x="5.6" y="18" width="3.2" height="3.4" rx="1" />
      <rect x="15.2" y="18" width="3.2" height="3.4" rx="1" />
    </g>
  </g>
);

/** O P no quadrado branco, como no topo do site da empresa. */
export const Marca: React.FC<{lado: number}> = ({lado}) => (
  <svg width={lado} height={lado} viewBox="0 0 400 400">
    <defs>
      <linearGradient id="ponta" gradientUnits="userSpaceOnUse" x1="0" y1="367" x2="0" y2="687">
        <stop offset="0" stopColor="#0E1C2B" />
        <stop offset=".47" stopColor="#0399CC" />
        <stop offset="1" stopColor="#38BDF8" />
      </linearGradient>
    </defs>
    <rect width="400" height="400" rx="110" fill="#fff" />
    <g transform="translate(200 200) scale(.36) translate(-512 -504)">
      <path d={P_BASE} fill="#0E1C2B" />
      <path d={P_PONTA} fill="url(#ponta)" />
    </g>
  </svg>
);
