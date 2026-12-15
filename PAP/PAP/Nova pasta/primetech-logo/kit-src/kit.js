// PrimeTech — kit do logótipo "Etapas"
// Tudo construído com formas preenchidas (sem traços, sem texto vivo).
const fs = require('fs');
const path = require('path');
const OUT = process.argv[2] || '../../PrimeTech-Logo-Kit';

const COL = {
  navy: '#0B1B2A', deep: '#0096C7', cyan: '#00B4D8', sky: '#38BDF8', white: '#FFFFFF', black: '#000000',
};

// ---------- primitivas ----------
const f = (n) => +n.toFixed(2);
const pt = (cx, cy, r, a) => [f(cx + r * Math.cos(a * Math.PI / 180)), f(cy + r * Math.sin(a * Math.PI / 180))];
// sector anelar, no sentido dos ponteiros (ângulos SVG: 0 = direita, 90 = baixo)
function ann(cx, cy, ro, ri, a0, a1) {
  const L = (a1 - a0) > 180 ? 1 : 0;
  const [x0, y0] = pt(cx, cy, ro, a0), [x1, y1] = pt(cx, cy, ro, a1);
  const [x2, y2] = pt(cx, cy, ri, a1), [x3, y3] = pt(cx, cy, ri, a0);
  return `M${x0} ${y0}A${ro} ${ro} 0 ${L} 1 ${x1} ${y1}L${x2} ${y2}A${ri} ${ri} 0 ${L} 0 ${x3} ${y3}Z`;
}
const rect = (x, y, w, h) => `M${f(x)} ${f(y)}H${f(x + w)}V${f(y + h)}H${f(x)}Z`;
const circ = (cx, cy, r) => `M${f(cx - r)} ${f(cy)}A${r} ${r} 0 1 1 ${f(cx + r)} ${f(cy)}A${r} ${r} 0 1 1 ${f(cx - r)} ${f(cy)}Z`;

// ---------- símbolo ----------
// Centro do anel (128,106); eixo r=56; espessura 40 -> ro 76, ri 36. Cortes radiais de 9°.
function symbolParts(gap = 9) {
  const g = gap / 2;
  const A = rect(52, 106, 40, 120) + ann(128, 106, 76, 36, 180, 256 - g);   // haste + etapa 1 (partida)
  const B = ann(128, 106, 76, 36, 256 + g, 346 - g);                          // etapa 2 (a caminho)
  const C = ann(128, 106, 76, 36, 346 + g, 435) + circ(...pt(128, 106, 56, 435), 20); // etapa 3 (chegou) + ponta
  return [A, B, C];
}
const SYMBOL_BOX = { x: 52, y: 30, w: 152, h: 196 }; // caixa visual do símbolo dentro do 256x256

const PALETTES = {
  color: [COL.navy, COL.deep, COL.sky],   // sobre fundos claros
  reverse: [COL.white, COL.cyan, COL.sky], // sobre azul-marinho / fundos escuros
  black: [COL.black, COL.black, COL.black],
  white: [COL.white, COL.white, COL.white],
  navy: [COL.navy, COL.navy, COL.navy],
};
const WORD_COL = {
  color: [COL.navy, COL.deep], reverse: [COL.white, COL.sky], black: [COL.black, COL.black],
  white: [COL.white, COL.white], navy: [COL.navy, COL.navy],
};
const symbolG = (pal, gap) => symbolParts(gap).map((d, i) => `<path d="${d}" fill="${pal[i]}"/>`).join('');

// ---------- wordmark (desenhado de raiz) ----------
// Linha de base y=100, altura de maiúscula 100, altura-x 72 (topo em y=28), haste 14.
const W = 16;
const G = {
  P: (o) => ({ d: rect(o, 0, W, 100) + rect(o + W, 0, 16, W) + rect(o + W, 42, 16, W) + ann(o + 32, 29, 29, 13, 270, 450), adv: 61 }),
  r: (o) => ({ d: rect(o, 28, W, 72) + ann(o + 31, 59, 31, 15, 180, 292), adv: 43 }),
  i: (o) => ({ d: rect(o, 28, W, 72) + circ(o + 8, 9.5, 9.5), adv: W }),
  m: (o) => ({ d: rect(o, 28, W, 72) + ann(o + 25, 53, 25, 9, 180, 360) + rect(o + 34, 53, W, 47) + ann(o + 59, 53, 25, 9, 180, 360) + rect(o + 68, 53, W, 47), adv: 84 }),
  e: (o) => ({ d: ann(o + 37, 64, 37, 21, 40, 360) + rect(o + 16, 56, 58, W), adv: 74 }),
  T: (o) => ({ d: rect(o, 0, 64, W) + rect(o + 24, 0, W, 100), adv: 64 }),
  c: (o) => ({ d: ann(o + 37, 64, 37, 21, 45, 315), adv: 63 }),
  h: (o) => ({ d: rect(o, 0, W, 100) + ann(o + 31, 59, 31, 15, 180, 360) + rect(o + 46, 59, W, 41), adv: 62 }),
};
// espaçamento ótico depois de cada letra
const WORD = [['P', 10], ['r', 9], ['i', 15], ['m', 13], ['e', 2], ['T', -12], ['e', 7], ['c', 13], ['h', 0]];
function wordmark() {
  let x = 0; const prime = [], tech = [];
  WORD.forEach(([ch, sp], i) => { const g = G[ch](x); (i < 5 ? prime : tech).push(g.d); x += g.adv + sp; });
  return { prime: prime.join(''), tech: tech.join(''), w: x, top: 1, bottom: 101 };
}
const WM = wordmark();
const wordG = (pal) => `<path d="${WM.prime}" fill="${pal[0]}"/><path d="${WM.tech}" fill="${pal[1]}"/>`;

