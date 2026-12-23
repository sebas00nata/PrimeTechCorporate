// Grava os vídeos em MP4. Uso: node finais.mjs [pasta] [ids...]   (sem ids, grava os treze)
import {bundle} from '@remotion/bundler';
import {getCompositions, openBrowser, renderMedia} from '@remotion/renderer';
import {mkdirSync} from 'node:fs';
import path from 'node:path';

const [pasta = 'out/finais', ...ids] = process.argv.slice(2);
mkdirSync(pasta, {recursive: true});
const serveUrl = await bundle({entryPoint: path.resolve('src/index.ts')});
const puppeteerInstance = await openBrowser('chrome');
const todos = await getCompositions(serveUrl, {puppeteerInstance});
const falta = ids.filter((i) => !todos.some((c) => c.id === i));
if (falta.length) throw new Error(`Não existe: ${falta.join(', ')}`);
for (const composition of todos.filter((c) => !ids.length || ids.includes(c.id))) {
  const t = Date.now();
  await renderMedia({serveUrl, composition, puppeteerInstance, codec: 'h264', crf: 17, pixelFormat: 'yuv420p', colorSpace: 'bt709', audioCodec: 'aac', audioBitrate: '256k', imageFormat: 'jpeg', jpegQuality: 95, concurrency: '66%', outputLocation: path.join(pasta, `${composition.id}.mp4`)});
  console.log(composition.id, `${Math.round((Date.now() - t) / 1000)} s`);
}
await puppeteerInstance.close({silent: true});
