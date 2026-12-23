// Faz o som dos vídeos, só com contas: nenhum ficheiro nem amostra de terceiros.
// Só o comercial (11) junta o som que veio com a cena gerada.
// Uso: node som.mjs            (escreve public/som/*.wav)
import {existsSync, mkdirSync, readFileSync, writeFileSync} from 'node:fs';

const TAXA = 44100, FPS = 30, TAU = Math.PI * 2;
const hz = (n) => 440 * 2 ** ((n - 69) / 12); // número MIDI para frequência
let semente = 7;
const ruido = () => { semente = (semente * 16807) % 2147483647; return semente / 1073741823.5 - 1; };

class Faixa {
  constructor(fotogramas) { this.n = Math.round((fotogramas / FPS) * TAXA); this.e = new Float32Array(this.n); this.d = new Float32Array(this.n); this.eco = new Float32Array(this.n); }
  /** Soma um som que começa no fotograma `f`; `fn(t)` devolve a onda aos `t` segundos. */
  poe(f, dura, vol, fn, {lado = 0, eco = 0} = {}) {
    const i0 = Math.round((f / FPS) * TAXA), n = Math.round(dura * TAXA), sai = 0.006 * TAXA;
    const le = Math.cos(((lado + 1) * Math.PI) / 4) * Math.SQRT2, ld = Math.sin(((lado + 1) * Math.PI) / 4) * Math.SQRT2;
    for (let i = 0; i < n && i0 + i < this.n; i++) {
      if (i0 + i < 0) continue;
      const x = fn(i / TAXA, i) * vol * Math.min(1, i / 60, (n - i) / sai); // entra e sai sem estalo
      this.e[i0 + i] += x * le; this.d[i0 + i] += x * ld; this.eco[i0 + i] += x * eco;
    }
  }
  /** Sala simples: quatro ecos que se realimentam, abafados. */
  sala() {
    [[1557, 1], [1617, -1], [1491, 1], [1422, -1], [2110, 1], [2297, -1]].forEach(([m, lado]) => {
      const b = new Float32Array(m); let p = 0, g = 0;
      for (let i = 0; i < this.n; i++) { const y = b[p]; g += (y - g) * 0.42; b[p] = this.eco[i] + g * 0.8; p = (p + 1) % m; (lado > 0 ? this.e : this.d)[i] += y * 0.16; (lado > 0 ? this.d : this.e)[i] += y * 0.05; }
    });
  }
}

/* ---------- instrumentos ---------- */
const cai = (t, k) => Math.exp(-t * k);
const filtro = (corte) => { let a = 0, b = 0; return (x, c = corte) => { const g = 1 - Math.exp((-TAU * c) / TAXA); a += (x - a) * g; b += (a - b) * g; return b; }; };
const serra = (h, t) => { let s = 0; for (let k = 1; k <= 7 && h * k < 9000; k++) s += Math.sin(TAU * h * k * t) / k; return s * 0.6; };

