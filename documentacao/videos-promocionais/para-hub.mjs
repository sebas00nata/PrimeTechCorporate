// Faz as cópias pequenas e as capas que o PrimeTech Hub mostra na aba Vídeos.
// Ao alto: 720×1280. Na horizontal: 1920×1080, para o Hub não ter de esticar a imagem num ecrã desses (custava-lhe a fluidez).
// Uso: node para-hub.mjs PASTA_DO_HUB [ids...]   (PASTA_DO_HUB = .../hub)
import {execFile} from 'node:child_process';
import {mkdirSync, statSync} from 'node:fs';
import path from 'node:path';
import {promisify} from 'node:util';
import {RenderInternals} from '@remotion/renderer';

// segundo de cada vídeo que serve de capa
const CAPAS = {'01-os-numeros': 5.5, '02-a-conversa': 10.5, '03-o-papel': 8, '04-um-dia-na-leziria': 7, '05-cinco-linhas': 6, '06-sem-rede': 5, '07-a-corrida': 1.5, '08-o-produto': 2.3, '09-feito-ca': 5, '10-a-seguir': 9};
// no Hub estes tocam na horizontal, que enche o monitor e o projetor
const LARGOS = ['01-os-numeros', '08-o-produto', '09-feito-ca'];

const [hub, ...ids] = process.argv.slice(2);
if (!hub) throw new Error('Falta a pasta do Hub.');
const ffmpeg = RenderInternals.getExecutablePath({type: 'ffmpeg', indent: false, logLevel: 'error', binariesDirectory: null});
const correr = promisify(execFile);
const pasta = path.join(hub, 'videos/busstrack');
mkdirSync(pasta, {recursive: true});
const capa = (de, segundo, medida, para) => correr(ffmpeg, ['-y', '-v', 'error', '-ss', String(segundo), '-i', de, '-frames:v', '1', '-s', medida, '-q:v', '3', para]);

for (const id of Object.keys(CAPAS).filter((i) => !ids.length || ids.includes(i))) {
  const nome = path.join(pasta, id.slice(3)), alto = path.resolve('out/finais', `${id}.mp4`), largo = path.resolve('out/finais', `${id}-horizontal.mp4`);
  const eLargo = LARGOS.includes(id);
  await correr(ffmpeg, ['-y', '-v', 'error', '-i', eLargo ? largo : alto, '-s', eLargo ? '1920x1080' : '720x1280', '-c:v', 'libx264', '-preset', 'slow', '-crf', '25', '-profile:v', 'main', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '96k', '-movflags', '+faststart', `${nome}.mp4`]);
  await capa(alto, CAPAS[id], '540x960', `${nome}.jpg`);
  if (eLargo) await capa(largo, CAPAS[id], '960x540', `${nome}-larga.jpg`);
  console.log(id.padEnd(22), `${(statSync(`${nome}.mp4`).size / 1e6).toFixed(2)} MB`);
}
