import {AbsoluteFill, Img, OffthreadVideo, staticFile, useCurrentFrame} from 'remotion';
import {Assinatura, COR, ENTRAR, IR, Linhas, RECTA, Telemovel, v} from '../comum';

/* A estrada está vazia, mas a app já mostra o autocarro a caminho. Cada minuto do ecrã é um tempo da música (13 fotogramas).
   Tudo o que foi filmado vai virado ao espelho: assim o autocarro chega do lado da paragem. */
const PLANOS = [
  {ate: 99, topo: -130, cor: 'hue-rotate(-4deg) saturate(.96)'},
  {ate: 172, topo: 138, cor: 'hue-rotate(5deg) saturate(.94) brightness(1.04)'},
  {ate: 243, topo: 70, cor: 'hue-rotate(5deg) saturate(.94) brightness(1.04)'},
];
const APP = 240, ESPERA = 340, BUS = 560, JANELA = 664, FIM = 742;
const LARGO = 400, FAIXA = 138, MINUTO = 13, PRIMEIRO = 352, SAI = 516;
/** Capturas verdadeiras do ecrã Início, uma por minuto, das 11:47 às 11:59. */
const HORAS = Array.from({length: 13}, (_, i) => `app/minutos/11${47 + i}.png`);
const numero = (n: number, max: number) => String(Math.max(0, Math.min(max, n))).padStart(4, '0');
const SOMBRA = {textShadow: '0 2px 26px rgba(0,0,0,.6)'} as const;

const Quadro: React.FC<{src: string; filtro?: string}> = ({src, filtro}) => (
  <Img src={staticFile(src)} style={{position: 'absolute', left: 0, top: FAIXA, width: 1920, height: 804, objectFit: 'cover', filter: filtro}} />
);

export const TrezeMinutosEstrada: React.FC = () => {
  const f = useCurrentFrame();
  const plano = PLANOS.find((p) => f < p.ate) ?? PLANOS[2];
  const a = f - APP;
  const passo = Math.max(0, (f - PRIMEIRO) / MINUTO + 1);
  const i = f < PRIMEIRO ? 0 : Math.min(12, Math.floor(passo));
  const zoom = v(a, [26, 62], [1, 2.12], IR) + v(f, [APP + 62, SAI], [0, 0.07], RECTA);
  const desce = v(f, [SAI, SAI + 20], [0, 1], ENTRAR);
  return (
    <AbsoluteFill style={{background: '#000'}}>
      {f < 243 && (
        <AbsoluteFill style={{opacity: v(f, [0, 12], [0, 1], RECTA), transform: 'scaleX(-1)'}}>
          <OffthreadVideo muted src={staticFile('cenas/paragem.mp4')} style={{position: 'absolute', left: 0, top: plano.topo, width: 1920, height: 1097, filter: plano.cor,
            transformOrigin: '50% 0', scale: plano === PLANOS[1] ? String(v(f, [99, 172], [1, 1.035], RECTA)) : '1'}} />
        </AbsoluteFill>
      )}
      {/* o plano dela fica parado e desfoca-se quando o telemóvel entra */}
      {f >= 243 && f < ESPERA && (
        <AbsoluteFill style={{transform: 'scaleX(-1)'}}>
          <Img src={staticFile('cenas/paragem-ultimo.png')} style={{position: 'absolute', left: 0, top: PLANOS[2].topo, width: 1920, height: 1097,
            filter: `${PLANOS[2].cor} blur(${v(a, [3, 24], [0, 18], IR)}px) brightness(${v(a, [3, 24], [1, 0.62], IR)})`, scale: String(1 + v(a, [3, 24], [0, 0.06], IR))}} />
        </AbsoluteFill>
      )}
      {f >= ESPERA && f < BUS && <Quadro src={`cenas/espera/${numero(f - ESPERA, 227)}.jpg`} filtro={PLANOS[0].cor} />}
      {f >= BUS && f < JANELA && <Quadro src={`cenas/chegada/${numero(f - BUS, 105)}.jpg`} filtro={PLANOS[0].cor} />}
      {f >= JANELA && f < FIM + 16 && <Quadro src={`cenas/viagem/${numero(f - JANELA, 99)}.jpg`} />}

      {f < FIM && [0, 1].map((k) => <div key={k} style={{position: 'absolute', left: 0, [k ? 'bottom' : 'top']: 0, width: '100%', height: FAIXA, background: '#000'}} />)}

      {/* o telemóvel passa por cima das faixas: está à frente do filme */}
      {a >= 0 && f < SAI + 20 && (
        <div style={{position: 'absolute', left: 1440 - LARGO / 2, top: 540 - LARGO * 1.1, width: LARGO, height: LARGO * 2.222, translate: `0 ${v(a, [2, 26], [1050, 0]) + desce * 1500}px`, scale: String(zoom), transformOrigin: '50% 49.5%', filter: desce > 0 ? `blur(${desce * 5}px)` : undefined}}>
          <Telemovel largura={LARGO} estilo={{left: -LARGO * 0.028, top: -LARGO * 0.028, boxShadow: '0 0 0 2.4px #27384C, 0 24px 60px rgba(0,0,0,.45)'}}>
            {HORAS.map((h, k) => (k === i || k === i - 1) && (
              <Img key={h} src={staticFile(h)} style={{position: 'absolute', left: 0, top: 0, width: '100%', display: 'block', background: COR.fundo, opacity: k === i && k > 0 ? v((passo - i) * MINUTO, [0, 3], [0, 1], RECTA) : 1}} />
            ))}
          </Telemovel>
        </div>
      )}

      <Linhas de={112} ate={171} linhas={['Já passou?']} tamanho={84} estilo={{left: 110, top: 780, ...SOMBRA}} />
      <Linhas de={APP + 34} ate={ESPERA - 1} linhas={['Ainda não.', 'Faltam 13 minutos.']} passo={14} tamanho={84} estilo={{left: 110, top: 690, ...SOMBRA}} />
      <Linhas de={ESPERA + 14} ate={422} linhas={['A estrada está vazia.']} tamanho={76} estilo={{left: 110, top: 788, ...SOMBRA}} />
      <Linhas de={430} ate={SAI} linhas={['Mas ele já vem a caminho.']} tamanho={64} estilo={{left: 110, top: 796, ...SOMBRA}} />
      <Linhas de={BUS + 22} ate={JANELA} linhas={['12:00']} tamanho={84} estilo={{left: 1540, top: 780, ...SOMBRA}} />
      <Assinatura de={FIM} frase={['Sabes quando passa.']} nota="Cenas por IA e computador. Ecrãs verdadeiros da app. Horas previstas nos horários da Ribatejana." />
    </AbsoluteFill>
  );
};