const I = {
  bombo: (F, f, v = 1) => F.poe(f, 0.32, 0.85 * v, (t) => Math.sin(TAU * (46 * t + 5.2 * (1 - cai(t, 26)))) * cai(t, 11)),
  prato: (F, f, v = 1, longo = 0) => { let u = 0; F.poe(f, longo ? 0.22 : 0.06, 0.2 * v, (t) => { const r = ruido(), x = r - u; u = r; return x * cai(t, longo ? 18 : 75); }, {lado: 0.25}); },
  palma: (F, f, v = 1) => { const a = filtro(2600), b = filtro(700); F.poe(f, 0.24, 0.9 * v, (t) => { const r = ruido(); return (a(r) - b(r)) * (cai(t, 24) + (t < 0.024 ? 0.7 * cai(t % 0.012, 220) : 0)); }, {eco: 0.35}); },
  baixo: (F, f, n, dura, v = 1) => { const l = filtro(420); F.poe(f, dura, 0.5 * v, (t) => l(serra(hz(n), t) + Math.sin(TAU * hz(n) * t)) * cai(t, 2.2)); },
  corda: (F, f, n, v = 1, lado = 0) => { // corda dedilhada
    const m = Math.round(TAXA / hz(n)), b = Float32Array.from({length: m}, ruido); let p = 0;
    F.poe(f, 1.3, 0.36 * v, () => { const y = b[p], q = (p + 1) % m; b[p] = (y + b[q]) * 0.4975; p = q; return y; }, {lado, eco: 0.3});
  },
  tecla: (F, f, n, v = 1, lado = 0) => F.poe(f, 0.9, 0.24 * v, (t) => (Math.sin(TAU * hz(n) * t) + 0.35 * Math.sin(TAU * hz(n) * 4 * t) * cai(t, 16) + 0.18 * Math.sin(TAU * hz(n) * 2 * t)) * cai(t, 5), {lado, eco: 0.4}),
  sino: (F, f, n, v = 1) => F.poe(f, 2.2, 0.22 * v, (t) => (Math.sin(TAU * hz(n) * t) * cai(t, 2.2) + 0.5 * Math.sin(TAU * hz(n) * 2.76 * t) * cai(t, 5) + 0.25 * Math.sin(TAU * hz(n) * 5.4 * t) * cai(t, 11)), {eco: 0.6}),
  manto: (F, f, notas, dura, v = 1) => notas.forEach((n, i) => { const l = filtro(900); F.poe(f, dura, 0.1 * v, (t) => l(serra(hz(n), t) + serra(hz(n) * 1.004, t)) * Math.min(1, t / 0.5, Math.max(0, dura - t) / 0.7), {lado: i % 2 ? 0.45 : -0.45, eco: 0.45}); }),
  vento: (F, f, dura, v = 1, sobe = true) => { const a = filtro(500), b = filtro(180); F.poe(f, dura, 1.1 * v, (t) => { const k = t / dura, c = 300 + 3200 * (sobe ? k * k : (1 - k) ** 2), r = ruido(); return (a(r, c) - b(r, c * 0.3)) * Math.sin(Math.PI * k) ** 1.5; }, {eco: 0.25}); },
  salta: (F, f, v = 1, n = 76) => F.poe(f, 0.12, 0.34 * v, (t) => Math.sin(TAU * hz(n) * (t + 0.9 * t * t * 6)) * cai(t, 30), {eco: 0.2}),
  tique: (F, f, v = 1) => F.poe(f, 0.03, 0.3 * v, (t) => Math.sin(TAU * 2300 * t) * cai(t, 190)),
  risco: (F, f, v = 1) => { const a = filtro(3800), b = filtro(1500); F.poe(f, 0.2, 0.75 * v, (t) => { const r = ruido(); return (a(r) - b(r)) * Math.sin(Math.PI * Math.min(1, t / 0.2)) * (0.6 + 0.4 * Math.sin(TAU * 46 * t)); }); },
  baque: (F, f, v = 1) => { const l = filtro(320); F.poe(f, 0.4, 0.9 * v, (t) => (Math.sin(TAU * (62 * t + 2 * (1 - cai(t, 30)))) + l(ruido()) * 2) * cai(t, 12)); },
  motor: (F, f, dura, v = 1) => { const l = filtro(240); F.poe(f, dura, 0.4 * v, (t) => l(serra(41 + 9 * (t / dura), t) + 0.7 * ruido()) * Math.min(1, t / 0.3, Math.max(0, dura - t) / 0.4)); },
  buzina: (F, f, v = 1) => [0, 5].forEach((k) => F.poe(f + k, 0.13, 0.17 * v, (t) => { const l = serra(349, t) + serra(440, t); return l * 0.6; }, {eco: 0.3})),
  portas: (F, f, v = 1) => { const a = filtro(4200), b = filtro(1400); F.poe(f, 0.45, 0.5 * v, (t) => { const r = ruido(); return (a(r) - b(r)) * cai(t, 6); }); },
};

