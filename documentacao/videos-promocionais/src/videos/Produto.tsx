import type {CSSProperties, ReactNode} from 'react';
import {AbsoluteFill, useCurrentFrame, useVideoConfig} from 'remotion';
import {Assinatura, COR, CreditoMapa, Ecra, ImagemApp, IR, Linhas, SAIR, v} from '../comum';

const L = 560, A = (L * 2400) / 1080, B = 16; // ecrã e moldura
const FATIAS = 13, GROSSURA = 46;

/** Telemóvel com volume: fatias empilhadas em profundidade, o ecrã à frente e a tampa atrás. */
const Tel3D: React.FC<{transform: string; children: ReactNode; brilho?: number}> = ({transform, children, brilho = 0.5}) => {
  const w = L + 2 * B, h = A + 2 * B, r = 78;
  const placa: CSSProperties = {position: 'absolute', width: w, height: h, borderRadius: r};
  return (
    <div style={{position: 'absolute', left: -w / 2, top: -h / 2, width: w, height: h, transformStyle: 'preserve-3d', transform}}>
      {Array.from({length: FATIAS}, (_, i) => {
        const k = i / (FATIAS - 1);
        const claro = 62 + Math.sin(k * Math.PI) * 74;
        return <div key={i} style={{...placa, background: `rgb(${claro * 0.62},${claro * 0.82},${claro})`, transform: `translateZ(${(k - 0.5) * GROSSURA}px)`}} />;
      })}
      <div style={{...placa, background: '#05080D', transform: `translateZ(${GROSSURA / 2 + 1}px)`, backfaceVisibility: 'hidden'}}>
        <div style={{position: 'absolute', left: B, top: B, width: L, height: A, borderRadius: r - B, overflow: 'hidden', background: COR.fundo}}>
          {children}
          <div style={{position: 'absolute', inset: 0, background: `linear-gradient(118deg,#fff0 34%,rgba(255,255,255,${0.13 * brilho}) 35%,#fff0 62%)`}} />
        </div>
      </div>
      <div style={{...placa, background: 'linear-gradient(150deg,#1B3A50,#0C1A27)', transform: `translateZ(${-GROSSURA / 2 - 1}px) rotateY(180deg)`, backfaceVisibility: 'hidden'}}>
        <div style={{position: 'absolute', left: 44, top: 44, width: 150, height: 196, borderRadius: 44, background: '#0A141E'}}>
          {[52, 142].map((y) => <div key={y} style={{position: 'absolute', left: 45, top: y - 30, width: 60, height: 60, borderRadius: 40, background: '#02060A', boxShadow: '0 0 0 5px #2C4A60'}} />)}
        </div>
      </div>
    </div>
  );
};

type Vista = {rx: number; ry: number; rz: number; s: number; x: number; y: number};
const misto = (a: Vista, b: Vista, t: number): Vista => Object.fromEntries(Object.keys(a).map((k) => [k, a[k as keyof Vista] + (b[k as keyof Vista] - a[k as keyof Vista]) * t])) as Vista;
const css = (p: Vista) => `translate3d(${p.x}px,${p.y}px,0) scale3d(${p.s},${p.s},${p.s}) rotateX(${p.rx}deg) rotateY(${p.ry}deg) rotateZ(${p.rz}deg)`;

