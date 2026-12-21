import {Composition, Folder} from 'remotion';
import {Abertura} from './Abertura';
import {Apresentacao} from './Apresentacao';
import {App} from './cenas/App';
import {Fecho} from './cenas/Fecho';
import {Mapa} from './cenas/Mapa';
import {Problema} from './cenas/Problema';
import {Sites} from './cenas/Sites';

const HD = {width: 1280, height: 720, fps: 30} as const;

export const Raiz: React.FC = () => (
  <>
    <Composition id="abertura" component={Abertura} {...HD} durationInFrames={120} />
    <Composition id="apresentacao" component={Apresentacao} {...HD} durationInFrames={882} />
    <Folder name="Cenas">
      <Composition id="problema" component={Problema} {...HD} durationInFrames={165} />
      <Composition id="mapa" component={Mapa} {...HD} durationInFrames={270} />
      <Composition id="app" component={App} {...HD} durationInFrames={240} />
      <Composition id="sites" component={Sites} {...HD} durationInFrames={135} />
      <Composition id="fecho" component={Fecho} {...HD} durationInFrames={120} />
    </Folder>
  </>
);
