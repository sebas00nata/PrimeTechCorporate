import type {FC} from 'react';
import {Audio, Composition, staticFile} from 'remotion';
import {ASeguir} from './videos/ASeguir';
import {CincoLinhas} from './videos/CincoLinhas';
import {Conversa} from './videos/Conversa';
import {Corrida} from './videos/Corrida';
import {Dia} from './videos/Dia';
import {FeitoCa} from './videos/FeitoCa';
import {Numeros} from './videos/Numeros';
import {Papel} from './videos/Papel';
import {Produto} from './videos/Produto';
import {SemRede} from './videos/SemRede';

const ALTO = {width: 1080, height: 1920, fps: 30} as const;
const DEITADO = {width: 1920, height: 1080, fps: 30} as const;

/** Junta a cada vídeo o som feito por `som.mjs`. */
const comSom = (Video: FC, som: string): FC => () => (<><Video /><Audio src={staticFile(`som/${som}.wav`)} /></>);

const NumerosComSom = comSom(Numeros, '01-os-numeros');
const ConversaComSom = comSom(Conversa, '02-a-conversa');
const PapelComSom = comSom(Papel, '03-o-papel');
const DiaComSom = comSom(Dia, '04-um-dia-na-leziria');
const CincoLinhasComSom = comSom(CincoLinhas, '05-cinco-linhas');
const SemRedeComSom = comSom(SemRede, '06-sem-rede');
const CorridaComSom = comSom(Corrida, '07-a-corrida');
const ProdutoComSom = comSom(Produto, '08-o-produto');
const FeitoCaComSom = comSom(FeitoCa, '09-feito-ca');
const ASeguirComSom = comSom(ASeguir, '10-a-seguir');

export const Raiz: FC = () => (
  <>
    <Composition id="01-os-numeros" component={NumerosComSom} {...ALTO} durationInFrames={450} />
    <Composition id="02-a-conversa" component={ConversaComSom} {...ALTO} durationInFrames={540} />
    <Composition id="03-o-papel" component={PapelComSom} {...ALTO} durationInFrames={540} />
    <Composition id="04-um-dia-na-leziria" component={DiaComSom} {...ALTO} durationInFrames={600} />
    <Composition id="05-cinco-linhas" component={CincoLinhasComSom} {...ALTO} durationInFrames={450} />
    <Composition id="06-sem-rede" component={SemRedeComSom} {...ALTO} durationInFrames={360} />
    <Composition id="07-a-corrida" component={CorridaComSom} {...ALTO} durationInFrames={600} />
    <Composition id="08-o-produto" component={ProdutoComSom} {...ALTO} durationInFrames={600} />
    <Composition id="09-feito-ca" component={FeitoCaComSom} {...ALTO} durationInFrames={540} />
    <Composition id="10-a-seguir" component={ASeguirComSom} {...ALTO} durationInFrames={450} />
    <Composition id="01-os-numeros-horizontal" component={NumerosComSom} {...DEITADO} durationInFrames={450} />
    <Composition id="08-o-produto-horizontal" component={ProdutoComSom} {...DEITADO} durationInFrames={600} />
    <Composition id="09-feito-ca-horizontal" component={FeitoCaComSom} {...DEITADO} durationInFrames={540} />
  </>
);
