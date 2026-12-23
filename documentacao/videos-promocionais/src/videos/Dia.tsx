import {AbsoluteFill, interpolateColors, useCurrentFrame} from 'remotion';
import {acaso, Assinatura, AutocarroLado, COR, ENTRAR, Linhas, linha, Pessoa, SAIR, v, visivel} from '../comum';

const D = 92; // fotogramas por hora do dia
// Horas verdadeiras em Samora Correia, em dias úteis (as mesmas da app).
const HORAS: {h: string; n: string; t: string[]}[] = [
  {h: '06:15', n: '901', t: ['Samora Correia acorda.', 'O 901 vai para Lisboa.']},
  {h: '07:45', n: '919', t: ['Hora de ponta.', 'O 919 vai para Vila Franca.']},
  {h: '12:55', n: '901', t: ['Almoço na mochila,', 'outro 901 para Lisboa.']},
  {h: '17:25', n: '901', t: ['De Lisboa para casa,', 'com o sol a pôr-se.']},
  {h: '00:00', n: '903', t: ['Meia-noite.', 'O último 903 do dia.']},
];
const T = [0, 1, 2, 3, 4].map((i) => i * D + (i === 0 ? 0 : 20));
const cor = (f: number, c: string[]) => interpolateColors(f, T, c);

const onda = (y: number, a: number, passo: number, fase: number) => {
  let d = `M-200 ${y}`;
  for (let x = -200; x < 1400; x += passo) d += `q${passo / 2} ${((x + fase) / passo) % 2 < 1 ? -a : a} ${passo} 0`;
  return d + 'V1920H-200Z';
};
/** Repete um elemento ao longo da estrada; `prof` diz a que velocidade passa. */
const Passa: React.FC<{f: number; cada: number; prof: number; inicio?: number; children: (i: number) => React.ReactNode}> = ({f, cada, prof, inicio = 0, children}) => {
  const anda = f * prof - inicio;
  const primeiro = Math.floor(anda / cada) - 1;
  return <>{Array.from({length: Math.ceil(1080 / cada) + 3}, (_, k) => primeiro + k).map((i) => <g key={i} transform={`translate(${i * cada - anda} 0)`}>{children(i)}</g>)}</>;
};