/** 8. O produto: 20 s, 100 por minuto (18 fotogramas por tempo). */
export const Produto: React.FC = () => {
  const f = useCurrentFrame();
  const {width, height} = useVideoConfig();
  const deitado = width > height;
  // Uma vista por plano: começa em `a` e continua devagar até `b`.
  const planos: {de: number; ate: number; ecra: Ecra; a: Vista; b: Vista; t: string[]}[] = deitado ? [
    {de: 0, ate: 90, ecra: 'inicio', a: {rx: 8, ry: 250, rz: -6, s: 0.66, x: 0, y: 0}, b: {rx: 4, ry: 338, rz: 2, s: 0.74, x: 0, y: 0}, t: ['Os teus', 'autocarros.']},
    {de: 90, ate: 210, ecra: 'inicio', a: {rx: 26, ry: -34, rz: 12, s: 1.7, x: 40, y: -160}, b: {rx: 20, ry: -24, rz: 8, s: 1.55, x: 20, y: -190}, t: ['Os próximos,', 'e quantos', 'minutos faltam']},
    {de: 210, ate: 318, ecra: 'autocarros', a: {rx: 22, ry: 34, rz: -9, s: 1.45, x: 40, y: 300}, b: {rx: 16, ry: 24, rz: -6, s: 1.38, x: 20, y: 230}, t: ['De onde,', 'para onde', 'e em que dia']},
    {de: 318, ate: 420, ecra: 'mapa', a: {rx: 56, ry: 0, rz: -34, s: 1.15, x: 0, y: 30}, b: {rx: 48, ry: 0, rz: -24, s: 1.22, x: 0, y: 10}, t: ['As linhas', 'e as paragens', 'no mapa']},
  ] : [
    {de: 0, ate: 90, ecra: 'inicio', a: {rx: 8, ry: 250, rz: -6, s: 0.9, x: 0, y: 190}, b: {rx: 4, ry: 338, rz: 2, s: 1, x: 0, y: 170}, t: ['Os teus', 'autocarros.']},
    {de: 90, ate: 210, ecra: 'inicio', a: {rx: 28, ry: -32, rz: 12, s: 1.72, x: 110, y: 90}, b: {rx: 20, ry: -22, rz: 8, s: 1.56, x: 70, y: 60}, t: ['Os próximos, e quantos', 'minutos faltam']},
    {de: 210, ate: 318, ecra: 'autocarros', a: {rx: 24, ry: 32, rz: -9, s: 1.5, x: -60, y: 560}, b: {rx: 16, ry: 22, rz: -6, s: 1.42, x: -40, y: 480}, t: ['De onde, para onde', 'e em que dia']},
    {de: 318, ate: 420, ecra: 'mapa', a: {rx: 58, ry: 0, rz: -36, s: 1.35, x: 0, y: 250}, b: {rx: 48, ry: 0, rz: -24, s: 1.42, x: 0, y: 220}, t: ['As linhas e as paragens', 'no mapa']},
  ];
  const cx = deitado ? 1370 : 540, cy = deitado ? 540 : 960;
  const leque = v(f, [420, 452]);
  const flutua = Math.sin(f * 0.05) * 1.4;
  return (
    <AbsoluteFill style={{background: `radial-gradient(ellipse at ${deitado ? '72% 55%' : '50% 60%'}, #1A4F70 0%, #0B1E2E 42%, #060B12 78%)`}}>
      <div style={{position: 'absolute', left: cx, top: cy, transformStyle: 'preserve-3d', perspective: 2100, width: 0, height: 0}}>
        {planos.map((p) => {
          if (f < p.de || f >= p.ate) return null;
          const abre = p.de === 0 ? v(f, [0, 84], [0, 1], SAIR) : v(f, [p.de, p.ate], [0, 1], SAIR);
          return <Tel3D key={p.de} transform={css(misto(p.a, p.b, abre))} brilho={1 - abre * 0.6}><ImagemApp ecra={p.ecra} largura={L} /></Tel3D>;
        })}
        {f >= 420 && (['autocarros', 'horarios', 'mapa', 'inicio'] as Ecra[]).filter((e) => e !== 'horarios').map((e, i) => {
          const lado = [-1, 1, 0][i];
          const s = deitado ? 0.66 : 0.82;
          return <Tel3D key={e} brilho={0.5} transform={css({rx: 5 + flutua, ry: lado * 26 * leque, rz: lado * 5 * leque, s, x: lado * (deitado ? 330 : 270) * leque, y: (deitado ? 20 : 190) + Math.abs(lado) * 60 * leque}).replace(',0)', `,${lado === 0 ? 120 : -120}px)`)}><ImagemApp ecra={e} largura={L} /></Tel3D>;
        })}
      </div>
      {/* luz de estúdio a fechar os planos: escurece no corte */}
      <AbsoluteFill style={{background: '#060B12', opacity: Math.max(1 - v(f, [0, 16]), ...[90, 210, 318, 420].map((c) => (f < c ? v(f, [c - 6, c], [0, 1], IR) : 1 - v(f, [c, c + 10]))))}} />
      {!deitado && <AbsoluteFill style={{background: 'linear-gradient(180deg,#060B12 14%,#060B1200 30%)', opacity: 0.92}} />}
      {deitado && <AbsoluteFill style={{background: 'linear-gradient(90deg,#060B12 26%,#060B1200 48%)', opacity: 0.92}} />}
      {planos.map((p) => <Linhas key={p.de} de={p.de + (p.de ? 6 : -16)} ate={p.ate} linhas={p.t} tamanho={p.de ? (deitado ? 84 : 78) : deitado ? 120 : 128} estilo={{left: deitado ? 130 : 90, top: deitado ? 360 : 200}} />)}
      <Linhas de={426} ate={512} linhas={deitado ? ['Tudo', 'o que passa', 'por cá.'] : ['Tudo o que', 'passa por cá.']} tamanho={deitado ? 110 : 116} estilo={{left: deitado ? 130 : 88, top: deitado ? 330 : 200}} />
      {f >= 318 && f < 510 && <CreditoMapa estilo={{left: deitado ? 132 : 92, top: deitado ? 990 : 1800, opacity: 0.9}} />}
      <Assinatura de={510} frase={['Os teus autocarros,', 'no bolso.']} fundo="#060B12" nota="Horários públicos da Ribatejana" />
    </AbsoluteFill>
  );
};
