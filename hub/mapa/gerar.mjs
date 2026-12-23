// Faz o mapa do PrimeTech Hub (hub/PrimeTechHub/mapa-dados/mapa.bin), que vai dentro do .exe.
//   node gerar.mjs            usa o que já está em cache/ e descarrega o que faltar
// Dados: © contribuidores do OpenStreetMap (ODbL), pelo Overpass; percursos das linhas pelo OSRM sobre os mesmos dados.
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import {fileURLToPath} from 'node:url';

const aqui = path.dirname(fileURLToPath(import.meta.url));
const cache = path.join(aqui, 'cache');
const saida = path.join(aqui, '..', 'PrimeTechHub', 'mapa-dados', 'mapa.bin');
const rotasDaApp = path.join(aqui, '..', '..', 'app', 'BussTrack', 'Resources', 'Raw', 'rotas_ribatejana.json');
const aguaDosVideos = path.join(aqui, '..', 'videos', 'src', 'agua.json');
fs.mkdirSync(cache, {recursive: true});

const dorme = (ms) => new Promise((r) => setTimeout(r, ms));
const quem = {'User-Agent': 'mapa-offline/1.0'};
const app = JSON.parse(fs.readFileSync(rotasDaApp, 'utf8')).routes;
app.sort((a, b) => (a.number === '901' ? -1 : b.number === '901' ? 1 : a.number.localeCompare(b.number)));

// ---------- Descarregar ----------

const paragens901 = app[0].stops.map((s) => [s.latitude, s.longitude]);
const aVolta = (raio, tipo) => paragens901.map(([a, o]) => `${tipo}(around:${raio},${a},${o});`).join('');
const regiao = '38.70,-9.22,39.27,-8.48';
const pedidos = {
  casas: `(${aVolta(850, 'way["building"]')})`,
  ruas: `(${aVolta(1500, 'way["highway"~"^(motorway|trunk|primary|secondary|tertiary|unclassified|residential|living_street|motorway_link|trunk_link|primary_link|secondary_link)$"]')})`,
  estradas: `way["highway"~"^(motorway|trunk|primary|secondary)$"](${regiao})`,
  agua: `(way["natural"="water"](if:length()>1500)(${regiao});relation["natural"="water"]["water"~"river|lagoon|reservoir|lake"](${regiao});way["waterway"~"river|canal"](${regiao});)`,
  verde: `(way["landuse"~"^(forest|residential|industrial)$"](if:length()>1200)(${regiao});way["natural"="wood"](if:length()>1200)(${regiao});)`,
};
for (const [nome, q] of Object.entries(pedidos)) {
  const f = path.join(cache, nome + '.json');
  for (let espera = 15000; !fs.existsSync(f); espera = Math.min(espera * 2, 240000)) {
    const corpo = 'data=' + encodeURIComponent(`[out:json][timeout:60];${q};out geom qt;`);
    const r = await fetch('https://overpass-api.de/api/interpreter', {method: 'POST', body: corpo, headers: {...quem, 'Content-Type': 'application/x-www-form-urlencoded'}}).catch(() => null);
    const t = r?.ok ? await r.text() : '';
    if (t.startsWith('{')) fs.writeFileSync(f, t);
    else { console.log(`${nome}: servidor ocupado, nova tentativa daqui a ${espera / 1000} s`); await dorme(espera); }
  }
}
const fRotas = path.join(cache, 'rotas.json');
if (!fs.existsSync(fRotas)) {
  const rotas = [];
  for (const r of app) {
    const c = r.stops.map((s) => `${s.longitude},${s.latitude}`).join(';');
    const j = await (await fetch(`https://router.project-osrm.org/route/v1/driving/${c}?overview=full&geometries=geojson`, {headers: quem})).json();
    if (j.code !== 'Ok') throw new Error(`OSRM: ${r.number} ${j.code}`);
    rotas.push({numero: r.number, percurso: j.routes[0].geometry.coordinates});
    await dorme(1200);
  }
  fs.writeFileSync(fRotas, JSON.stringify(rotas));
}

// ---------- De graus para metros ----------

const LAT0 = 38.95, LON0 = -8.85, KY = 111132, KX = 111320 * Math.cos((LAT0 * Math.PI) / 180);
const m = (lon, lat) => [(lon - LON0) * KX, (lat - LAT0) * KY];
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);
const area = (p) => p.reduce((s, a, i) => { const b = p[(i + 1) % p.length]; return s + a[0] * b[1] - b[0] * a[1]; }, 0) / 2;