/** Som gravado de uma cena (WAV estéreo a 44,1 kHz), somado a partir do início. */
const cena = (F, ficheiro, vol, fim) => {
  const b = readFileSync(ficheiro), i0 = b.indexOf('data') + 8, n = Math.min(F.n, (b.length - i0) >> 2, Math.round(fim * TAXA));
  for (let i = 0; i < n; i++) { const p = vol * Math.min(1, i / 2000, (n - i) / (0.8 * TAXA)); F.e[i] += (b.readInt16LE(i0 + i * 4) / 32768) * p; F.d[i] += (b.readInt16LE(i0 + i * 4 + 2) / 32768) * p; }
};
/** Chávena pousada no pires: três parciais que não fazem acorde, e um segundo toque mais fraco. */
const chavena = (F, f) => [[0, 1], [3.2, 0.4]].forEach(([k, v]) => F.poe(f + k, 0.5, 0.3 * v, (t) => Math.sin(TAU * 1870 * t) * cai(t, 17) + 0.7 * Math.sin(TAU * 3140 * t) * cai(t, 24) + 0.45 * Math.sin(TAU * 5230 * t) * cai(t, 38), {lado: 0.2, eco: 0.35}));
const vapor = (F, f, dura, v) => { const a = filtro(5200), b = filtro(2300); F.poe(f, dura, 0.32 * v, (t) => { const r = ruido(); return (a(r) - b(r)) * Math.sin(Math.PI * Math.min(1, t / dura)) ** 0.7; }, {lado: -0.35, eco: 0.2}); };

/** Conversa ao longe numa sala: vozes sem palavras, só o balanço da fala abafado. */
const sala = (F, f, dura, v) => [[330, 2.1, -0.6], [430, 2.9, 0.5], [270, 1.7, 0.1]].forEach(([corte, ritmo, lado], k) => { const a = filtro(corte * 2), b = filtro(corte * 0.6); F.poe(f, dura, 0.5 * v, (t) => { const r = ruido(); return (a(r) - b(r)) * (0.35 + 0.65 * Math.max(0, Math.sin(TAU * ritmo * t + k * 2 + 2 * Math.sin(t * 1.3 + k))) ** 1.5) * Math.min(1, t / 0.4, Math.max(0, dura - t) / 0.5); }, {lado, eco: 0.5}); });

/* ---------- acompanhamento ---------- */
/** Repete `acordes` (um por compasso de 4 tempos) entre os fotogramas dados, com as camadas pedidas. */
const banda = (F, {de = 0, ate, tempo, acordes, com, forca = 1}) => {
  for (let k = 0, f = de; f < ate - 0.5; k++, f = de + (k * tempo) / 4) {
    const ac = acordes[Math.floor(k / 16) % acordes.length], s = k % 16, falta = (ate - f) / FPS;
    const [tom] = ac;
    if (com.bombo && (s % 8 === 0 || (com.bombo > 1 && s % 4 === 0) || s === 10)) I.bombo(F, f, forca * (s === 10 ? 0.6 : 0.9));
    if (com.palma && s % 8 === 4) I.palma(F, f, forca * 0.55);
    if (com.prato && s % 2 === 0) I.prato(F, f, forca * (s % 4 === 2 ? 0.75 : 0.4), 0);
    if (com.baixo && [0, 3, 6, 10, 12].includes(s)) I.baixo(F, f, tom - 24, Math.min(0.42, falta), forca * 0.62);
    if (com.corda && s % com.corda === 0) I.corda(F, f, ac[(k / com.corda) % ac.length | 0] + (s >= 8 ? 12 : 0), forca * 0.62, s % 4 ? 0.35 : -0.35);
    if (com.tecla && s % com.tecla === 0) I.tecla(F, f, ac[((k / com.tecla) | 0) % ac.length] + 12, forca * 0.7, s % 4 ? -0.3 : 0.3);
    if (com.manto && s === 0) I.manto(F, f, ac, Math.min((tempo * 4) / FPS + 0.5, falta), forca * com.manto);
  }
};
/** O fecho comum: o autocarro chega, o nome assenta e fica um acorde. */
const fecho = (F, de, ac, dura) => {
  I.vento(F, de - 8, 0.85, 0.8); I.baque(F, de + 16, 0.5);
  ac.forEach((n, i) => I.sino(F, de + 16 + i * 5, n + 12, 0.75));
  I.manto(F, de - 6, ac, (dura - de + 6) / FPS, 1); I.baixo(F, de + 16, ac[0] - 24, 1.6, 0.7);
};

