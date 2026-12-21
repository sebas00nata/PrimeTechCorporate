import {linearTiming, TransitionSeries} from '@remotion/transitions';
import {fade} from '@remotion/transitions/fade';
import {App} from './cenas/App';
import {Fecho} from './cenas/Fecho';
import {Mapa} from './cenas/Mapa';
import {Problema} from './cenas/Problema';
import {Sites} from './cenas/Sites';

const Passagem = () => <TransitionSeries.Transition presentation={fade()} timing={linearTiming({durationInFrames: 12})} />;

/** 165 + 270 + 240 + 135 + 120 fotogramas, menos 4 passagens de 12 = 882 (29,4 s). */
export const Apresentacao: React.FC = () => (
  <TransitionSeries>
    <TransitionSeries.Sequence name="Problema" durationInFrames={165}><Problema /></TransitionSeries.Sequence>
    {Passagem()}
    <TransitionSeries.Sequence name="Mapa" durationInFrames={270}><Mapa /></TransitionSeries.Sequence>
    {Passagem()}
    <TransitionSeries.Sequence name="App" durationInFrames={240}><App /></TransitionSeries.Sequence>
    {Passagem()}
    <TransitionSeries.Sequence name="Sites" durationInFrames={135}><Sites /></TransitionSeries.Sequence>
    {Passagem()}
    <TransitionSeries.Sequence name="Fecho" durationInFrames={120}><Fecho /></TransitionSeries.Sequence>
  </TransitionSeries>
);
