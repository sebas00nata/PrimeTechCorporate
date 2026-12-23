import {AbsoluteFill, Img, OffthreadVideo, staticFile, useCurrentFrame} from 'remotion';
import {Assinatura, COR, ImagemApp, IR, Linhas, Telemovel, v} from '../comum';

/* A cena tem três planos; os cortes são os do ficheiro (24 imagens por segundo). `topo` acerta o enquadramento entre as faixas. */
const PLANOS = [
  {ate: 99, topo: -130, cor: 'hue-rotate(-4deg) saturate(.96)'},
  {ate: 172, topo: 138, cor: 'hue-rotate(5deg) saturate(.94) brightness(1.04)'},
  {ate: 243, topo: 70, cor: 'hue-rotate(5deg) saturate(.94) brightness(1.04)'},
];
const APP = 240, CAFE = 330, FIM = 408;
const LARGO = 400; // telemóvel; ao aproximar 2,6 vezes, a captura fica quase ponto por ponto

export const TrezeMinutos: React.FC = () => {
  const f = useCurrentFrame();
  const plano = PLANOS.find((p) => f < p.ate) ?? PLANOS[2];
  const a = f - APP;
  const faixa = 138 * (1 - v(f, [APP, APP + 18], [0, 1], IR));
  const zoom = v(a, [26, 62], [1, 2.6], IR) + v(a, [62, FIM + 16 - APP], [0, 0.07], (t) => t); // depois de chegar, continua a aproximar devagar
  const perto = v(f, [99, 172], [1, 1.035], (t) => t);
  return (
    <AbsoluteFill style={{background: '#000'}}>
      {f < 243 && (
        <AbsoluteFill style={{opacity: v(f, [0, 12], [0, 1], (t) => t)}}>
          <OffthreadVideo muted src={staticFile('cenas/paragem.mp4')} style={{position: 'absolute', left: 0, top: plano.topo, width: 1920, height: 1097, filter: plano.cor,
            transformOrigin: '50% 0', scale: plano === PLANOS[1] ? String(perto) : '1'}} />
        </AbsoluteFill>
      )}
      {f >= 112 && f < 172 && (
        <Linhas de={112} ate={171} linhas={['Já passou?']} tamanho={84} estilo={{left: 110, top: 780, textShadow: '0 2px 26px rgba(0,0,0,.55)'}} />
      )}
      {a >= 0 && f < FIM + 16 && (
        <AbsoluteFill style={{opacity: v(a, [0, 10], [0, 1], IR), overflow: 'hidden', background: COR.noite}}>
          <Img src={staticFile('cenas/paragem-fim.png')} style={{position: 'absolute', left: 0, top: 0, width: 1920, height: 1097, filter: 'hue-rotate(5deg) blur(26px) brightness(.42)', scale: String(1.12 + a * 0.0004)}} />
          <div style={{position: 'absolute', left: 1330 - LARGO / 2, top: 540 - LARGO * 1.111, width: LARGO, height: LARGO * 2.222, translate: `0 ${v(a, [2, 26], [1050, 0]) - (zoom - 1) * 18}px`, scale: String(zoom), transformOrigin: '50% 53.3%'}}>
            <Telemovel largura={LARGO} estilo={{left: -LARGO * 0.028, top: -LARGO * 0.028, boxShadow: '0 0 0 2.4px #27384C, 0 30px 80px rgba(0,0,0,.5)'}}><ImagemApp ecra="inicio" largura={LARGO} /></Telemovel>
          </div>
          <Linhas de={APP + 44} ate={CAFE - 2} linhas={['13 minutos.']} tamanho={98} estilo={{left: 110, top: 480}} />
          <Linhas de={CAFE + 6} ate={FIM + 16} linhas={['Dão para', 'um café.']} tamanho={98} estilo={{left: 110, top: 424}} />
        </AbsoluteFill>
      )}
      {faixa > 0.5 && f < FIM && [0, 1].map((k) => <div key={k} style={{position: 'absolute', left: 0, [k ? 'bottom' : 'top']: 0, width: '100%', height: faixa, background: '#000'}} />)}
      <Assinatura de={FIM} frase={['Sabes quando passa.']} nota="Cenas geradas por IA. Ecrãs verdadeiros da app. Horários públicos da Ribatejana." />
    </AbsoluteFill>
  );
};
