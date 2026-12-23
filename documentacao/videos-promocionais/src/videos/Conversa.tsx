import {AbsoluteFill, useCurrentFrame} from 'remotion';
import {Assinatura, COR, ImagemApp, IR, Linhas, SAIR, Telemovel, v} from '../comum';

type Msg = {t: number; quem?: string; cor?: string; texto?: string[]; imagem?: boolean; escreve?: number};
const RITA = '#B4481E', TOMAS = '#7A3FA0';
// A hora da conversa é a da captura da app: 11:47. O próximo 901 para Lisboa passa às 12:55.
const MSGS: Msg[] = [
  {t: -12, quem: 'Rita', cor: RITA, texto: ['Alguém sabe do 901?']},
  {t: 32, quem: 'Rita', cor: RITA, texto: ['já passou??']},
  {t: 62, texto: ['acho que sim']},
  {t: 80, texto: ['ou não']},
  {t: 112, quem: 'Tomás', cor: TOMAS, texto: ['vê no papel da paragem']},
  {t: 146, quem: 'Rita', cor: RITA, texto: ['o papel está rasgado', 'e tem 7 letras diferentes']},
  {t: 194, texto: ['espera aí']},
  {t: 238, imagem: true, escreve: 206, texto: ['12:55. Vai almoçar com calma']},
  {t: 306, quem: 'Rita', cor: RITA, texto: ['ONDE É QUE VÊS ISSO?']},
  {t: 342, texto: ['BussTrack']},
];
const LINHA = 54;
const altura = (m: Msg) => (m.texto?.length ?? 0) * LINHA + 44 + (m.quem ? 44 : 0) + (m.imagem ? 392 : 0) + 20;

/** 2. A conversa: 18 s, 100 por minuto (18 fotogramas por tempo). */
export const Conversa: React.FC = () => {
  const f = useCurrentFrame();
  const abre = v(f, [372, 404], [0, 1], IR);
  const lista = MSGS.flatMap((m) => (m.escreve ? [{...m, imagem: false, texto: undefined, pontos: true, t: m.escreve, fim: m.t} as Msg & {pontos?: boolean; fim?: number}, m] : [m]));
  return (
    <AbsoluteFill style={{background: '#E6EFF5', fontFamily: 'Sora'}}>
      <div style={{position: 'absolute', left: 0, right: 0, top: 300, bottom: 420, overflow: 'hidden', display: 'flex', flexDirection: 'column', justifyContent: 'flex-end', padding: '0 56px'}}>
        {lista.map((m, i) => {
          const p = m as Msg & {pontos?: boolean; fim?: number};
          const e = v(f, [p.t, p.t + 9]);
          const s = p.fim ? v(f, [p.fim - 1, p.fim]) : 0;
          if (e === 0 || s === 1) return null;
          const h = p.pontos ? 108 : altura(p);
          const meu = !p.quem;
          return (
            <div key={i} style={{height: h * e, flex: 'none', display: 'flex', justifyContent: meu ? 'flex-end' : 'flex-start', alignItems: 'flex-start'}}>
              <div style={{scale: `${0.7 + 0.3 * e}`, transformOrigin: meu ? '100% 100%' : '0 100%', opacity: e, background: meu ? '#0B7FAE' : '#fff', color: meu ? '#fff' : COR.noite,
                borderRadius: 40, borderBottomRightRadius: meu ? 10 : 40, borderBottomLeftRadius: meu ? 40 : 10, padding: '22px 34px', fontSize: 42, lineHeight: `${LINHA}px`, whiteSpace: 'pre'}}>
                {p.quem && <div style={{fontSize: 30, lineHeight: '44px', fontWeight: 600, color: p.cor}}>{p.quem}</div>}
                {p.pontos && <div style={{display: 'flex', gap: 14, height: 44, alignItems: 'center'}}>{[0, 1, 2].map((k) => <div key={k} style={{width: 16, height: 16, borderRadius: 9, background: '#fff', translate: `0 ${-9 * Math.max(0, Math.sin(((f - p.t) / 9 - k * 0.55) * 2))}px`}} />)}</div>}
                {p.imagem && (
                  <div style={{width: 660, height: 372, overflow: 'hidden', borderRadius: 22, margin: '0 -14px 20px', position: 'relative', background: COR.fundo}}>
                    <ImagemApp ecra="autocarros" largura={690} estilo={{position: 'absolute', left: -15, top: -1008 + 40, height: 1700}} />
                  </div>
                )}
                {p.texto?.map((t) => <div key={t} style={{fontWeight: t === 'BussTrack' ? 600 : 400}}>{t}</div>)}
              </div>
            </div>
          );
        })}
      </div>
      <div style={{position: 'absolute', left: 0, right: 0, top: 0, height: 300, background: COR.azul, color: '#fff', display: 'flex', alignItems: 'flex-end', padding: '0 56px 42px', gap: 30}}>
        <div style={{width: 104, height: 104, borderRadius: 60, background: COR.ceu, display: 'flex', alignItems: 'center', justifyContent: 'center', fontWeight: 600, fontSize: 46, color: COR.noite}}>TA</div>
        <div><div style={{fontWeight: 600, fontSize: 48}}>Turma do autocarro</div><div style={{fontSize: 32, color: '#BFE3F0', marginTop: 4}}>Rita, Tomás, tu</div></div>
      </div>
      <div style={{position: 'absolute', left: 0, right: 0, bottom: 0, height: 390, background: '#D6E3EC', padding: '34px 56px'}}>
        <div style={{height: 100, borderRadius: 50, background: '#fff', display: 'flex', alignItems: 'center', padding: '0 40px', color: '#8197A6', fontSize: 38}}>Mensagem</div>
      </div>

      {/* a imagem da conversa abre-se e passa a ser a app */}
      {f >= 372 && (
        <AbsoluteFill style={{background: COR.fundo, clipPath: `circle(${abre * 130}% at 62% 62%)`}}>
          <Linhas de={384} linhas={['Os horários de hoje,', 'sem adivinhar.']} tamanho={76} estilo={{left: 96, top: 230}} />
          <Telemovel largura={620} estilo={{left: 212, top: 520 + (1 - v(f, [380, 410])) * 500, }}>
            <ImagemApp ecra="autocarros" largura={620} />
            <div style={{position: 'absolute', inset: 0, background: '#0B1220', opacity: 0.62 * v(f, [414, 426], [0, 1], SAIR), clipPath: 'polygon(0 0,100% 0,100% 100%,0 100%,0 0,3% 38%,3% 80.6%,97% 80.6%,97% 66.2%,3% 66.2%,3% 38%)'}} />
          </Telemovel>
        </AbsoluteFill>
      )}
      <Assinatura de={450} frase={['Pergunta à app,', 'não ao grupo.']} fundo={COR.azul} suave="#BFE3F0" nota="Horários públicos da Ribatejana" />
    </AbsoluteFill>
  );
};