/** 4. Um dia na lezíria: 20 s, 90 por minuto (20 fotogramas por tempo). */
export const Dia: React.FC = () => {
  const f = useCurrentFrame();
  const noite = v(f, [T[3] + 40, T[4]], [0, 1], (t) => t);
  const luz = Math.max(noite, 1 - v(f, [0, 60], [0, 1], (t) => t));
  const seg = Math.min(4, Math.floor(f / D));
  const s = f - seg * D;
  const entra = v(s, seg ? [0, 26] : [-16, 14]), sai = seg === 4 ? v(f, [456, 484], [0, 1], ENTRAR) : v(s, [D - 18, D], [0, 1], ENTRAR);
  const x = -520 + entra * 1040 + s * 0.35 + sai * 1200;
  const L = linha(HORAS[seg].n);
  // o sol nasce à esquerda e põe-se à direita; à noite sobe a lua
  const p = v(f, [0, T[3] + 50], [0, 1], (t) => t);
  const sol = {x: 180 + p * 760, y: 1120 - Math.sin(p * Math.PI) * 330 + p * 90};
  return (
    <AbsoluteFill>
      <svg width={1080} height={1920}>
        <defs>
          <linearGradient id="ceu" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0" stopColor={cor(f, ['#6FA9C4', '#8CCBE4', '#58B7E6', '#5468A0', '#070D1C'])} />
            <stop offset=".62" stopColor={cor(f, ['#FFC792', '#DDF1F2', '#CDEBF5', '#FFB169', '#16243F'])} />
          </linearGradient>
        </defs>
        <rect width={1080} height={1920} fill="url(#ceu)" />
        {Array.from({length: 60}, (_, i) => <circle key={i} cx={acaso(i) * 1080} cy={acaso(i, 2) * 1050} r={1.5 + acaso(i, 3) * 2.6} fill="#fff" opacity={noite * (0.4 + acaso(i, 4) * 0.6)} />)}
        <circle cx={sol.x} cy={sol.y} r={92} fill={cor(f, ['#FFE3A6', '#FFF3CF', '#FFF7DE', '#FF8E4F', '#FF8E4F'])} />
        <g transform={`translate(810 ${1000 - v(f, [T[3] + 60, T[4] + 40]) * 260})`} opacity={noite}><path d="M22-58A62 62 0 1 0 58 24A54 54 0 1 1 22-58Z" fill="#F3EFDC" /></g>
        {/* nuvens finas, de dia */}
        <Passa f={f} cada={760} prof={0.7}>{(i) => <g opacity={0.55 * (1 - noite)} fill="#fff" transform={`translate(${acaso(i) * 200} ${640 + acaso(i, 5) * 210})`}><rect width={230} height={26} rx={13} /><rect x={60} y={-24} width={130} height={26} rx={13} /></g>}</Passa>
        <path d={onda(1130, 60, 520, 0)} transform={`translate(${-((f * 0.5) % 1040) + 200} 0) scale(1.9 1)`} fill={cor(f, ['#5E8C97', '#7FB0A8', '#74AFA6', '#7F7C93', '#132036'])} />
        {/* o Tejo, ao longe */}
        <rect y={1172} width={1080} height={60} fill={cor(f, ['#F2C79B', '#BFE4EE', '#8FD0E6', '#FFBE86', '#1D3050'])} />
        {Array.from({length: 9}, (_, i) => <rect key={i} x={(acaso(i, 7) * 1200 - f * 0.9 + 2400) % 1200 - 100} y={1182 + acaso(i, 8) * 40} width={40 + acaso(i, 9) * 80} height={4} rx={2} fill="#fff" opacity={0.45} />)}
        {/* campos de arroz, em faixas */}
        <rect y={1230} width={1080} height={700} fill={cor(f, ['#7F9A55', '#9DBB5C', '#A9C75D', '#A08F4B', '#16283A'])} />
        <g stroke={cor(f, ['#6C8748', '#86A54B', '#93B34C', '#89793D', '#1B3044'])} strokeWidth={9}><Passa f={f} cada={150} prof={4}>{(i) => <path d="M0 1232L-190 1420" />}</Passa></g>
        {/* árvores e casas brancas com barra azul */}
        <Passa f={f} cada={430} prof={4} inicio={-60}>{(i) => (
          <g transform={`translate(${acaso(i, 2) * 120} 1330)`}>
            {i % 3 === 0 ? (
              <g>
                <rect x={-90} y={-92} width={190} height={96} fill={cor(f, ['#F2E4D2', '#fff', '#fff', '#F4D6B4', '#2B3C55'])} /><rect x={-90} y={-14} width={190} height={18} fill={cor(f, ['#2E7FA6', '#2E8FC0', '#2E8FC0', '#3B6E95', '#1D4C6B'])} />
                <path d="M-108-92L5-152L118-92Z" fill={cor(f, ['#A8593F', '#C4664A', '#C4664A', '#A84F38', '#3A2C38'])} />
                <rect x={-56} y={-66} width={36} height={36} fill={luz > 0.25 ? '#FFD98A' : '#7FA9BC'} /><rect x={28} y={-66} width={36} height={36} fill={luz > 0.25 ? '#FFD98A' : '#7FA9BC'} />
              </g>
            ) : (
              <g><rect x={-7} y={-60} width={14} height={64} fill={cor(f, ['#5B4635', '#6B523D', '#6B523D', '#59422F', '#131C28'])} /><ellipse cy={-104} rx={78 + acaso(i) * 26} ry={46} fill={cor(f, ['#3F6B4C', '#4C8455', '#4C8A55', '#4B6440', '#12222F'])} /><ellipse cx={-26} cy={-124} rx={44} ry={30} fill={cor(f, ['#4A7A57', '#5B9763', '#5B9D63', '#5A7449', '#162A38'])} /></g>
            )}
          </g>)}
        </Passa>
        {/* o ninho das cegonhas */}
        <Passa f={f} cada={1700} prof={6} inicio={-620}>{() => (
          <g transform="translate(0 1430)">
            <rect x={-7} y={-470} width={14} height={480} fill="#2B2A2B" /><path d="M-60-430H60" stroke="#2B2A2B" strokeWidth={10} /><path d="M-66-476Q0-512 66-476L44-446H-44Z" fill="#5E4632" />
            <g transform="translate(-6 -486)"><path d="M-34-22Q-4-58 34-26L10-4H-18Z" fill="#fff" /><path d="M-34-22L-58-6L-20-8Z" fill="#17202c" /><path d="M26-28Q40-60 30-84" stroke="#fff" strokeWidth={12} fill="none" strokeLinecap="round" /><circle cx={31} cy={-88} r={11} fill="#fff" /><path d="M40-92L82-82L40-82Z" fill="#E5633D" /></g>
          </g>)}
        </Passa>
        {/* estrada */}
        <rect y={1420} width={1080} height={210} fill={cor(f, ['#3A4A5C', '#46586B', '#4B5D70', '#43495F', '#101A2B'])} />
        <rect y={1420} width={1080} height={8} fill="#fff" opacity={0.35} />
        <Passa f={f} cada={190} prof={17}>{() => <rect y={1592} width={110} height={12} rx={4} fill="#fff" opacity={0.8} />}</Passa>
        <rect y={1630} width={1080} height={290} fill={cor(f, ['#6F8A49', '#8AAA50', '#97B852', '#8D7D42', '#132334'])} />
        {/* paragem, à beira da estrada */}
        <Passa f={f} cada={D * 17} prof={17} inicio={-760}>{(i) => (
          <g transform="translate(0 1440)"><rect x={-6} y={-210} width={12} height={214} fill="#2B3A4A" /><rect x={-40} y={-280} width={80} height={80} rx={20} fill={COR.rota} /><g transform="translate(0 -240) scale(1.9)"><rect x={-10} y={-10} width={20} height={17} rx={4} fill="#fff" /><rect x={-7} y={-6} width={14} height={7} rx={1.5} fill={COR.rota} /></g>
            {[0, 1, 2].slice(0, (i % 3) + 1).map((k) => <g key={k} transform={`translate(${74 + k * 52} 0) scale(1.15)`}><Pessoa cor={['#0D4F6D', '#D0603C', '#F2B84B'][k]} /></g>)}
          </g>)}
        </Passa>
        <g transform={`translate(${x} ${1562 + Math.sin(f * 0.9) * 1.4}) scale(1.62)`}>
          <AutocarroLado numero={L.numero} faixa={L.cor} anda={f * 17} farol={luz > 0.3 ? 1 : 0} vidro={luz > 0.3 ? '#FFE3A3' : '#BFE0EE'} corpo={cor(f, ['#FFF5E8', '#fff', '#fff', '#FFEBD6', '#AFC0D2'])} />
        </g>
      </svg>
      {HORAS.map((h, i) => {
        const a = i * D, b = i === 4 ? 452 : a + D;
        const tinta = i >= 3 ? '#fff' : COR.noite;
        return (
          <div key={h.h}>
            <div style={{position: 'absolute', left: 90, top: 190, fontFamily: 'Sora', fontWeight: 800, fontSize: 250, letterSpacing: '-0.05em', lineHeight: 1, color: tinta, opacity: visivel(f, a - (i ? 0 : 8), b, 6), fontVariantNumeric: 'tabular-nums'}}>{h.h}</div>
            <Linhas de={i ? a + 3 : -18} ate={b} linhas={h.t} tamanho={62} cor={tinta} estilo={{left: 96, top: 462}} />
          </div>
        );
      })}
      <Linhas de={456} ate={508} linhas={['Um dia inteiro', 'de autocarros.']} tamanho={104} estilo={{left: 90, top: 220}} />
      <div style={{position: 'absolute', left: 96, top: 1730, fontFamily: 'Sora', fontSize: 28, color: '#fff', opacity: 0.92 * v(f, [10, 24], [0, 1], SAIR)}}>Dias úteis. Horários públicos da Ribatejana.</div>
      <Assinatura de={510} frase={['Samora Correia, da', 'madrugada à meia-noite.']} fundo="#0C1428" />
    </AbsoluteFill>
  );
};
