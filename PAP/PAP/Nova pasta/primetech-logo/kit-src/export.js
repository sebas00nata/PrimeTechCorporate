// Exporta PNG (fundo transparente), favicon.ico, manifest e snippet <head>
const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');
const KIT = path.resolve(__dirname, '../../PrimeTech-Logo-Kit');
const TMP = path.join(__dirname, 'tmp');
fs.mkdirSync(TMP, { recursive: true });

function vb(file) {
  const m = fs.readFileSync(file, 'utf8').match(/viewBox="([^"]+)"/);
  const [, , w, h] = m[1].split(/\s+/).map(Number);
  return { w, h };
}
let n = 0;
function png(svgRel, outRel, width) {
  const svg = path.join(KIT, svgRel), out = path.join(KIT, outRel);
  const { w, h } = vb(svg);
  const W = width, H = Math.round(width * h / w);
  const html = path.join(TMP, `p${n++}.html`);
  const rel = path.relative(TMP, svg).split(path.sep).join('/');
  fs.writeFileSync(html, `<!doctype html><html><body style="margin:0;background:transparent"><img src="${rel}" width="${W}" height="${H}" style="display:block"></body></html>`);
  fs.mkdirSync(path.dirname(out), { recursive: true });
  execFileSync('bash', [path.join(__dirname, '..', 'shot-t.sh'), html, out, `${W}x${H}`]);
  return out;
}

const V = ['color', 'reverse', 'black', 'white', 'navy'];
for (const v of V) {
  png(`01-simbolo/primetech-simbolo-${v}.svg`, `01-simbolo/png/primetech-simbolo-${v}-1024.png`, 1024);
  png(`02-logotipo-horizontal/primetech-horizontal-${v}.svg`, `02-logotipo-horizontal/png/primetech-horizontal-${v}-1600.png`, 1600);
  png(`03-logotipo-vertical/primetech-vertical-${v}.svg`, `03-logotipo-vertical/png/primetech-vertical-${v}-1000.png`, 1000);
  png(`04-wordmark/primetech-wordmark-${v}.svg`, `04-wordmark/png/primetech-wordmark-${v}-1600.png`, 1600);
}
png('01-simbolo/primetech-simbolo-color.svg', '01-simbolo/png/primetech-simbolo-color-256.png', 256);
png('02-logotipo-horizontal/primetech-horizontal-color.svg', '02-logotipo-horizontal/png/primetech-horizontal-color-400.png', 400);

// ícones web
const ico = [16, 32, 48].map((s) => png('05-icones-web/favicon.svg', `05-icones-web/favicon-${s}.png`, s));
png('05-icones-web/app-icon.svg', '05-icones-web/apple-touch-icon.png', 180);
png('05-icones-web/app-icon.svg', '05-icones-web/icon-192.png', 192);
png('05-icones-web/app-icon.svg', '05-icones-web/icon-512.png', 512);
png('05-icones-web/app-icon-maskable.svg', '05-icones-web/icon-maskable-512.png', 512);
png('05-icones-web/app-icon-arredondado.svg', '05-icones-web/app-icon-arredondado-1024.png', 1024);

// favicon.ico com entradas PNG (16/32/48)
const imgs = ico.map((f) => fs.readFileSync(f));
const head = Buffer.alloc(6); head.writeUInt16LE(0, 0); head.writeUInt16LE(1, 2); head.writeUInt16LE(imgs.length, 4);
let off = 6 + 16 * imgs.length; const dir = [];
imgs.forEach((b, i) => {
  const s = [16, 32, 48][i], e = Buffer.alloc(16);
  e.writeUInt8(s, 0); e.writeUInt8(s, 1); e.writeUInt8(0, 2); e.writeUInt8(0, 3);
  e.writeUInt16LE(1, 4); e.writeUInt16LE(32, 6); e.writeUInt32LE(b.length, 8); e.writeUInt32LE(off, 12);
  off += b.length; dir.push(e);
});
fs.writeFileSync(path.join(KIT, '05-icones-web/favicon.ico'), Buffer.concat([head, ...dir, ...imgs]));

fs.writeFileSync(path.join(KIT, '05-icones-web/site.webmanifest'), JSON.stringify({
  name: 'PrimeTech', short_name: 'PrimeTech', theme_color: '#0B1B2A', background_color: '#0B1B2A', display: 'standalone',
  icons: [
    { src: 'icon-192.png', sizes: '192x192', type: 'image/png' },
    { src: 'icon-512.png', sizes: '512x512', type: 'image/png' },
    { src: 'icon-maskable-512.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' },
  ],
}, null, 2) + '\n');
fs.writeFileSync(path.join(KIT, '05-icones-web/head-snippet.html'),
`<!-- PrimeTech: colar no <head> de cada página (ficheiros na raiz do site ou ajustar o caminho) -->
<link rel="icon" href="/favicon.ico" sizes="48x48">
<link rel="icon" href="/favicon.svg" type="image/svg+xml">
<link rel="apple-touch-icon" href="/apple-touch-icon.png">
<link rel="manifest" href="/site.webmanifest">
<meta name="theme-color" content="#0B1B2A">
`);
fs.rmSync(TMP, { recursive: true, force: true });
console.log('exportado');
