import type {CSSProperties, ReactNode} from 'react';
import {AbsoluteFill, useCurrentFrame} from 'remotion';
import {Assinatura, COR, ENTRAR, ImagemApp, IR, Linhas, Telemovel, v} from '../comum';
import horario from '../horario901.json';

const L = 900, A = 1240, TOPO = 190, LINHA = 55;
const TINTA = '#23201A', VERMELHO = '#C8432B';
const COLUNAS = [52, 212, 372, 532, 692];
const AGORA = '11:47';
// Segunda, 21 de dezembro: férias escolares. Fica o que faz sentido hoje, tal como na app.
const motivo = (n: {h: string[]; nota: string}) => (n.nota.includes('A') ? 0 : n.nota.includes('G') ? 1 : n.h[3] < AGORA ? 2 : -1);
const QUANDO = [128, 184, 232];
const PROXIMO = horario.viagens.findIndex((x) => motivo(x) < 0);

const Folha: React.FC = () => {
  const f = useCurrentFrame();
  let ordem = [0, 0, 0];
  const cel: CSSProperties = {position: 'absolute', fontFamily: 'Archivo Narrow', fontVariantNumeric: 'tabular-nums', whiteSpace: 'pre'};
  return (
    <div style={{position: 'absolute', width: L, height: A, background: '#F4EEDF'}}>
      <div style={{...cel, left: 52, top: 40, fontSize: 60, fontWeight: 700, color: TINTA}}>901</div>
      <div style={{...cel, left: 172, top: 46, fontSize: 32, lineHeight: 1.1, color: TINTA}}>Coruche – Lisboa<br /><span style={{color: '#7d7565'}}>Horário de dias úteis</span></div>
      {['Coruche', 'Salvaterra', 'Benavente', 'Samora C.', 'Lisboa'].map((t, i) => <div key={t} style={{...cel, left: COLUNAS[i], top: 138, fontSize: 28, fontWeight: 700, color: TINTA}}>{t}</div>)}
      <div style={{...cel, left: 836, top: 138, fontSize: 28, fontWeight: 700, color: VERMELHO, translate: '-50% 0'}}>Nota</div>
      {horario.viagens.map((x, i) => {
        const m = motivo(x);
        const q = m >= 0 ? QUANDO[m] + ordem[m]++ * 4 : 1e6;
        const r = v(f, [q, q + 9], [0, 1], IR);
        const y = TOPO + i * LINHA;
        return (
          <div key={i}>
            <div style={{position: 'absolute', left: 40, right: 40, top: y - 1, height: 2, background: '#DDD4BF'}} />
            <div style={{opacity: 1 - 0.62 * r}}>
              {x.h.map((h, c) => <div key={c} style={{...cel, left: COLUNAS[c], top: y + 7, fontSize: 36, fontWeight: c === 3 ? 700 : 400, color: TINTA}}>{h}</div>)}
              <div style={{...cel, left: 836, top: y + 7, fontSize: 36, fontWeight: 700, color: VERMELHO, translate: '-50% 0'}}>{x.nota}</div>
            </div>
            <div style={{position: 'absolute', left: 34, top: y + 25, width: 836 * r, height: 7, borderRadius: 4, background: VERMELHO, rotate: `${(i % 3) * 0.25 - 0.25}deg`}} />
          </div>
        );
      })}
      <svg width={L} height={A} style={{position: 'absolute', overflow: 'visible'}}>
        <path d={`M60 ${TOPO + PROXIMO * LINHA + 12}C300 ${TOPO + PROXIMO * LINHA - 26} 700 ${TOPO + PROXIMO * LINHA - 22} 862 ${TOPO + PROXIMO * LINHA + 10}C900 ${TOPO + PROXIMO * LINHA + 40} 860 ${TOPO + PROXIMO * LINHA + 74} 640 ${TOPO + PROXIMO * LINHA + 74}C400 ${TOPO + PROXIMO * LINHA + 78} 90 ${TOPO + PROXIMO * LINHA + 78} 44 ${TOPO + PROXIMO * LINHA + 44}C26 ${TOPO + PROXIMO * LINHA + 14} 90 ${TOPO + PROXIMO * LINHA - 6} 210 ${TOPO + PROXIMO * LINHA - 10}`}
          fill="none" stroke="#0B7FAE" opacity={f < 285 ? 0 : 1} strokeWidth={9} strokeLinecap="round" pathLength={1} strokeDasharray={`${v(f, [284, 306], [0, 1], IR)} 2`} />
      </svg>
      {/* vincos de quem andou com isto no bolso */}
      <div style={{position: 'absolute', inset: 0, background: 'linear-gradient(180deg,#0000 49.4%,#0002 50%,#fff8 50.4%,#0000 51.4%),linear-gradient(90deg,#0000 49.4%,#0001 50%,#fff6 50.5%,#0000 51.5%)'}} />
    </div>
  );
};

