// Desenha imagens realistas na placa gráfica (Chrome sem janela) e guarda-as em PNG ou JPEG.
// Uso: node cenas3d/oficina.mjs <pedido.json>
//   pedido: {shader, largura, altura, passagens, mosaico, saida, quadros:[{nome, u:{...}}], imagens: pasta, texturas:{nome: ficheiro}, formato}
import {spawn} from 'node:child_process';
import {existsSync, mkdirSync, readFileSync, writeFileSync} from 'node:fs';
import {createServer} from 'node:http';
import {tmpdir} from 'node:os';
import path from 'node:path';

const aqui = path.dirname(process.argv[1]);
const pedido = JSON.parse(readFileSync(process.argv[2], 'utf8'));
pedido.fonte = readFileSync(path.join(aqui, pedido.shader), 'utf8');
mkdirSync(pedido.saida, {recursive: true});
const chrome = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(existsSync);
const t0 = Date.now();
let filho, porta;
const acaba = (codigo) => { filho?.kill(); servidor.close(); setTimeout(() => process.exit(codigo), 300); };
const servidor = createServer((q, r) => {
  const u = new URL(q.url, 'http://x');
  if (q.method === 'POST') {
    const partes = []; q.on('data', (d) => partes.push(d)).on('end', () => {
      r.end('ok'); const b = Buffer.concat(partes);
      if (u.pathname === '/imagem') writeFileSync(path.join(pedido.saida, u.searchParams.get('n')), b);
      if (u.pathname === '/diz') console.log(`${((Date.now() - t0) / 1000).toFixed(0)}s`, b.toString().slice(0, 3000));
      if (u.pathname === '/fim') acaba(0);
      if (u.pathname === '/erro') { console.error('ERRO', b.toString().slice(0, 4000)); acaba(1); }
    });
    return;
  }
  if (u.pathname === '/pedido') { r.setHeader('content-type', 'application/json'); r.end(JSON.stringify(pedido)); return; }
  if (u.pathname.startsWith('/tex/')) { r.end(readFileSync(path.join(pedido.imagens, path.normalize(decodeURIComponent(u.pathname.slice(5))).replace(/^(\.\.[\\/])+/, '')))); return; }
  r.setHeader('content-type', 'text/html'); r.end(readFileSync(path.join(aqui, 'oficina.html')));
});
servidor.listen(0, '127.0.0.1', () => {
  porta = servidor.address().port;
  filho = spawn(chrome, ['--headless=new', '--use-angle=d3d11', '--enable-gpu', '--ignore-gpu-blocklist', '--no-first-run', '--disable-extensions', `--user-data-dir=${path.join(tmpdir(), `oficina-${pedido.shader}`)}`, `http://127.0.0.1:${porta}/`], {stdio: 'ignore'});
});