const DO = [60, 64, 67, 71], LAm = [57, 60, 64, 67], FA = [53, 57, 60, 64], SOL = [55, 59, 62, 67], REm = [50, 57, 60, 65], MIm = [52, 59, 62, 67], SIb = [58, 62, 65, 69];
const cada = (de, ate, passo, fn) => { for (let f = de, i = 0; f < ate; f += passo, i++) fn(f, i); };

/** [nome, fotogramas, compositor] - os fotogramas são os das cenas em src/videos. */
const VIDEOS = [
  ['01-os-numeros', 450, (F) => {
    banda(F, {ate: 180, tempo: 15, acordes: [LAm, FA], com: {baixo: 1, prato: 1, bombo: 1, tecla: 4}, forca: 0.85});
    cada(26, 70, 2, (f, i) => I.tique(F, f, 0.5 + (i % 3) * 0.15));
    I.vento(F, 168, 0.5, 0.4); I.baque(F, 180, 0.7); cada(184, 226, 2, (f, i) => I.salta(F, f, 0.22, 72 + ((i * 5) % 12)));
    banda(F, {de: 180, ate: 345, tempo: 15, acordes: [FA, SOL, DO], com: {baixo: 1, prato: 1, bombo: 2, palma: 1, tecla: 2}});
    I.vento(F, 286, 1.3, 0.4); I.buzina(F, 330, 0.8); I.motor(F, 332, 1.2, 0.8); fecho(F, 360, DO, 450);
  }],
  ['02-a-conversa', 540, (F) => {
    [2, 32, 112, 146, 306].forEach((f) => I.salta(F, f, 0.9, 74)); [62, 80, 194, 238, 342].forEach((f) => I.salta(F, f, 0.9, 81));
    cada(206, 236, 6, (f) => I.tique(F, f, 0.4));
    banda(F, {ate: 234, tempo: 18, acordes: [REm, SIb], com: {corda: 4, baixo: 1}, forca: 0.6});
    I.sino(F, 238, 77, 0.8);
    banda(F, {de: 234, ate: 372, tempo: 18, acordes: [FA, DO], com: {corda: 2, baixo: 1, prato: 1, bombo: 1}, forca: 0.8});
    I.vento(F, 366, 0.9, 0.6); banda(F, {de: 378, ate: 446, tempo: 18, acordes: [SIb, DO], com: {corda: 2, baixo: 1, prato: 1, bombo: 2, palma: 1}}); fecho(F, 450, FA, 540);
  }],
  ['03-o-papel', 540, (F) => {
    banda(F, {ate: 280, tempo: 20, acordes: [LAm, REm, MIm], com: {corda: 4, baixo: 1}, forca: 0.72});
    cada(0, 280, 20, (f) => I.tique(F, f, 0.55));
    [3, 4, 11].forEach((n, i) => I.risco(F, 128 + i * 4, 0.8 - n * 0.01)); [184, 188].forEach((f) => I.risco(F, f, 0.8)); cada(232, 268, 4, (f) => I.risco(F, f, 0.7));
    I.risco(F, 284, 0.8); I.risco(F, 292, 0.9); I.sino(F, 300, 76, 0.9);
    I.manto(F, 280, FA, 2, 0.9); I.vento(F, 338, 0.7, 0.55); I.baque(F, 361, 0.5); I.vento(F, 364, 0.7, 0.5); I.salta(F, 392, 0.7);
    banda(F, {de: 380, ate: 446, tempo: 20, acordes: [FA, SOL], com: {corda: 2, baixo: 1, bombo: 2, prato: 1, palma: 1}}); fecho(F, 450, DO, 540);
  }],
  ['04-um-dia-na-leziria', 600, (F) => {
    [[0, DO], [92, FA], [184, SOL], [276, LAm], [368, FA]].forEach(([f, a], i) => {
      I.manto(F, f, a, 3.4, 1); I.motor(F, f, 3, 0.55); if (i) I.vento(F, f - 12, 0.7, 0.3, false); I.tecla(F, f + 2, a[2] + 24, 0.8);
      banda(F, {de: f, ate: f + 90, tempo: 20, acordes: [a], com: {corda: i === 4 ? 4 : 2, baixo: 1, prato: i > 0 && i < 4, bombo: i > 0 && i < 4 ? 1 : 0}, forca: i === 4 ? 0.6 : 0.8});
    });
    [14, 18, 22, 40, 44].forEach((f, i) => I.salta(F, f, 0.25, 93 + (i % 3) * 2)); // pássaros de manhã
    cada(376, 456, 9, (f) => { I.tique(F, f, 0.14); I.tique(F, f + 2, 0.14); }); // grilos à noite
    I.manto(F, 458, SOL, 1.9, 1); fecho(F, 510, DO, 600);
  }],
  ['05-cinco-linhas', 450, (F) => {
    banda(F, {ate: 300, tempo: 15, acordes: [LAm, LAm, FA, SOL, LAm], com: {bombo: 2, palma: 1, prato: 1, baixo: 1}, forca: 1});
    [0, 60, 120, 180, 240].forEach((f, i) => { if (i) I.vento(F, f - 8, 0.45, 0.5); I.baque(F, f, 0.7); I.sino(F, f, [69, 72, 74, 76, 79][i], 0.6); cada(f + 10, f + 44, 5, (g, k) => I.tecla(F, g, [57, 60, 64, 67, 69, 72, 76][k] + 12, 0.5)); });
    I.vento(F, 290, 0.5, 0.5); I.baque(F, 300, 0.8); banda(F, {de: 300, ate: 356, tempo: 15, acordes: [DO], com: {bombo: 2, palma: 1, prato: 1, baixo: 1, tecla: 1}}); fecho(F, 360, DO, 450);
  }],
  ['06-sem-rede', 360, (F) => {
    I.manto(F, 0, LAm, 2.2, 1.3); [30, 38, 46, 54].forEach((f, i) => I.tecla(F, f, 76 - i * 4, 0.9));
    I.vento(F, 50, 0.7, 0.35, false); I.baque(F, 62, 0.45);
    [92, 107].forEach((f) => I.tique(F, f, 0.35)); // quase silêncio
    I.sino(F, 122, 72, 1); I.manto(F, 122, FA, 2.6, 1.3); [130, 138, 146].forEach((f, i) => I.tecla(F, f, 72 + [0, 4, 7][i], 0.9));
    I.manto(F, 192, SOL, 2.8, 1.3); cada(192, 264, 15, (f, i) => I.tecla(F, f, SOL[i % 4] + 12, 0.7)); fecho(F, 270, DO, 360);
  }],
  ['07-a-corrida', 600, (F) => {
    const B = {tempo: 12, com: {bombo: 2, palma: 1, prato: 1, baixo: 1, corda: 2}};
    banda(F, {...B, ate: 114, acordes: [LAm, MIm]}); cada(0, 116, 5, (f) => I.tique(F, f, 0.4)); I.buzina(F, 96, 0.7); I.motor(F, 94, 1.3, 0.8); I.baque(F, 120, 0.5); I.tecla(F, 126, 57, 0.9); I.tecla(F, 134, 53, 0.9);
    I.vento(F, 150, 0.4, 0.4); banda(F, {...B, de: 156, ate: 212, acordes: [REm]}); I.vento(F, 160, 2.2, 0.75); I.vento(F, 208, 1.3, 0.6, false); I.motor(F, 190, 1.4, 0.6);
    I.vento(F, 246, 0.4, 0.4); banda(F, {...B, de: 252, ate: 302, acordes: [MIm]}); cada(252, 336, 8, (f, i) => I.baque(F, f, 0.36 + (i % 2) * 0.12)); I.salta(F, 302, 1, 60); I.motor(F, 284, 1.5, 0.6);
    I.vento(F, 342, 0.4, 0.4); banda(F, {de: 348, ate: 504, tempo: 24, acordes: [FA, DO], com: {corda: 4, baixo: 1, prato: 1}, forca: 0.85}); I.motor(F, 380, 1.6, 0.7); I.portas(F, 424, 0.8); I.salta(F, 460, 0.8, 72); I.portas(F, 462, 0.7); I.buzina(F, 474, 0.6); I.motor(F, 474, 1.3, 0.7);
    fecho(F, 510, FA, 600);
  }],
  ['08-o-produto', 600, (F) => {
    I.manto(F, 0, LAm, 3.4, 1.4); I.vento(F, 4, 2.6, 0.35); I.baque(F, 0, 0.6);
    banda(F, {de: 90, ate: 318, tempo: 18, acordes: [LAm, FA, DO], com: {baixo: 1, bombo: 1, prato: 1, manto: 0.7}, forca: 0.95});
    [90, 210, 318, 420].forEach((f) => { I.vento(F, f - 12, 0.6, 0.45); I.baque(F, f, 0.8); I.sino(F, f + 2, 76, 0.45); });
    banda(F, {de: 318, ate: 504, tempo: 18, acordes: [SOL, FA, SOL], com: {baixo: 1, bombo: 2, prato: 1, palma: 1, manto: 0.7, tecla: 2}}); fecho(F, 510, DO, 600);
  }],
  ['09-feito-ca', 540, (F) => {
    banda(F, {ate: 180, tempo: 20, acordes: [DO, FA], com: {corda: 2, baixo: 1, manto: 0.8}, forca: 0.9}); [8, 15, 22, 29].forEach((f, i) => I.tecla(F, f, DO[i] + 12, 1));
    cada(82, 108, 6, (f) => I.tique(F, f, 0.4)); [96, 106].forEach((f) => I.salta(F, f, 0.8));
    banda(F, {de: 184, ate: 296, tempo: 20, acordes: [LAm, REm], com: {corda: 4, baixo: 1}, forca: 0.8}); I.baque(F, 216, 0.45); cada(220, 298, 20, (f) => I.tique(F, f, 0.5));
    I.sino(F, 304, 76, 0.8); banda(F, {de: 302, ate: 388, tempo: 20, acordes: [FA, SOL], com: {corda: 2, baixo: 1, bombo: 1, prato: 1}});
    I.vento(F, 384, 0.6, 0.4); banda(F, {de: 392, ate: 446, tempo: 20, acordes: [SOL], com: {corda: 2, baixo: 1, bombo: 2, prato: 1, palma: 1}}); fecho(F, 450, DO, 540);
  }],
  ['10-a-seguir', 450, (F) => {
    I.manto(F, 0, REm, 3, 1.2); cada(4, 74, 8, (f, i) => I.risco(F, f, 0.3 + (i % 2) * 0.1)); banda(F, {ate: 176, tempo: 15, acordes: [REm, SIb], com: {tecla: 4, prato: 1, baixo: 1, manto: 0.7}, forca: 0.8});
    [82, 104, 126].forEach((f, i) => I.salta(F, f, 0.8, 74 + i * 3)); I.vento(F, 168, 0.6, 0.45); I.baque(F, 180, 0.7);
    banda(F, {de: 180, ate: 342, tempo: 15, acordes: [SIb, FA, DO], com: {bombo: 2, palma: 1, prato: 1, baixo: 1, tecla: 2}}); I.sino(F, 344, 77, 0.9); fecho(F, 360, FA, 450);
  }],
  // O comercial filmado corre a 24 imagens por segundo: aqui os tempos vão em segundos.
  ['11-treze-minutos', 660, (F) => {
    const s = (t) => t * FPS;
    cena(F, 'public/cenas/paragem.wav', 3.2, 10.8);
    I.manto(F, s(4.1), [45, 57, 64], 6.4, 0.75); I.tecla(F, s(4.7), 69, 0.4); I.tecla(F, s(7.2), 72, 0.4, 0.2);
    I.vento(F, s(9.7), 0.7, 0.35); I.baque(F, s(10.6), 0.4); I.salta(F, s(11.8), 0.6, 79);
    banda(F, {de: s(11), ate: s(16.4), tempo: 20, acordes: [FA, DO], com: {tecla: 2, baixo: 1, manto: 0.7}, forca: 0.75});
    I.sino(F, s(11.9), 77, 0.5);
    chavena(F, s(13.95)); vapor(F, s(14.35), 1.1, 0.5); chavena(F, s(15.6));
    I.motor(F, s(15.2), 2.6, 1); I.portas(F, s(17.15), 0.9); fecho(F, s(17), DO, 660);
  }],
  // A versão completa. Um compasso são 2,667 s e começa aos 10,9: o autocarro (21,57) e o fecho (29,57) caem no primeiro tempo.
  ['12-treze-minutos-completo', 1050, (F) => {
    const s = (t) => t * FPS, c = (n) => s(10.9) + n * 80;
    cena(F, 'public/cenas/paragem.wav', 3.2, 10.8);
    I.manto(F, s(4.1), [45, 57, 64], 6.4, 0.75); I.tecla(F, s(4.7), 69, 0.4); I.tecla(F, s(7.2), 72, 0.4, 0.2);
    I.vento(F, s(9.7), 0.7, 0.35); I.baque(F, s(10.6), 0.4); I.salta(F, s(11.8), 0.6, 79); I.sino(F, s(11.9), 77, 0.5);
    banda(F, {de: c(0), ate: c(1.25), tempo: 20, acordes: [FA, DO], com: {tecla: 2, baixo: 1, manto: 0.7}, forca: 0.7});
    // café: a chávena pousa, a máquina sopra, a música fica com menos gente
    sala(F, s(14.05), 7.6, 0.5); chavena(F, s(14.25)); vapor(F, s(14.7), 1.5, 0.45); chavena(F, s(17.5)); chavena(F, s(19.55));
    banda(F, {de: c(1.25), ate: c(4), tempo: 20, acordes: [FA, SOL, LAm], com: {corda: 2, baixo: 1, manto: 0.5}, forca: 0.7});
    // autocarro: cresce com ele na estrada
    I.vento(F, s(21), 0.8, 0.35); I.motor(F, s(21.7), 4.2, 0.9); I.portas(F, s(25.2), 0.8);
    banda(F, {de: c(4), ate: c(5.5), tempo: 20, acordes: [FA, SOL], com: {corda: 2, baixo: 1, bombo: 1, prato: 1, manto: 0.8}, forca: 0.75});
    // viagem: tudo aberto
    I.motor(F, s(25.7), 4.1, 0.45);
    banda(F, {de: c(5.5), ate: c(7), tempo: 20, acordes: [SOL, LAm, FA], com: {corda: 2, tecla: 4, baixo: 1, bombo: 2, prato: 1, manto: 1}, forca: 0.85});
    [[5.5, 79], [5.875, 76], [6, 77], [6.375, 81], [6.625, 79]].forEach(([k, n]) => I.sino(F, c(k), n, 0.55));
    fecho(F, c(7) - 8, DO, 1050);
  }],
  // A versão da estrada vazia. Cada minuto da app é um tempo (13 fotogramas do filme, 16,25 daqui) e o compasso 1 começa aos 14,667 s.
  ['13-treze-minutos-estrada', 1087, (F) => {
    const s = (t) => t * FPS, T = 16.25, c = (n) => s(14.6667) + n * T * 4;
    cena(F, 'public/cenas/paragem.wav', 3.2, 10.9);
    I.manto(F, s(4.1), [45, 57, 64], 6.4, 0.75); I.tecla(F, s(4.7), 69, 0.4); I.tecla(F, s(7.2), 72, 0.4, 0.2);
    // a resposta: o telemóvel entra e a música assenta
    I.vento(F, s(9.7), 0.7, 0.35); I.baque(F, s(10.6), 0.35); I.salta(F, s(11.45), 0.5, 76); I.salta(F, s(12.0), 0.6, 81);
    I.manto(F, c(-2), FA, 4.6, 0.8); I.sino(F, s(12.0), 77, 0.45);
    // a espera: um toque por minuto, cada vez com mais gente
    cada(0, 12, 1, (k) => { I.tique(F, c(0) + k * T, 0.55 + k * 0.03); I.tecla(F, c(0) + k * T, [69, 72, 76, 72, 65, 69, 72, 69, 67, 71, 74, 79][k], 0.55 + k * 0.03, k % 2 ? 0.25 : -0.25); });
    banda(F, {de: c(0), ate: c(1), tempo: T, acordes: [LAm], com: {baixo: 1, manto: 0.7}, forca: 0.6});
    banda(F, {de: c(1), ate: c(3) - 4, tempo: T, acordes: [FA, SOL], com: {baixo: 1, manto: 0.9, corda: 2, prato: 1}, forca: 0.7});
    // o foco salta para a estrada: tudo pára, só o vento e os faróis
    I.vento(F, c(3) - 14, 0.9, 0.45); I.sino(F, c(3), 72, 0.8); I.sino(F, c(3) + T, 79, 0.6); I.manto(F, c(3), DO, 2.6, 0.9); I.motor(F, c(3) + 10, 6.1, 0.65);
    banda(F, {de: c(3.5), ate: c(4), tempo: T, acordes: [DO], com: {corda: 2}, forca: 0.6});
    // o autocarro chega
    banda(F, {de: c(4), ate: c(6), tempo: T, acordes: [FA, SOL], com: {corda: 2, baixo: 1, bombo: 1, prato: 1, manto: 0.9}, forca: 0.8});
    I.portas(F, c(6) - 11, 0.8);
    // a viagem
    I.motor(F, c(6), 3.6, 0.45);
    banda(F, {de: c(6), ate: c(7.5), tempo: T, acordes: [LAm, FA], com: {corda: 2, tecla: 4, baixo: 1, bombo: 2, prato: 1, manto: 1}, forca: 0.85});
    [[6, 76], [6.5, 81], [7, 77], [7.25, 79]].forEach(([k, n]) => I.sino(F, c(k), n, 0.5));
    fecho(F, c(7.5) - 8, DO, 1087);
  }],
];