// ---------- montagem de ficheiros ----------
const svg = (vb, body, title) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${vb}" role="img" aria-label="${title}"><title>${title}</title>${body}</svg>\n`;
const write = (rel, s) => { const p = path.join(OUT, rel); fs.mkdirSync(path.dirname(p), { recursive: true }); fs.writeFileSync(p, s); };

// Unidade de proteção X = espessura do traço do símbolo (40 no 256)
const X = 40;

// 1) símbolo (quadrado 256, com margem natural)
for (const v of Object.keys(PALETTES)) write(`01-simbolo/primetech-simbolo-${v}.svg`, svg('0 0 256 256', symbolG(PALETTES[v]), 'PrimeTech'));
// corte para tamanhos pequenos (≤ 24 px): cortes de 20°
write('01-simbolo/primetech-simbolo-pequeno.svg', svg('0 0 256 256', symbolG(PALETTES.color, 20), 'PrimeTech'));

// 2) horizontal: símbolo com altura visual 1,4 × maiúscula, centrado na altura de maiúscula
// viewBox exato calculado abaixo de forma explícita para evitar surpresas
function horizontalExact(pal, wpal) {
  const s = 140 / SYMBOL_BOX.h, sw = SYMBOL_BOX.w * s, gap = 34, pad = Math.round(X * s);
  const symTop = -20, symBottom = 120;           // símbolo centrado em y=50 (meio da maiúscula)
  const tx = pad - SYMBOL_BOX.x * s, ty = symTop - SYMBOL_BOX.y * s;
  const body = `<g transform="translate(${f(tx)} ${f(ty)}) scale(${f(s * 10000) / 10000})">${symbolG(pal)}</g>` +
    `<g transform="translate(${f(pad + sw + gap)} 0)">${wordG(wpal)}</g>`;
  const w = pad + sw + gap + WM.w + pad;
  return svg(`0 ${symTop - pad} ${f(w)} ${symBottom - symTop + pad * 2}`, body, 'PrimeTech');
}
for (const v of Object.keys(PALETTES)) write(`02-logotipo-horizontal/primetech-horizontal-${v}.svg`, horizontalExact(PALETTES[v], WORD_COL[v]));

// 3) vertical (empilhado): símbolo com altura 2 × maiúscula, centrado sobre o wordmark
function stacked(pal, wpal) {
  const s = 200 / SYMBOL_BOX.h, sw = SYMBOL_BOX.w * s, gap = 44, pad = Math.round(X * s);
  const w = Math.max(sw, WM.w) + pad * 2;
  const symX = (w - sw) / 2, wmX = (w - WM.w) / 2;
  const tx = symX - SYMBOL_BOX.x * s, ty = pad - SYMBOL_BOX.y * s;
  const wy = pad + 200 + gap;
  const body = `<g transform="translate(${f(tx)} ${f(ty)}) scale(${f(s * 10000) / 10000})">${symbolG(pal)}</g>` +
    `<g transform="translate(${f(wmX)} ${f(wy)})">${wordG(wpal)}</g>`;
  return svg(`0 0 ${f(w)} ${f(wy + 101 + pad)}`, body, 'PrimeTech');
}
for (const v of Object.keys(PALETTES)) write(`03-logotipo-vertical/primetech-vertical-${v}.svg`, stacked(PALETTES[v], WORD_COL[v]));

// 4) só wordmark
for (const v of Object.keys(PALETTES)) write(`04-wordmark/primetech-wordmark-${v}.svg`, svg(`-14 -13 ${f(WM.w + 28)} 128`, wordG(WORD_COL[v]), 'PrimeTech'));

// 5) ícones: favicon (corte pequeno, sem fundo) + ícone de app (fundo azul-marinho)
write('05-icones-web/favicon-transparente.svg', svg('0 0 256 256', symbolG(PALETTES.color, 20), 'PrimeTech'));
const appIcon = (pad, rounded, gapDeg) => {
  // símbolo centrado ópticamente num quadrado 512; 'pad' = margem
  const inner = 512 - pad * 2, s = inner / 256;
  return svg('0 0 512 512', `<rect width="512" height="512" ${rounded ? 'rx="112"' : ''} fill="${COL.navy}"/>` +
    `<g transform="translate(${pad} ${pad - 4}) scale(${f(s * 10000) / 10000})">${symbolG(PALETTES.reverse, gapDeg)}</g>`, 'PrimeTech');
};
write('05-icones-web/app-icon.svg', appIcon(72, false, 9));          // iOS / Android: o sistema arredonda
write('05-icones-web/app-icon-arredondado.svg', appIcon(72, true, 9));
write('05-icones-web/app-icon-maskable.svg', appIcon(124, false, 12)); // zona segura 80%
write('05-icones-web/favicon.svg', appIcon(40, true, 20));           // favicon em azulejo: funciona em separadores claros e escuros

// metadados úteis para os passos seguintes
fs.writeFileSync(path.join(__dirname, 'meta.json'), JSON.stringify({ wordmarkWidth: WM.w, X }, null, 2));
console.log('ok', OUT, 'wordmark width', WM.w);