/** Tira os pontos que não mudam a forma mais do que `tol` metros (Douglas-Peucker). */
function simplificar(p, tol) {
  if (p.length < 3) return p;
  const fica = new Uint8Array(p.length);
  fica[0] = fica[p.length - 1] = 1;
  const pilha = [[0, p.length - 1]];
  while (pilha.length) {
    const [a, b] = pilha.pop();
    const [ax, ay] = p[a], dx = p[b][0] - ax, dy = p[b][1] - ay, l2 = dx * dx + dy * dy;
    let pior = tol, qual = -1;
    for (let i = a + 1; i < b; i++) {
      const t = l2 ? Math.max(0, Math.min(1, ((p[i][0] - ax) * dx + (p[i][1] - ay) * dy) / l2)) : 0;
      const d = Math.hypot(p[i][0] - ax - t * dx, p[i][1] - ay - t * dy);
      if (d > pior) { pior = d; qual = i; }
    }
    if (qual > 0) { fica[qual] = 1; pilha.push([a, qual], [qual, b]); }
  }
  return p.filter((_, i) => fica[i]);
}

/** Um polígono fechado, sempre no sentido contrário ao dos ponteiros do relógio e sem repetir o primeiro ponto. */
function anel(p, tol) {
  let q = p.slice();
  if (q.length > 1 && dist(q[0], q[q.length - 1]) < 0.5) q.pop();
  if (q.length > 8) {
    // Corta-se em dois no ponto mais afastado, para a simplificação não comer uma ponta.
    let k = 0, longe = 0;
    q.forEach((a, i) => { const d = dist(a, q[0]); if (d > longe) { longe = d; k = i; } });
    q = [...simplificar(q.slice(0, k + 1), tol).slice(0, -1), ...simplificar([...q.slice(k), q[0]], tol).slice(0, -1)];
  }
  return area(q) < 0 ? q.reverse() : q;
}

const ler = (n) => JSON.parse(fs.readFileSync(path.join(cache, n + '.json'), 'utf8')).elements;
const pontos = (g) => g.filter(Boolean).map((q) => m(q.lon, q.lat));

// ---------- Linhas e paragens ----------

const percursos = JSON.parse(fs.readFileSync(fRotas, 'utf8'));
const rotas = app.map((a) => {
  const r = percursos.find((x) => x.numero === a.number);
  const p = simplificar(r.percurso.map(([o, l]) => m(o, l)), 2.5).map((q) => q.map(Math.round));
  const ate = [0];
  for (let i = 1; i < p.length; i++) ate[i] = ate[i - 1] + dist(p[i], p[i - 1]);
  // Cada paragem fica no sítio da estrada mais perto dela, sempre depois da anterior.
  let desde = 0;
  const paragens = a.stops.map((s, n) => {
    const q = m(s.longitude, s.latitude);
    let melhor = Infinity, onde = null;
    for (let i = desde + 1; i < p.length; i++) {
      const dx = p[i][0] - p[i - 1][0], dy = p[i][1] - p[i - 1][1], l2 = dx * dx + dy * dy || 1;
      const t = Math.max(0, Math.min(1, ((q[0] - p[i - 1][0]) * dx + (q[1] - p[i - 1][1]) * dy) / l2));
      const x = p[i - 1][0] + t * dx, y = p[i - 1][1] + t * dy, d = Math.hypot(q[0] - x, q[1] - y);
      if (d < melhor - 1) { melhor = d; onde = {x, y, metros: ate[i - 1] + t * Math.sqrt(l2), i: i - 1}; }
      // Já se afastou muito da melhor: a seguir só pode ser a estrada a passar cá outra vez.
      if (melhor < 120 && ate[i] - onde.metros > 1500) break;
    }
    if (n === a.stops.length - 1 && melhor > 200) onde = {x: p.at(-1)[0], y: p.at(-1)[1], metros: ate.at(-1), i: p.length - 2};
    desde = onde.i;
    if (melhor > 250) console.log(`  aviso: ${r.numero} ${s.name} a ${Math.round(melhor)} m da estrada`);
    return {nome: s.name, ...onde};
  });
  return {numero: r.numero, nome: a.name, cor: parseInt(a.color.slice(1), 16), paragens, percurso: p};
});

// ---------- Chão ----------

const terras = rotas[0].paragens;
const pertoDe = (p, raio) => terras.some((t) => Math.hypot(p[0] - t.x, p[1] - t.y) < raio);
const larguras = {motorway: 22, trunk: 18, primary: 14, secondary: 11, tertiary: 9};
const linha = (w, tol, larg) => ({medida: larg, p: simplificar(pontos(w.geometry), tol)});

const estradas = ler('estradas').map((w) => linha(w, 14, larguras[w.tags.highway]));
const ruas = ler('ruas').filter((w) => !/^(motorway|trunk|primary|secondary)$/.test(w.tags.highway))
  .map((w) => linha(w, 2, larguras[w.tags.highway] ?? (/_link$/.test(w.tags.highway) ? 8 : 6.5)));

const casas = ler('casas').filter((w) => w.geometry?.length > 3).map((w) => {
  const p = anel(pontos(w.geometry), 0.8), a = area(p), t = w.tags;
  const alto = parseFloat(t.height) || (parseFloat(t['building:levels']) || 0) * 3.1;
  // Sem altura no mapa, uma estimativa pelo tamanho: anexos baixos, casas de um ou dois pisos, prédios e pavilhões.
  const estimada = a < 45 ? 3 : a < 220 ? 5 + (w.id % 5) * 0.7 : a < 900 ? 8 + (w.id % 7) : 9;
  return {medida: Math.min(60, alto || estimada), p, a};
}).filter((c) => c.a > 28 && c.p.length >= 3);

