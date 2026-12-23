import {AbsoluteFill, useCurrentFrame} from 'remotion';
import {AGUA, Assinatura, COR, CreditoMapa, IR, Linhas, PERCURSOS, Percurso, pontoEm, SAIR, v} from '../comum';

const D = 60; // quatro tempos por linha
const NOMES: Record<string, string[]> = {
  '901': ['Coruche', 'Lisboa'], '903': ['Granho', 'Vila Franca de Xira'], '902': ['Santarém', 'Vila Franca de Xira'],
  '919': ['Samora Correia', 'Vila Franca de Xira'], '942': ['Arados', 'Porto Alto'],
};
const TINTA = '#0A1622';

const Cartaz: React.FC<{p: Percurso; i: number}> = ({p, i}) => {
  const f = useCurrentFrame() - i * D;
  if (f < 0 || f >= D + 10) return null;
  const abre = i === 0 ? 1 : v(f, [0, 10], [0, 1], IR);
  // cada linha entra de um lado diferente
  const corte = [`inset(0)`, `inset(${(1 - abre) * 100}% 0 0 0)`, `inset(0 0 0 ${(1 - abre) * 100}%)`, `inset(0 0 ${(1 - abre) * 100}% 0)`, `circle(${abre * 125}% at 50% 40%)`][i];
  const e = v(f, [i ? 2 : -14, i ? 20 : 8]);
  const de = [[0, 60], [0, 420], [620, 0], [0, -420], [0, 0]][i];
  const {x, y, w, h} = p.caixa;
  const escala = Math.min(860 / w, 760 / h);
  const des = v(f, [8, 44], [0, 1], IR);
  const c = pontoEm(p, des);
  return (
    <AbsoluteFill style={{background: p.cor, clipPath: corte}}>
      <div style={{position: 'absolute', left: 56, top: 160, fontFamily: 'Sora', fontWeight: 800, fontSize: 496, lineHeight: 1, letterSpacing: '-0.07em', color: TINTA,
        translate: `${de[0] * (1 - e)}px ${de[1] * (1 - e)}px`, scale: i === 4 ? `${2.2 - 1.2 * e}` : '1', transformOrigin: '50% 50%'}}>{p.numero}</div>
      <Linhas de={i ? i * D + 8 : -20} linhas={NOMES[p.numero]} tamanho={74} cor={TINTA} estilo={{left: 76, top: 700}} passo={8} />
      <svg width={1080} height={1920} style={{position: 'absolute'}}>
        <g transform={`translate(540 1290) scale(${escala}) translate(${-(x + w / 2)} ${-(y + h / 2)})`} fill="none" strokeLinecap="round" strokeLinejoin="round">
          <path d={p.d} stroke="#ffffff" strokeOpacity={0.35} strokeWidth={30 / escala} />
          <path d={p.d} stroke="#fff" strokeWidth={22 / escala} strokeDasharray={`${p.total * des} ${p.total + 10}`} />
          {p.paragens.map((s) => <circle key={s.nome} cx={s.x} cy={s.y} r={(17 * v(des, [s.onde - 0.01, s.onde + 0.05])) / escala} fill={TINTA} stroke="#fff" strokeWidth={7 / escala} />)}
          <circle cx={c.x} cy={c.y} r={30 / escala} fill={TINTA} />
        </g>
      </svg>
    </AbsoluteFill>
  );
};

/** 5. Cinco linhas: 15 s, 120 por minuto (15 fotogramas por tempo). */
export const CincoLinhas: React.FC = () => {
  const f = useCurrentFrame();
  const g = f - 5 * D;
  const xs = PERCURSOS.map((p) => p.caixa);
  const x0 = Math.min(...xs.map((c) => c.x)), x1 = Math.max(...xs.map((c) => c.x + c.w)), y0 = Math.min(...xs.map((c) => c.y)), y1 = Math.max(...xs.map((c) => c.y + c.h));
  const escala = Math.min(900 / (x1 - x0), 960 / (y1 - y0));
  return (
    <AbsoluteFill style={{background: COR.fundo}}>
      {PERCURSOS.map((p, i) => <Cartaz key={p.numero} p={p} i={i} />)}
      {g >= 0 && (
        <AbsoluteFill style={{background: COR.fundo, clipPath: `inset(${(1 - v(g, [0, 10], [0, 1], IR)) * 50}% 0)`}}>
          <svg width={1080} height={1920} style={{position: 'absolute'}}>
            <g transform={`translate(540 1010) scale(${escala * v(g, [0, 26], [1.5, 1])}) translate(${-(x0 + x1) / 2} ${-(y0 + y1) / 2})`} fill="none" strokeLinecap="round" strokeLinejoin="round">
              <path d={AGUA.estuario} fill="#10263D" />{AGUA.ilhas.map((d, i) => <path key={i} d={d} fill={COR.fundo} />)}{AGUA.rios.map((d, i) => <path key={i} d={d} stroke="#10263D" strokeWidth={8 / escala} />)}
              {['902', '903', '901', '919', '942'].map((n) => PERCURSOS.find((p) => p.numero === n)!).map((p, i) => <path key={p.numero} d={p.d} stroke={p.cor} strokeWidth={(12 + (4 - i) * -0.5) / escala} strokeDasharray={`${p.total * v(g, [2 + i * 2, 26 + i * 2], [0, 1], IR)} ${p.total + 10}`} />)}
            </g>
          </svg>
          <Linhas de={5 * D + 4} linhas={['Cinco linhas.', 'Uma app.']} tamanho={116} estilo={{left: 84, top: 200}} />
          <div style={{position: 'absolute', left: 84, top: 1545, display: 'flex', gap: 18}}>
            {PERCURSOS.map((p, i) => <div key={p.numero} style={{fontFamily: 'Sora', fontWeight: 600, fontSize: 50, color: TINTA, background: p.cor, borderRadius: 20, padding: '12px 24px', scale: `${v(g, [10 + i * 3, 22 + i * 3], [0, 1], SAIR)}`}}>{p.numero}</div>)}
          </div>
          <CreditoMapa estilo={{left: 84, top: 1680}} />
        </AbsoluteFill>
      )}
      <Assinatura de={360} frase={['Todas no mesmo sítio:', 'o teu telemóvel.']} nota="Linhas da Ribatejana" />
    </AbsoluteFill>
  );
};