const Regra: React.FC<{de: number; ate: number; letra?: ReactNode; children: string[]}> = ({de, ate, letra, children}) => (
  <>
    {letra && <Linhas de={de} ate={ate} linhas={[letra]} tamanho={190} estilo={{left: 90, top: 150, fontFamily: 'Archivo Narrow', fontWeight: 700}} espaco={1} />}
    <Linhas de={de + 2} ate={ate} linhas={children} tamanho={68} estilo={{left: letra ? 236 : 90, top: 178}} />
  </>
);

/** 3. O papel: 18 s, 90 por minuto (20 fotogramas por tempo). */
export const Papel: React.FC = () => {
  const f = useCurrentFrame();
  const perto = v(f, [6, 58], [1, 0], IR); // começa em cima das letras e afasta-se
  const dobra = v(f, [340, 362], [0, 1], IR);
  const vira = v(f, [364, 378], [0, 90], ENTRAR);
  const tel = v(f, [378, 398], [-90, 0]);
  return (
    <AbsoluteFill style={{background: COR.azul, perspective: 2400}}>
      {f < 378 && (
        <div style={{position: 'absolute', left: 90, top: 470, width: L, height: A, transformStyle: 'preserve-3d', transformOrigin: '93% 45%',
          transform: `translateX(${perto * -330}px) translateY(${dobra * 200}px) scale(${1 + perto * 2.6}) rotate(${-1.2 + perto * -5 + dobra * 1.2}deg)`}}>
          <div style={{position: 'absolute', inset: 0, transformStyle: 'preserve-3d', transform: `rotateY(${vira}deg)`}}>
            <div style={{position: 'absolute', inset: 0, clipPath: 'inset(0 0 49.9% 0)'}}><Folha /></div>
            <div style={{position: 'absolute', inset: 0, transformStyle: 'preserve-3d', transformOrigin: '50% 50%', transform: `rotateX(${dobra * 179}deg)`}}>
              <div style={{position: 'absolute', inset: 0, clipPath: 'inset(50% 0 0 0)', backfaceVisibility: 'hidden'}}><Folha /></div>
              <div style={{position: 'absolute', left: 0, width: L, height: A / 2, top: 0, background: '#E7DFCB', backfaceVisibility: 'hidden', transform: 'rotateX(180deg)', transformOrigin: '50% 100%', opacity: dobra > 0 ? 1 : 0}} />
            </div>
          </div>
        </div>
      )}
      {f >= 378 && (
        <div style={{position: 'absolute', inset: 0, transform: `rotateY(${tel}deg)`}}>
          <Telemovel largura={600} aro="#0A3B52" estilo={{left: 223, top: 500}}><ImagemApp ecra="autocarros" largura={600} /></Telemovel>
        </div>
      )}
      <div style={{position: 'absolute', left: 0, right: 0, top: 0, height: 440, background: COR.azul}} />
      <Linhas de={-18} ate={62} linhas={['K, N, G, A, D, X, L.', 'Qual é o de hoje?']} tamanho={78} estilo={{left: 90, top: 172}} passo={8} />
      <Regra de={68} ate={122}>{['Segunda, 21 de dezembro.', 'São 11:47.']}</Regra>
      <Regra de={124} ate={178} letra="A">{['só em período escolar.', 'Hoje não há aulas.']}</Regra>
      <Regra de={180} ate={226} letra="G">{['só em agosto.', 'Também não.']}</Regra>
      <Regra de={228} ate={278}>{['E estes', 'já passaram.']}</Regra>
      <Regra de={280} ate={344}>{['O próximo é o das 12:55,', 'em Samora Correia.']}</Regra>
      <Linhas de={384} ate={446} linhas={['A app faz', 'estas contas por ti.']} tamanho={78} estilo={{left: 90, top: 172}} />
      <Assinatura de={450} frase={['O horário certo', 'para o dia de hoje.']} fundo="#F4EEDF" tinta={COR.azul} destaque="#0B7FAE" suave="#6d6656" nota="Horários públicos da Ribatejana" />
    </AbsoluteFill>
  );
};
