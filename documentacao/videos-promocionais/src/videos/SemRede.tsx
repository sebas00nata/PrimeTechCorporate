import {AbsoluteFill, useCurrentFrame} from 'remotion';
import {Assinatura, ImagemApp, IR, Linhas, Telemovel, v} from '../comum';

const L = 640;
const px = (n: number) => (n * L) / 1080; // píxeis da captura para os do telemóvel

/** 6. Sem rede: 12 s, 60 por minuto (30 fotogramas por tempo). O mais calado dos dez. */
export const SemRede: React.FC = () => {
  const f = useCurrentFrame();
  const barras = [30, 38, 46, 54]; // caem uma a uma, da maior para a mais pequena
  const cinza = v(f, [54, 72], [0, 1], IR);
  const volta = v(f, [120, 140], [0, 1], IR);
  const perto = v(f, [186, 222], [0, 1], IR);
  // cartões dos autocarros na captura do Início (12:00, 12:05 e 12:55)
  const y0 = 1160, y1 = 1940;
  const janela = `inset(${px(y0)}px ${px(48)}px ${px(2400 - y1)}px ${px(48)}px round 26px)`;
  return (
    <AbsoluteFill style={{background: '#0A0D12'}}>
      <AbsoluteFill style={{scale: `${1 + perto * 0.5}`, translate: `0 ${perto * -150}px`, transformOrigin: '50% 62%'}}>
        <Telemovel largura={L} aro="#2A3038" estilo={{left: 202, top: 560}}>
          <div style={{filter: `grayscale(${cinza}) brightness(${1 - cinza * 0.58})`, opacity: 1 - perto * 0.75}}><ImagemApp ecra="inicio" largura={L} /></div>
          <div style={{position: 'absolute', inset: 0, clipPath: janela, opacity: volta}}><ImagemApp ecra="inicio" largura={L} /></div>
        </Telemovel>
      </AbsoluteFill>
      <AbsoluteFill style={{background: 'linear-gradient(180deg,#0A0D12 24%,#0A0D1200 33%)'}} />
      {/* o sinal */}
      <svg width={170} height={120} style={{position: 'absolute', right: 96, top: 206, opacity: 1 - v(f, [170, 186])}}>
        {barras.map((_, i) => {
          const q = v(f, [barras[3 - i], barras[3 - i] + 7], [0, 1], IR);
          const h = 34 + i * 26;
          return <g key={i}><rect x={i * 40} y={116 - h} width={28} height={h} rx={6} fill="#2A3038" /><rect x={i * 40} y={116 - h * (1 - q)} width={28} height={h * (1 - q)} rx={6} fill="#fff" /></g>;
        })}
      </svg>
      <Linhas de={-16} ate={56} linhas={['Estás a meio', 'do caminho.']} tamanho={84} estilo={{left: 90, top: 200}} />
      <Linhas de={62} ate={184} linhas={['Sem rede.']} tamanho={124} cor="#8B95A1" estilo={{left: 88, top: 196}} />
      <Linhas de={122} ate={184} linhas={['Com horários.']} tamanho={124} estilo={{left: 88, top: 340}} />
      <Linhas de={192} ate={266} linhas={['A app guarda os horários', 'no telemóvel.']} tamanho={72} estilo={{left: 90, top: 210}} />
      <Assinatura de={270} frase={['Os horários', 'vão contigo.']} fundo="#0A0D12" nota="Horários públicos da Ribatejana" />
    </AbsoluteFill>
  );
};
