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
// o comercial só existe na horizontal: as capas são recortes da imagem, sem as barras pretas (largura:altura:x:y)
const COMERCIAL = {id: '13-treze-minutos-estrada', nome: 'treze-minutos', larga: [27.4, '1429:804:100:138'], alto: [8.5, '452:804:734:138']};

const [hub, ...ids] = process.argv.slice(2);
if (!hub) throw new Error('Falta a pasta do Hub.');
const ffmpeg = RenderInternals.getExecutablePath({type: 'ffmpeg', indent: false, logLevel: 'error', binariesDirectory: null});
const correr = promisify(execFile);
const pasta = path.join(hub, 'videos/busstrack');
mkdirSync(pasta, {recursive: true});
const capa = (de, segundo, medida, para, recorte) => correr(ffmpeg, ['-y', '-v', 'error', '-ss', String(segundo), '-i', de, '-frames:v', '1', ...(recorte ? ['-vf', `crop=${recorte}`] : []), '-s', medida, '-q:v', '3', para]);
const copia = (de, medida, crf, para) => correr(ffmpeg, ['-y', '-v', 'error', '-i', de, '-s', medida, '-c:v', 'libx264', '-preset', 'slow', '-crf', crf, '-profile:v', 'main', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '96k', '-movflags', '+faststart', para]);
const peso = (id, nome) => console.log(id.padEnd(26), `${(statSync(`${nome}.mp4`).size / 1e6).toFixed(2)} MB`);

for (const id of Object.keys(CAPAS).filter((i) => !ids.length || ids.includes(i))) {
  const nome = path.join(pasta, id.slice(3)), alto = path.resolve('out/finais', `${id}.mp4`), largo = path.resolve('out/finais', `${id}-horizontal.mp4`);
  const eLargo = LARGOS.includes(id);
  await copia(eLargo ? largo : alto, eLargo ? '1920x1080' : '720x1280', '25', `${nome}.mp4`);
  await capa(alto, CAPAS[id], '540x960', `${nome}.jpg`);
  if (eLargo) await capa(largo, CAPAS[id], '960x540', `${nome}-larga.jpg`);
  peso(id, nome);
}

if (!ids.length || ids.includes(COMERCIAL.id)) {
  const de = path.resolve('out/comercial', `${COMERCIAL.id}.mp4`), nome = path.join(pasta, COMERCIAL.nome);
  // crf 29: tem grão de filme e dura o dobro dos outros; assim a pasta fica abaixo dos 15 MB e quase não se nota
  await copia(de, '1920x1080', '29', `${nome}.mp4`);
  await capa(de, COMERCIAL.larga[0], '960x540', `${nome}-larga.jpg`, COMERCIAL.larga[1]);
  await capa(de, COMERCIAL.alto[0], '540x960', `${nome}.jpg`, COMERCIAL.alto[1]);
  peso(COMERCIAL.id, nome);
}
