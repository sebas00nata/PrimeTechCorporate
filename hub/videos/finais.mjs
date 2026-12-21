// Faz os vídeos finais e a imagem do último fotograma de cada um (a que fica parada no Hub).
import {execFileSync} from 'node:child_process';
import {mkdirSync} from 'node:fs';

const remotion = (...a) => execFileSync(process.execPath, ['node_modules/@remotion/cli/remotion-cli.js', ...a], {stdio: 'inherit'});

mkdirSync('finais', {recursive: true});
const pedidos = process.argv.slice(2);
for (const nome of pedidos.length ? pedidos : ['abertura', 'apresentacao']) {
  remotion('render', nome, `finais/${nome}.mp4`, '--crf=20', '--x264-preset=slow', '--concurrency=6', '--log=error');
  // Tirada do próprio MP4, para não haver salto de cor quando o vídeo dá lugar à imagem.
  remotion('ffmpeg', '-y', '-loglevel', 'error', '-sseof', '-0.05', '-i', `finais/${nome}.mp4`, '-update', '1', '-frames:v', '1', `finais/${nome}.png`);
}
