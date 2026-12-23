// Fotogramas soltos de um vídeo, para o ver antes de o fazer: node folhas.mjs 01-os-numeros 0,30,60 [escala]
import {bundle} from '@remotion/bundler';
import {renderStill, selectComposition, openBrowser} from '@remotion/renderer';
import {mkdirSync} from 'node:fs';
import path from 'node:path';

const pedidos = process.argv.slice(2).map((p) => { const [id, fs] = p.split('='); return {id, fs: fs.split(',').map(Number)}; });
const serveUrl = await bundle({entryPoint: path.resolve('src/index.ts')});
const b = await openBrowser('chrome');
for (const {id, fs} of pedidos) {
  const composition = await selectComposition({serveUrl, id, puppeteerInstance: b});
  mkdirSync(`out/${id}`, {recursive: true});
  await Promise.all([0, 1, 2, 3].map(async (k) => {
    for (let i = k; i < fs.length; i += 4) await renderStill({serveUrl, composition, frame: fs[i], output: `out/${id}/${String(fs[i]).padStart(4, '0')}.png`, puppeteerInstance: b, scale: composition.width > composition.height ? 0.4 : 0.36});
  }));
}
await b.close({silent: true});
