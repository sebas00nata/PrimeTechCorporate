// Grava em public/cenas as imagens dos comerciais 12 e 13. Uso: node cenas3d/gravar.mjs [cafe] [fumo] [autocarro] [viagem] [espera] [chegada]
// Precisa de public/cenas/paragem.mp4 (a cena filmada, que não está no repositório). O fumo usa o café, por isso vem depois dele.
import {execFileSync} from 'node:child_process';
import {mkdirSync, mkdtempSync, writeFileSync} from 'node:fs';
import {tmpdir} from 'node:os';
import path from 'node:path';
import {RenderInternals} from '@remotion/renderer';

const quais = process.argv.length > 2 ? process.argv.slice(2) : ['cafe', 'fumo', 'autocarro', 'viagem', 'espera', 'chegada'];
const cenas = path.resolve('public/cenas'), temp = mkdtempSync(path.join(tmpdir(), 'cenas3d-'));
const ffmpeg = (...a) => execFileSync(RenderInternals.getExecutablePath({type: 'ffmpeg', indent: false, logLevel: 'error', binariesDirectory: null}), ['-v', 'error', '-y', ...a]);
const nome = (i, n = 4) => String(i).padStart(n, '0');
const conta = (n, fn) => Array.from({length: n}, (_, i) => ({nome: nome(i), ...fn(i)}));
const desenha = (p) => { const f = path.join(temp, `${p.shader}.json`); writeFileSync(f, JSON.stringify({largura: 1920, altura: 804, mosaico: 512, formato: 'jpg', imagens: cenas, ...p})); execFileSync(process.execPath, ['cenas3d/oficina.mjs', f], {stdio: 'inherit'}); };

const suave = (x) => { const y = Math.max(0, Math.min(1, x)); return y * y * (3 - 2 * y); };
const filmada = () => ffmpeg('-i', path.join(cenas, 'paragem.mp4'), '-frames:v', '99', path.join(temp, 'larga-%03d.png'));
/** Os últimos 25 fotogramas do plano aberto, em câmara lenta, com o autocarro à distância dada (em metros) a cada segundo. */
const vem = (saida, n, dist, aperta) => {
  filmada();
  desenha({shader: 'estrada.glsl', passagens: 20, cru: true, imagens: temp, saida: path.join(cenas, saida), quadros: conta(n, (i) => {
    const k = i / (n - 1), s = 73 + 23.99 * k, a = Math.floor(s);
    return {u: {uDist: dist(i / 24), uLomba: [0, 0], uForte: 1, uMistura: s - a, uLargo: 950 - aperta * k, uCentro: [590 + 2 * k, 388 - 2 * k], uEspera: 0, uDesfoque: 0}, tex: {tA: `larga-${nome(a + 1, 3)}.png`, tB: `larga-${nome(Math.min(a + 2, 99), 3)}.png`}};
  })});
};

const receitas = {
  // três chávenas: cheia, a meio e no fim (200 raios por ponto, cerca de 7 minutos ao todo)
  cafe: () => {
    desenha({shader: 'cafe.glsl', largura: 2112, altura: 884, passagens: 200, mosaico: 256, exposicao: 0.44, formato: 'png', saida: temp, quadros: [
      {nome: 'cheia', u: {uNivel: 4.6, uSol: 0, uNata: 1, uColher: 1, uOlho: [9, 13, 31], uAlvo: [-3, 5, -1], uZoom: 2.35, uFoco: 32.2, uAbre: 0.75}},
      {nome: 'meia', u: {uNivel: 2.7, uSol: -9, uNata: 0.3, uColher: 1, uOlho: [-9, 21, 25], uAlvo: [-1, 3.2, -0.6], uZoom: 2.3, uFoco: 31, uAbre: 0.7}},
      {nome: 'vazia', u: {uNivel: 1.4, uSol: -17, uNata: 0.3, uColher: 1, uOlho: [3, 33, 15], uAlvo: [0.4, 2.6, 0], uZoom: 2.5, uFoco: 32, uAbre: 0.6}}]});
    for (const n of ['cheia', 'meia', 'vazia']) ffmpeg('-i', path.join(temp, `${n}.png`), '-q:v', '2', path.join(cenas, `${n}.jpg`));
  },
  fumo: () => desenha({shader: 'fumo.glsl', passagens: 2, mosaico: 1024, cru: true, texturas: {tA: 'cheia.jpg'}, saida: path.join(cenas, 'cafe'), quadros: conta(84, (i) => ({u: {uTempo: i / 24, uZoom: 1 + 0.055 * i / 83}}))}),
  autocarro: () => vem('autocarro', 100, (t) => 118 - 19 * t + 1.05 * t * t, 40),
  chegada: () => vem('chegada', 106, (t) => 108 - 19 * t + 0.95 * t * t, 42),
  // a estrada vazia, com as nuvens a passar; no fotograma 168 o foco vai para o fundo e aparecem os faróis
  espera: () => {
    filmada(); let tempo = 0.4;
    desenha({shader: 'estrada.glsl', passagens: 28, cru: true, imagens: temp, texturas: {tA: 'larga-001.png', tB: 'larga-001.png'}, saida: path.join(cenas, 'espera'), quadros: conta(228, (i) => {
      tempo += (1 - 0.88 * suave((i - 150) / 24)) / 24 * 1.25;
      return {u: {uDist: i < 158 ? 999 : 222 - 19 * (i - 158) / 24, uLomba: [-8, 10], uForte: suave((i - 160) / 14), uMistura: 0, uLargo: 908 - 34 * i / 227, uCentro: [457 + 17 * i / 227, 352], uEspera: tempo, uDesfoque: 3.6 * (1 - suave((i - 168) / 18))}};
    })});
  },
  viagem: () => desenha({shader: 'janela.glsl', passagens: 30, exposicao: 0.82, saida: path.join(cenas, 'viagem'), quadros: conta(100, (i) => ({u: {uTempo: 2.75 + i / 24}}))}),
};
mkdirSync(cenas, {recursive: true});
for (const q of quais) { if (!receitas[q]) throw new Error(`Não conheço «${q}»: ${Object.keys(receitas).join(', ')}`); receitas[q](); }
