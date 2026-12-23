import {AbsoluteFill, useCurrentFrame} from 'remotion';
import {Assinatura, COR, CreditoMapa, IR, linha, Linhas, Marcador, pontoEm, SAIR, v} from '../comum';

const PAPEL = '#0D4F6D', GIZ = '#E6F6FC';
const L = linha('901');
const mono = {fontFamily: 'JetBrains Mono', fontWeight: 500} as const;

const Selo: React.FC = () => (
  <div style={{...mono, fontSize: 34, color: GIZ, border: `3px solid ${GIZ}`, borderRadius: 12, padding: '12px 24px', background: PAPEL}}>em desenvolvimento</div>
);

/** 10. A seguir: 15 s, 120 por minuto (15 fotogramas por tempo). O único que fala de tempo real. */
export const ASeguir: React.FC = () => {
  const f = useCurrentFrame();
  // Aproxima-se do troço à volta de Samora Correia.
  const samora = L.paragens.find((p) => p.nome.startsWith('Samora'))!;
  const zoom = v(f, [0, 70], [0.72, 1.5], IR) + v(f, [180, 220], [0, 0.55], IR);
  const andou = v(f, [186, 344], [samora.onde - 0.2, samora.onde], (t) => t);
  const vivo = v(f, [180, 206], [0, 1], IR);
  const bus = pontoEm(L, andou);
  const foco = {x: v(f, [180, 210], [samora.x, bus.x + 40], IR), y: v(f, [180, 210], [samora.y, bus.y + 60], IR)};
  const px = 1 / zoom;
  const min = Math.max(1, Math.round(v(f, [186, 336], [8, 1], (t) => t)));
  const desenha = v(f, [0, 74], [0, 1], IR);
  const nota = (de: number) => v(f, [de, de + 14]) * (1 - v(f, [170, 180], [0, 1], IR));
  return (
    <AbsoluteFill style={{background: PAPEL}}>
      <svg width={1080} height={1920} style={{position: 'absolute'}}>
        <g stroke={GIZ} strokeWidth={1.5} opacity={0.13}>
          {Array.from({length: 19}, (_, i) => <path key={i} d={`M${i * 60} 0V${1920 * v(f, [i, i + 24], [i % 2 ? 1 : 0, 1], IR)}`} />)}
          {Array.from({length: 33}, (_, i) => <path key={i} d={`M0 ${i * 60}H1080`} />)}
        </g>
        <g transform={`translate(540 1060) scale(${zoom}) translate(${-foco.x} ${-foco.y})`} fill="none" strokeLinecap="round" strokeLinejoin="round">
          <path d={L.d} stroke={PAPEL} strokeWidth={34 * px} />
          <path d={L.d} stroke={GIZ} strokeOpacity={0.55} strokeWidth={5 * px} strokeDasharray={`${15 * px} ${13 * px}`} mask="url(#desenha)" />
          <mask id="desenha" maskUnits="userSpaceOnUse" x={-1000} y={-1000} width={4000} height={4000}><path d={L.d} stroke="#fff" strokeWidth={60} strokeDasharray={`${L.total * desenha} ${L.total}`} /></mask>
          {/* o traço ganha cor por onde o autocarro já passou */}
          {vivo > 0 && <path d={L.d} stroke={COR.ceu} strokeWidth={15 * px} strokeDasharray={`${L.total * andou} ${L.total}`} opacity={vivo} />}
          {L.paragens.map((p) => (
            <g key={p.nome} transform={`translate(${p.x} ${p.y}) scale(${px * v(desenha, [p.onde - 0.02, p.onde + 0.05])})`}>
              <rect x={-13} y={-13} width={26} height={26} rx={7} fill={PAPEL} stroke={GIZ} strokeWidth={5} />
            </g>
          ))}
          <g transform={`translate(${samora.x} ${samora.y}) scale(${px})`} opacity={v(f, [60, 74])}>
            <circle r={44} stroke={GIZ} strokeWidth={4} strokeDasharray="10 9" />
            <text x={66} y={14} fontFamily="Sora" fontWeight={600} fontSize={42} fill={GIZ} stroke={PAPEL} strokeWidth={12} paintOrder="stroke">A tua paragem</text>
          </g>
          {vivo > 0 && (
            <g transform={`translate(${bus.x} ${bus.y}) scale(${px * v(f, [180, 200])})`}>
              <Marcador lado={96} fundo={PAPEL} />
              <g transform="translate(-14 -150)"><rect x={-126} y={-52} width={252} height={92} rx={24} fill="#fff" /><path d="M0 38l18 26l18-26z" fill="#fff" /><text y={12} textAnchor="middle" fontFamily="Sora" fontWeight={600} fontSize={48} fill={COR.noite}>{f >= 342 ? 'chegou' : `${min} min`}</text></g>
            </g>
          )}
        </g>
        {/* as notas do projeto: de onde vem a posição */}
        {[{de: 82, y: 560, t: '1  o condutor inicia a viagem'}, {de: 104, y: 640, t: '2  o telemóvel dele diz onde vai'}, {de: 126, y: 720, t: '3  tu vês no teu mapa'}].map((n) => (
          <g key={n.y} opacity={nota(n.de)} transform={`translate(${(1 - nota(n.de)) * -30} 0)`}>
            <rect x={84} y={n.y - 46} width={n.t.length * 22.6 + 44} height={64} rx={8} fill={PAPEL} opacity={0.9} /><text x={96} y={n.y} {...mono} fontSize={37} fill={GIZ} xmlSpace="preserve">{n.t}</text>
          </g>
        ))}
      </svg>
      <AbsoluteFill style={{background: `linear-gradient(180deg,${PAPEL} 20%,${PAPEL}00 29%)`}} />
      <Linhas de={-16} ate={76} linhas={['Hoje tens', 'os horários e o mapa.']} tamanho={86} cor={GIZ} estilo={{left: 88, top: 220}} />
      <Linhas de={80} ate={176} linhas={['Estamos a desenhar', 'o que vem a seguir.']} tamanho={86} cor={GIZ} estilo={{left: 88, top: 220}} />
      <Linhas de={182} ate={356} linhas={['Ver no mapa', 'onde ele vem.']} tamanho={118} cor="#fff" estilo={{left: 86, top: 210}} />
      <div style={{position: 'absolute', left: 90, top: 1560, opacity: v(f, [80, 92], [0, 1], SAIR)}}><Selo /></div>
      <CreditoMapa cor={GIZ} estilo={{left: 92, top: 1680, opacity: 0.8}} />
      <Assinatura de={360} frase={['A seguir,', 'em tempo real.']} fundo={PAPEL} suave="#BFE3F0" selo={<Selo />} />
    </AbsoluteFill>
  );
};
