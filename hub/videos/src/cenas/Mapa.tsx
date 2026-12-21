import {getPointAtLength, getLength} from '@remotion/paths';
import {useMemo} from 'react';
import {AbsoluteFill, interpolate, useCurrentFrame} from 'remotion';
import agua from '../agua.json';
import linhas from '../linhas.json';
import {Autocarro, COR, IR, PRENDER, SAIR} from '../marca';
import {Frase} from './Texto';

// Mercator simples, em pontos do desenho (1 grau de longitude = 2000).
const M = 2000;
const X = (lon: number) => (lon + 9.3) * M;
const Y = (lat: number) => (39.3 - lat) * (M / Math.cos((38.98 * Math.PI) / 180));
const daLista = (p: number[][], lonPrimeiro: boolean) =>
  'M' + p.map(([a, b]) => (lonPrimeiro ? `${X(a).toFixed(1)} ${Y(b).toFixed(1)}` : `${X(b).toFixed(1)} ${Y(a).toFixed(1)}`)).join('L');

const L901 = linhas[0];
const nomes: Record<string, [string, number, number, 'end' | 'start' | 'middle']> = {
  'Coruche (Terminal)': ['Coruche', 0, -24, 'middle'],
  'Salvaterra de Magos (Estação)': ['Salvaterra de Magos', -20, 9, 'end'],
  'Benavente (Igreja)': ['Benavente', -22, 9, 'end'],
  'Samora Correia (Estação)': ['Samora Correia', 24, 6, 'start'],
  'Vila Franca de Xira (Estação CP)': ['Vila Franca de Xira', -20, 9, 'end'],
  'Lisboa (Campo Grande)': ['Lisboa', 40, 9, 'start'],
};

/** 9 s: a linha 901 desenha-se no percurso verdadeiro; depois juntam-se as outras quatro. */
export const Mapa: React.FC = () => {
  const f = useCurrentFrame();
  const {d901, total, outras, marcas, estuario, ilhas, rios} = useMemo(() => {
    const d = daLista(L901.percurso, false);
    const comprimento = getLength(d);
    const passos = 600;
    const amostra = Array.from({length: passos + 1}, (_, i) => getPointAtLength(d, (comprimento * i) / passos)!);
    return {
      d901: d,
      total: comprimento,
      outras: linhas.slice(1).map((l) => {
        const c = daLista(l.percurso, false);
        return {d: c, cor: l.cor, numero: l.numero, c: getLength(c)};
      }),
      marcas: L901.paragens.map(([nome, la, lo]) => {
        const x = X(lo as number), y = Y(la as number);
        let melhor = 0, dist = Infinity;
        amostra.forEach((p, i) => { const q = Math.hypot(p.x - x, p.y - y); if (q < dist) { dist = q; melhor = i / passos; } });
        return {nome: nome as string, x: amostra[Math.round(melhor * passos)].x, y: amostra[Math.round(melhor * passos)].y, onde: melhor};
      }),
      estuario: daLista(agua.estuario, true) + 'Z',
      ilhas: agua.ilhas.map((i) => daLista(i, true) + 'Z'),
      rios: agua.rios.map((r) => daLista(r, true)),
    };
  }, []);

  const p = interpolate(f, [8, 168], [0, 1], {...PRENDER, easing: IR});
  const cabeca = getPointAtLength(d901, Math.min(total * p, total - 0.01))!;
  // A câmara segue o autocarro de perto e no fim afasta-se para mostrar a região.
  const longe = interpolate(f, [150, 200], [0, 1], {...PRENDER, easing: IR});
  const z = interpolate(longe, [0, 1], [1.75, 0.5]);
  const cx = interpolate(longe, [0, 1], [cabeca.x, 913]);
  const cy = interpolate(longe, [0, 1], [cabeca.y, 772]);
  const px = 1 / z; // espessuras em píxeis do ecrã
  const crescer = (de: number) => interpolate(f, [de, de + 34], [0, 1], {...PRENDER, easing: IR});

  return (
    <AbsoluteFill style={{backgroundColor: COR.fundo}}>
      <svg width={1280} height={720}>
        <g transform={`translate(${interpolate(longe, [0, 1], [760, 885])} 360) scale(${z}) translate(${-cx} ${-cy})`} strokeLinejoin="round" strokeLinecap="round">
          <path d={estuario} fill="#10263D" />
          {ilhas.map((d, i) => <path key={i} d={d} fill={COR.fundo} />)}
          {rios.map((d, i) => <path key={i} d={d} fill="none" stroke="#10263D" strokeWidth={7 * px} />)}
          {/* todas as estradas, escuras, por baixo */}
          {[...outras.map((o) => o.d), d901].map((d, i) => <path key={i} d={d} fill="none" stroke={COR.berma} strokeWidth={19 * px} />)}
          {[...outras.map((o) => o.d), d901].map((d, i) => <path key={i} d={d} fill="none" stroke={COR.estrada} strokeWidth={16 * px} />)}
          {/* as outras linhas, com a cor que têm na app */}
          {outras.map((o, i) => (
            <path key={o.numero} d={o.d} fill="none" stroke={o.cor} strokeWidth={6 * px} strokeDasharray={`${o.c * crescer(196 + i * 5)} ${o.c + 10}`}
              opacity={crescer(196 + i * 5) > 0 ? 1 : 0} />
          ))}
          <path d={d901} fill="none" stroke={COR.ceu} strokeWidth={7 * px} strokeDasharray={`${total * p} ${total + 10}`} />
          {marcas.map((m) => {
            const abre = interpolate(p, [m.onde - 0.004, m.onde + 0.02], [0, 1], {...PRENDER, easing: SAIR});
            const n = nomes[m.nome];
            return (
              <g key={m.nome} transform={`translate(${m.x} ${m.y}) scale(${px})`} opacity={abre}>
                <rect x={-8} y={-8} width={16} height={16} rx={5} fill="#fff" stroke={COR.fundo} strokeWidth={3} transform={`scale(${abre})`} />
                {n && (
                  <text x={n[1]} y={n[2]} textAnchor={n[3]} fontFamily="Sora" fontWeight={600} fontSize={25}
                    fill={COR.texto} stroke={COR.fundo} strokeWidth={6} paintOrder="stroke">{n[0]}</text>
                )}
              </g>
            );
          })}
          <g transform={`translate(${cabeca.x} ${cabeca.y}) scale(${px * interpolate(f, [160, 182], [1, 0.7], PRENDER)})`}>
            <Autocarro lado={48} />
          </g>
        </g>
      </svg>
      {/* o lado do texto fica calmo */}
      <div style={{position: 'absolute', inset: 0, background: `linear-gradient(90deg, ${COR.fundo} 22%, ${COR.fundo}00 38%)`}} />
      <Frase de={10} ate={176} y={72} largura={420}>Linha 901, de Coruche a Lisboa</Frase>
      <Frase de={192} y={72} largura={470}>Cinco linhas em Samora Correia e arredores</Frase>
      <div style={{position: 'absolute', left: 72, bottom: 26, fontFamily: 'Sora', fontSize: 26, lineHeight: 1.25, color: COR.suave}}>
        © contribuidores<br />do OpenStreetMap
      </div>
    </AbsoluteFill>
  );
};
