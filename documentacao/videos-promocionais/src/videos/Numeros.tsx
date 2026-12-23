import {AbsoluteFill, interpolateColors, useCurrentFrame, useVideoConfig} from 'remotion';
import {acaso, Assinatura, COR, IR, Linhas, Pessoa, SAIR, v, virgula} from '../comum';

// 97 pessoas do questionário: 72 são 74,2 % e 94 são 96,9 %.
const TOTAL = 97, SEM_SABER = 72, USARIAM = 94;
const ordem = Array.from({length: TOTAL}, (_, i) => i).sort((a, b) => acaso(a) - acaso(b));
const lugar = ordem.map((_, i) => ordem.indexOf(i));
// O autocarro em que as 94 pessoas se arrumam (94 casas).
const DESENHO = ['#################', '#..#..#..#..#..##', '#..#..#..#..#..##', '#################', '#################', '#################', '..####.....####..', '...##.......##...'];
const CASAS = DESENHO.flatMap((l, y) => [...l].flatMap((c, x) => (c === '#' ? [[x, y]] : [])));

/** 1. Os números: 15 s, 120 por minuto (15 fotogramas por tempo). */
export const Numeros: React.FC = () => {
  const f = useCurrentFrame();
  const {width, height} = useVideoConfig();
  const deitado = width > height;
  const colunas = deitado ? 13 : 11;
  const dx = deitado ? 74 : 84, dy = deitado ? 104 : 98;
  const x0 = deitado ? 880 : 120, y0 = deitado ? 214 : 830;
  const casa = 50, bx = deitado ? 905 : 115, by = deitado ? 330 : 880;

  const zoom = v(f, [0, 44], [5.2, 1], IR);
  const n = virgula(74.2);
  const m = virgula(v(f, [180, 214], [74.2, 96.9]));
  const segunda = f >= 180;
  const junta = v(f, [286, 326], [0, 1], IR);
  const foge = v(f, [334, 366], [0, 1], (t) => t * t * t);
  const foco = {x: x0 + 5 * dx, y: y0 + 4 * dy - 60};

  return (
    <AbsoluteFill style={{background: COR.fundo}}>
      <svg width={width} height={height} style={{position: 'absolute', maskImage: deitado ? 'linear-gradient(90deg,#0000 760px,#000 880px)' : 'linear-gradient(180deg,#0000 640px,#000 740px)'}}>
        <g transform={`translate(${foco.x} ${foco.y}) scale(${zoom}) translate(${-foco.x} ${-foco.y})`}>
          {Array.from({length: TOTAL}, (_, i) => {
            const l = lugar[i];
            const px = x0 + (i % colunas) * dx, py = y0 + Math.floor(i / colunas) * dy;
            const laranja = l < SEM_SABER ? v(f, [i === 49 ? 0 : 26 + l * 0.6, i === 49 ? 1 : 34 + l * 0.6]) : 0;
            const azul = l < USARIAM ? v(f, [184 + l * 0.45, 194 + l * 0.45]) : 0;
            const cor = interpolateColors(azul, [0, 1], [interpolateColors(laranja, [0, 1], ['#33475F', COR.atraso]), COR.ceu]);
            const salto = Math.sin(Math.min(1, azul) * Math.PI) * 14;
            if (l >= USARIAM) return <g key={i} transform={`translate(${px} ${py}) scale(.8)`} opacity={1 - junta}><Pessoa cor={cor} /></g>;
            const [cx, cy] = CASAS[l];
            const t = v(f, [286 + acaso(i, 3) * 16, 312 + acaso(i, 3) * 16], [0, 1], IR);
            const tx = bx + cx * casa, ty = by + cy * casa;
            const x = px + (tx - px) * t, y = py - salto + (ty - (py - salto)) * t - Math.sin(t * Math.PI) * 90;
            return (
              <g key={i} transform={`translate(${x + foge * 1500} ${y})`}>
                <g transform="scale(.8)" opacity={1 - v(t, [0.35, 0.8])}><Pessoa cor={cor} /></g>
                <rect x={-21} y={-21} width={42} height={42} rx={9} fill={cy === 3 ? '#fff' : cor} opacity={v(t, [0.35, 0.8])} />
              </g>
            );
          })}
        </g>
      </svg>

      <div style={{position: 'absolute', left: 96, top: deitado ? 190 : 190, fontFamily: 'Sora', fontWeight: 800, fontSize: deitado ? 190 : 250, letterSpacing: '-0.05em', lineHeight: 1,
        color: segunda ? COR.ceu : COR.atraso, scale: `${segunda ? 1 + 0.06 * (1 - v(f, [180, 196])) : v(f, [0, 12], [0.86, 1])}`, transformOrigin: '0 50%', opacity: 1 - v(f, [280, 292])}}>
        {segunda ? m : n}<span style={{fontSize: '0.62em', letterSpacing: 0}}> %</span>
      </div>
      <Linhas de={-14} ate={176} tamanho={deitado ? 56 : 66} linhas={deitado ? ['já esperaram sem saber', 'se o autocarro ainda', 'ia passar'] : ['já esperaram sem saber', 'se o autocarro ainda ia passar']}
        estilo={{left: 100, top: deitado ? 420 : 470, fontSize: deitado ? 56 : 58}} />
      <Linhas de={190} ate={284} tamanho={deitado ? 56 : 58} linhas={deitado ? ['usariam uma app', 'como o BussTrack'] : ['usariam uma app', 'como o BussTrack']}
        estilo={{left: 100, top: deitado ? 420 : 470}} />
      <Linhas de={300} ate={362} tamanho={deitado ? 84 : 92} linhas={deitado ? ['Então', 'fizemo-la.'] : ['Então fizemo-la.']} estilo={{left: 96, top: deitado ? 380 : 420}} />
      <div style={{position: 'absolute', left: 100, top: deitado ? 880 : 1660, fontFamily: 'Sora', fontSize: 28, lineHeight: 1.35, color: COR.suave, opacity: v(f, [30, 44]) * (1 - v(f, [284, 296], [0, 1], SAIR))}}>
        Questionário da PrimeTech:<br />97 pessoas que andam de autocarro
      </div>
      <Assinatura de={360} frase={['Para não esperares', 'às cegas.']} />
    </AbsoluteFill>
  );
};