/* ---------- acabamento ---------- */
const ALVO = 10 ** (-17 / 20), TETO = 10 ** (-1.5 / 20); // volume médio igual em todos; picos abaixo de -1,5 dB
mkdirSync('public/som', {recursive: true});
for (const [nome, fotogramas, compor] of VIDEOS) {
  if (nome.includes('treze-minutos') && !existsSync('public/cenas/paragem.wav')) { console.log(nome, 'sem a cena em public/cenas: saltado'); continue; }
  const F = new Faixa(fotogramas); compor(F); F.sala();
  let soma = 0; for (let i = 0; i < F.n; i++) soma += F.e[i] ** 2 + F.d[i] ** 2;
  const g = ALVO / Math.sqrt(soma / (2 * F.n)), dobra = (x) => TETO * Math.tanh(x / TETO); // os picos arredondam-se, não se cortam
  const b = Buffer.alloc(44 + F.n * 4);
  b.write('RIFF', 0); b.writeUInt32LE(36 + F.n * 4, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(2, 22); b.writeUInt32LE(TAXA, 24); b.writeUInt32LE(TAXA * 4, 28); b.writeUInt16LE(4, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(F.n * 4, 40);
  for (let i = 0; i < F.n; i++) {
    const p = Math.min(1, i / 220, (F.n - 1 - i) / (0.45 * TAXA)); // acaba a sumir-se
    b.writeInt16LE(Math.round(dobra(F.e[i] * g) * p * 32767), 44 + i * 4); b.writeInt16LE(Math.round(dobra(F.d[i] * g) * p * 32767), 46 + i * 4);
  }
  writeFileSync(`public/som/${nome}.wav`, b);
  console.log(nome, `${(F.n / TAXA).toFixed(1)} s`);
}
