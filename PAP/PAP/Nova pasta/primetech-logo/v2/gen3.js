const fs = require('fs');
const NAVY = '#0B1B2A', DEEP = '#0096C7', CYAN = '#00B4D8', SKY = '#38BDF8', W = '#FFFFFF';
const svg = (b, defs = '') => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256">${defs ? `<defs>${defs}</defs>` : ''}${b}</svg>\n`;

// Progresso v2: haste + primeira parte do anel numa cor; o resto acende em gradiente até à ponta
const s1 = 'M72 206V106A56 56 0 0 1 156 57.5';
const s2 = 'M156 57.5A56 56 0 0 1 142.49 160.09';
const prog = (a, b, c) => svg(
  `<path d="${s1}" fill="none" stroke="${a}" stroke-width="40" stroke-linecap="round" stroke-linejoin="round"/>` +
  `<path d="${s2}" fill="none" stroke="url(#g)" stroke-width="40" stroke-linecap="round"/>`,
  `<linearGradient id="g" gradientUnits="userSpaceOnUse" x1="160" y1="52" x2="150" y2="170">` +
  `<stop offset="0" stop-color="${a}"/><stop offset=".45" stop-color="${b}"/><stop offset="1" stop-color="${c}"/></linearGradient>`);
fs.writeFileSync('progresso-color.svg', prog(NAVY, DEEP, SKY));
fs.writeFileSync('progresso-dark.svg', prog(W, CYAN, SKY));
fs.writeFileSync('progresso-black.svg', prog('#000', '#000', '#000'));

// Linhas: corte para tamanhos pequenos (uma só rota, mais grossa, com a paragem)
fs.writeFileSync('linhas-small.svg', svg(
  `<path d="M74 214V102A40 40 0 0 1 114 62H136A54 54 0 0 1 136 170H128" fill="none" stroke="${NAVY}" stroke-width="48" stroke-linecap="round" stroke-linejoin="round"/>` +
  `<circle cx="128" cy="170" r="10" fill="${W}"/>`));
