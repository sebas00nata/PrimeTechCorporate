// Confere os MP4 já gravados: formato, duração e som. Uso: node verificar.mjs [pasta]
import {execFileSync} from 'node:child_process';
import {existsSync, readdirSync, readFileSync} from 'node:fs';
import path from 'node:path';
import {RenderInternals} from '@remotion/renderer';

const pasta = process.argv[2] ?? 'out/finais';
const correr = (tipo, args, opcoes = {}) => execFileSync(RenderInternals.getExecutablePath({type: tipo, indent: false, logLevel: 'error', binariesDirectory: null}), args, {maxBuffer: 1 << 28, stdio: ['ignore', 'pipe', 'pipe'], ...opcoes});
const raiz = readFileSync('src/Raiz.tsx', 'utf8');
const esperados = [...raiz.matchAll(/id="([^"]+)".*?\{\.\.\.(ALTO|DEITADO|CINEMA)\} durationInFrames=\{(\d+)\}/g)].map(([, id, forma, n]) => ({id, tamanho: forma === 'ALTO' ? '1080x1920' : '1920x1080', n: Number(n)}));
let maus = 0;
for (const {id, tamanho, n} of esperados) {
  const f = path.join(pasta, `${id}.mp4`);
  if (!existsSync(f)) { console.log('FALTA', id); maus++; continue; }
  const p = JSON.parse(correr('ffprobe', ['-v', 'error', '-show_streams', '-show_format', '-of', 'json', f]));
  const vid = p.streams.find((s) => s.codec_type === 'video'), som = p.streams.find((s) => s.codec_type === 'audio');
  const problemas = [];
  if (`${vid.width}x${vid.height}` !== tamanho) problemas.push(`tamanho ${vid.width}x${vid.height}`);
  if (vid.codec_name !== 'h264' || !/^yuvj?420p$/.test(vid.pix_fmt)) problemas.push(`${vid.codec_name} ${vid.pix_fmt}`);
  if (Number(vid.nb_frames) !== n) problemas.push(`${vid.nb_frames} fotogramas em vez de ${n}`);
  if (!som) problemas.push('sem som');
  console.log(problemas.length ? 'MAL ' : 'bem ', id.padEnd(28), tamanho, `${Number(p.format.duration).toFixed(0)} s`, `${(p.format.size / 1e6).toFixed(1)} MB`, problemas.join('; '));
  maus += problemas.length ? 1 : 0;
}
const extra = existsSync(pasta) ? readdirSync(pasta).filter((f) => f.endsWith('.mp4') && !esperados.some((e) => `${e.id}.mp4` === f)) : [];
if (extra.length) console.log('A mais:', extra.join(', '));
process.exit(maus ? 1 : 0);