const verdes = ler('verde').filter((w) => w.geometry?.length > 3).map((w) => {
  const p = anel(pontos(w.geometry), 18);
  return {tipo: w.tags.landuse ?? 'forest', medida: 0, p, a: area(p)};
}).filter((v) => v.p.length >= 3 && (v.a > 120000 || pertoDe(v.p[0], 3500)));

const agua = JSON.parse(fs.readFileSync(aguaDosVideos, 'utf8'));
const deLista = (p, tol) => anel(p.map(([o, l]) => m(o, l)), tol);
const poligonosAgua = [{medida: 0, p: deLista(agua.estuario, 15)}], ilhas = agua.ilhas.map((i) => ({medida: 0, p: deLista(i, 15)})), rios = [];
for (const e of ler('agua')) {
  if (e.type === 'way' && e.tags.waterway) { rios.push({medida: e.tags.waterway === 'canal' ? 14 : 22, p: simplificar(pontos(e.geometry), 12)}); continue; }
  // Numa relação, os troços do contorno vêm soltos: juntam-se pelas pontas.
  const juntar = (papel) => {
    const soltos = e.members.filter((x) => x.geometry && (x.role || 'outer') === papel).map((x) => pontos(x.geometry)), aneis = [];
    while (soltos.length) {
      let a = soltos.pop();
      for (let i = 0; i < soltos.length && dist(a[0], a.at(-1)) > 1;) {
        const b = soltos[i];
        if (dist(a.at(-1), b[0]) < 1) { a = a.concat(b.slice(1)); soltos.splice(i, 1); i = 0; }
        else if (dist(a.at(-1), b.at(-1)) < 1) { a = a.concat(b.slice().reverse().slice(1)); soltos.splice(i, 1); i = 0; }
        else i++;
      }
      if (dist(a[0], a.at(-1)) < 1) aneis.push(a);
    }
    return aneis;
  };
  const fora = e.type === 'way' ? [pontos(e.geometry)] : juntar('outer'), dentro = e.type === 'way' ? [] : juntar('inner');
  for (const a of fora) { const p = anel(a, 10); if (p.length >= 3 && area(p) > 20000) poligonosAgua.push({medida: 0, p}); }
  for (const a of dentro) { const p = anel(a, 10); if (p.length >= 3 && area(p) > 20000) ilhas.push({medida: 0, p}); }
}

// ---------- Escrever ----------

const bytes = [];
const num = (n) => { n = Math.round(n); if (n < 0) throw new Error('negativo'); do { bytes.push((n & 127) | (n > 127 ? 128 : 0)); n = Math.floor(n / 128); } while (n > 0); };
const sinal = (n) => { n = Math.round(n); num(n < 0 ? -n * 2 - 1 : n * 2); };
const texto = (t) => { const b = Buffer.from(t, 'utf8'); num(b.length); bytes.push(...b); };
const forma = ({medida, p}) => {
  num(medida * 10);
  const q = p.map((a) => a.map(Math.round)).filter((a, i, t) => !i || a[0] !== t[i - 1][0] || a[1] !== t[i - 1][1]);
  num(q.length);
  let x = 0, y = 0;
  for (const a of q) { sinal(a[0] - x); sinal(a[1] - y); [x, y] = a; }
};
const formas = (l, minimo) => { const u = l.filter((f) => f.p.length >= minimo); num(u.length); u.forEach(forma); return u.length; };

num(1);
num(rotas.length);
for (const r of rotas) {
  texto(r.numero); texto(r.nome); num(r.cor); num(r.paragens.length);
  for (const s of r.paragens) { texto(s.nome); sinal(s.x); sinal(s.y); num(s.metros); }
  forma({medida: 0, p: r.percurso});
}
const conta = {
  agua: formas(poligonosAgua, 3), ilhas: formas(ilhas, 3), rios: formas(rios, 2),
  verde: formas(verdes.filter((v) => v.tipo === 'forest'), 3), urbano: formas(verdes.filter((v) => v.tipo !== 'forest'), 3),
  estradas: formas(estradas, 2), ruas: formas(ruas, 2), casas: formas(casas, 3),
};
const final = zlib.deflateRawSync(Buffer.from(bytes), {level: 9});
fs.mkdirSync(path.dirname(saida), {recursive: true});
fs.writeFileSync(saida, final);
console.log(conta, `${(bytes.length / 1024).toFixed(0)} KB → ${(final.length / 1024).toFixed(0)} KB`);
for (const s of rotas[0].paragens) console.log(`  ${(s.metros / 1000).toFixed(1).padStart(5)} km  ${s.nome}  casas a 600 m: ${casas.filter((c) => Math.hypot(c.p[0][0] - s.x, c.p[0][1] - s.y) < 600).length}`);
