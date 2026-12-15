// Duas variações estruturadas do conceito "Progresso"
const fs = require('fs');
const NAVY = '#0B1B2A', DEEP = '#0096C7', CYAN = '#00B4D8', SKY = '#38BDF8', W = '#FFFFFF';
const svg = (b, defs = '') => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256">${defs ? `<defs>${defs}</defs>` : ''}${b}</svg>\n`;
const st = (d, c, cap = 'butt') => `<path d="${d}" fill="none" stroke="${c}" stroke-width="40" stroke-linecap="${cap}" stroke-linejoin="round"/>`;

// ---- C2 Segmentado: anel de progresso em 3 etapas (cortes radiais de 12°), haste com base reta, ponta redonda
// centro (128,106), r=56, traço 40
const A = 'M72 226V106A56 56 0 0 1 108.85 53.38';      // haste + 180°→250°
const B = 'M120.21 50.54A56 56 0 0 1 180.62 86.85';    // 262°→340°
const Cc = 'M183.46 98.21A56 56 0 0 1 142.49 160.09';  // 352°→75°
const seg = (a, b, c) => svg(st(A, a) + st(B, b) + st(Cc, c) + `<circle cx="142.49" cy="160.09" r="20" fill="${c}"/>`);
fs.writeFileSync('segmentado-color.svg', seg(NAVY, DEEP, SKY));
fs.writeFileSync('segmentado-dark.svg', seg(W, CYAN, SKY));
fs.writeFileSync('segmentado-black.svg', seg('#000', '#000', '#000'));

// ---- C3 Quadrado: mesmo percurso numa construção ortogonal (cantos r36 no eixo), terminais retos
const Q1 = 'M72 216V92A36 36 0 0 1 108 56H148A36 36 0 0 1 184 92V115';
const Q2 = 'M184 114V116A36 36 0 0 1 148 152H120';
const quad = (a, b, c) => svg(st(Q1, a) + st(Q2, 'url(#g)'),
  `<linearGradient id="g" gradientUnits="userSpaceOnUse" x1="184" y1="112" x2="116" y2="152">` +
  `<stop offset="0" stop-color="${a}"/><stop offset=".5" stop-color="${b}"/><stop offset="1" stop-color="${c}"/></linearGradient>`);
fs.writeFileSync('quadrado-color.svg', quad(NAVY, DEEP, SKY));
fs.writeFileSync('quadrado-dark.svg', quad(W, CYAN, SKY));
fs.writeFileSync('quadrado-black.svg', quad('#000', '#000', '#000'));

// original (ronda 2) copiado para comparação
for (const v of ['color', 'dark', 'black']) fs.copyFileSync(`../v2/progresso-${v}.svg`, `progresso-${v}.svg`);

// ---- afinações (v2)
// Segmentado: cortes de 9° em vez de 12°
const A2 = 'M72 226V106A56 56 0 0 1 110.23 52.90', B2 = 'M118.76 50.77A56 56 0 0 1 181.10 88.23', C2 = 'M183.23 96.76A56 56 0 0 1 142.49 160.09';
const seg2 = (a, b, c) => svg(st(A2, a) + st(B2, b) + st(C2, c) + `<circle cx="142.49" cy="160.09" r="20" fill="${c}"/>`);
fs.writeFileSync('segmentado-color.svg', seg2(NAVY, DEEP, SKY));
fs.writeFileSync('segmentado-dark.svg', seg2(W, CYAN, SKY));
fs.writeFileSync('segmentado-black.svg', seg2('#000', '#000', '#000'));
// Quadrado: gradiente vertical só no bojo (sem costura visível)
const R1 = 'M72 216V92A36 36 0 0 1 108 56H148A36 36 0 0 1 184 92V93';
const R2 = 'M184 92V116A36 36 0 0 1 148 152H120';
const quad2 = (a, b, c) => svg(st(R1, a) + st(R2, 'url(#g)'),
  `<linearGradient id="g" gradientUnits="userSpaceOnUse" x1="0" y1="90" x2="0" y2="172">` +
  `<stop offset="0" stop-color="${a}"/><stop offset=".5" stop-color="${b}"/><stop offset="1" stop-color="${c}"/></linearGradient>`);
fs.writeFileSync('quadrado-color.svg', quad2(NAVY, DEEP, SKY));
fs.writeFileSync('quadrado-dark.svg', quad2(W, CYAN, SKY));
fs.writeFileSync('quadrado-black.svg', quad2('#000', '#000', '#000'));
// Original: ponta redonda desenhada como círculo (tira o "caroço" no início do gradiente) e gradiente sem costura
const P1 = 'M72 206V106A56 56 0 0 1 156 57.5', P2 = 'M156 57.5A56 56 0 0 1 142.49 160.09';
const prog2 = (a, b, c) => svg(st(P1, a, 'round') + st(P2, 'url(#g)') + `<circle cx="142.49" cy="160.09" r="20" fill="url(#g)"/>`,
  `<linearGradient id="g" gradientUnits="userSpaceOnUse" x1="160" y1="76" x2="150" y2="170">` +
  `<stop offset="0" stop-color="${a}"/><stop offset=".45" stop-color="${b}"/><stop offset="1" stop-color="${c}"/></linearGradient>`);
fs.writeFileSync('progresso-color.svg', prog2(NAVY, DEEP, SKY));
fs.writeFileSync('progresso-dark.svg', prog2(W, CYAN, SKY));
fs.writeFileSync('progresso-black.svg', prog2('#000', '#000', '#000'));
