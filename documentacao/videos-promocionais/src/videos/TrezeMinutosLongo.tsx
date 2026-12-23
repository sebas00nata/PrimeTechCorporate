import {AbsoluteFill, Img, OffthreadVideo, staticFile, useCurrentFrame} from 'remotion';
import {Assinatura, COR, ImagemApp, IR, Linhas, RECTA, Telemovel, v} from '../comum';

/* A versão completa: paragem filmada, ecrã da app, e café, autocarro e viagem desenhados em `cenas3d`.
   Tudo o que foi filmado vai virado ao espelho: assim o autocarro chega pela direita dele, do lado da paragem. */
const PLANOS = [
  {ate: 99, topo: -130, cor: 'hue-rotate(-4deg) saturate(.96)'},
  {ate: 172, topo: 138, cor: 'hue-rotate(5deg) saturate(.94) brightness(1.04)'},
  {ate: 243, topo: 70, cor: 'hue-rotate(5deg) saturate(.94) brightness(1.04)'},
];
const APP = 240, CAFE = 338, MEIA = 416, VAZIA = 464, BUS = 518, JANELA = 614, FIM = 710;
const LARGO = 400, FAIXA = 138;
const numero = (n: number, max: number) => String(Math.max(0, Math.min(max, n))).padStart(4, '0');

/** Imagem de uma sequência, no lugar entre as duas faixas pretas. */
const Quadro: React.FC<{src: string; filtro?: string; escala?: number; origem?: string; opacidade?: number}> = ({src, filtro, escala = 1, origem = '50% 50%', opacidade = 1}) => (
  <div style={{position: 'absolute', left: 0, top: FAIXA, width: 1920, height: 804, overflow: 'hidden', opacity: opacidade}}>
    <Img src={staticFile(src)} style={{width: '100%', height: '100%', objectFit: 'cover', filter: filtro, scale: String(escala), transformOrigin: origem}} />
  </div>
);
const SOMBRA = {textShadow: '0 2px 26px rgba(0,0,0,.55)'} as const;
const Hora: React.FC<{de: number; ate: number; hora: string; x?: number; escura?: boolean}> = ({de, ate, hora, x = 110, escura}) => (
  <Linhas de={de} ate={ate} linhas={[hora]} tamanho={84} cor={escura ? '#2B1E15' : undefined} estilo={{left: x, top: 780, fontVariantNumeric: 'tabular-nums', ...(escura ? {} : SOMBRA)}} />
);

export const TrezeMinutosLongo: React.FC = () => {
  const f = useCurrentFrame();
  const plano = PLANOS.find((p) => f < p.ate) ?? PLANOS[2];
  const a = f - APP;
  const faixa = f < CAFE ? FAIXA * (1 - v(f, [APP, APP + 18], [0, 1], IR)) : FAIXA;
  const zoom = v(a, [26, 62], [1, 2.6], IR) + v(a, [62, CAFE - APP], [0, 0.05], RECTA);
  return (
    <AbsoluteFill style={{background: '#000'}}>
      {f < 243 && (
        <AbsoluteFill style={{opacity: v(f, [0, 12], [0, 1], RECTA), transform: 'scaleX(-1)'}}>
          <OffthreadVideo muted src={staticFile('cenas/paragem.mp4')} style={{position: 'absolute', left: 0, top: plano.topo, width: 1920, height: 1097, filter: plano.cor,
            transformOrigin: '50% 0', scale: plano === PLANOS[1] ? String(v(f, [99, 172], [1, 1.035], RECTA)) : '1'}} />
        </AbsoluteFill>
      )}
      {/* a filmagem acaba antes de a app cobrir tudo: segura-se a última imagem, para não piscar a preto */}
      {f >= 243 && a < 12 && (
        <AbsoluteFill style={{transform: 'scaleX(-1)'}}>
          <Img src={staticFile('cenas/paragem-ultimo.png')} style={{position: 'absolute', left: 0, top: PLANOS[2].topo, width: 1920, height: 1097, filter: PLANOS[2].cor}} />
        </AbsoluteFill>
      )}
      <Linhas de={112} ate={171} linhas={['Já passou?']} tamanho={84} estilo={{left: 110, top: 780, ...SOMBRA}} />

      {a >= 0 && f < CAFE && (
        <AbsoluteFill style={{opacity: v(a, [0, 10], [0, 1], IR), overflow: 'hidden', background: COR.noite}}>
          <AbsoluteFill style={{transform: 'scaleX(-1)'}}>
            <Img src={staticFile('cenas/paragem-fim.png')} style={{position: 'absolute', left: 0, top: 0, width: 1920, height: 1097, filter: 'hue-rotate(5deg) blur(26px) brightness(.42)', scale: String(1.12 + a * 0.0004)}} />
          </AbsoluteFill>
          <div style={{position: 'absolute', left: 1330 - LARGO / 2, top: 540 - LARGO * 1.111, width: LARGO, height: LARGO * 2.222, translate: `0 ${v(a, [2, 26], [1050, 0]) - (zoom - 1) * 18}px`, scale: String(zoom), transformOrigin: '50% 53.3%'}}>
            <Telemovel largura={LARGO} estilo={{left: -LARGO * 0.028, top: -LARGO * 0.028, boxShadow: '0 0 0 2.4px #27384C, 0 30px 80px rgba(0,0,0,.5)'}}><ImagemApp ecra="inicio" largura={LARGO} /></Telemovel>
          </div>
          <Linhas de={APP + 44} ate={CAFE - 1} linhas={['13 minutos.']} tamanho={98} estilo={{left: 110, top: 480}} />
        </AbsoluteFill>
      )}

      {f >= CAFE && f < MEIA + 8 && <Quadro src={`cenas/cafe/${numero(f - CAFE, 83)}.jpg`} />}
      {f >= MEIA && f < VAZIA + 8 && <Quadro src="cenas/meia.jpg" opacidade={v(f, [MEIA, MEIA + 8], [0, 1], RECTA)} escala={v(f, [MEIA, VAZIA + 8], [1.0, 1.045], RECTA)} origem="55% 45%" />}
      {f >= VAZIA && f < BUS && <Quadro src="cenas/vazia.jpg" opacidade={v(f, [VAZIA, VAZIA + 8], [0, 1], RECTA)} escala={v(f, [VAZIA, BUS], [1.0, 1.05], RECTA)} origem="50% 45%" />}
      <Linhas de={CAFE + 10} ate={MEIA + 2} linhas={['Dão para', 'um café.']} tamanho={80} estilo={{left: 110, top: 168, ...SOMBRA}} />
      <Hora de={MEIA + 6} ate={VAZIA + 2} hora="11:52" escura />
      <Hora de={VAZIA + 6} ate={BUS} hora="11:57" escura />

      {f >= BUS && f < JANELA && <Quadro src={`cenas/autocarro/${numero(f - BUS, 99)}.jpg`} filtro={PLANOS[0].cor} />}
      <Hora de={BUS + 26} ate={JANELA} hora="12:00" x={1500} />
      {f >= JANELA && f < FIM + 16 && <Quadro src={`cenas/viagem/${numero(f - JANELA, 95)}.jpg`} />}

      {faixa > 0.5 && f < FIM && [0, 1].map((k) => <div key={k} style={{position: 'absolute', left: 0, [k ? 'bottom' : 'top']: 0, width: '100%', height: faixa, background: '#000'}} />)}
      <Assinatura de={FIM} frase={['Sabes quando passa.']} nota="Cenas geradas por IA e por computador. Ecrãs verdadeiros da app. Horários públicos da Ribatejana." />
    </AbsoluteFill>
  );
};
