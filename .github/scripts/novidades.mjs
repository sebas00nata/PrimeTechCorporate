// Gera a secção "Novidades" do README a partir dos últimos commits do main.
// Corre no GitHub Actions (.github/workflows/novidades-readme.yml) a cada push,
// e também à mão: node .github/scripts/novidades.mjs
import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const QUANTOS = 10;
const README = 'README.md';

// Pela ordem em que aparecem na tabela quando um commit mexe em várias áreas.
const AREAS = [
  ['app/', 'App'],
  ['busstrack/', 'Site BussTrack'],
  ['site-empresa/', 'Site da empresa'],
  ['base-dados/', 'Base de dados'],
  ['hub/', 'PrimeTech Hub'],
  ['documentacao/', 'Documentação'],
  ['apresentacao/', 'Documentação'], // pasta antiga, antes de ir para documentacao/
];

export function areaDosFicheiros(ficheiros) {
  const areas = [...new Set(AREAS.filter(([pasta]) => ficheiros.some(f => f.startsWith(pasta))).map(([, nome]) => nome))];
  if (areas.length > 2) return 'Vários';
  return areas.length ? areas.join(', ') : 'Repositório';
}

// Junções e commits do robô não são novidades para quem lê o README.
export function escolherCommits(commits, quantos) {
  return commits
    .filter(c => c.pais < 2)
    .filter(c => !c.autor.endsWith('[bot]'))
    .filter(c => !/^(Junta ao main|Junta o main|Merge)\b/.test(c.assunto))
    .slice(0, quantos);
}

const dataPortuguesa = iso => iso.split('-').reverse().join('/');
const escapar = texto => texto.replace(/\|/g, '\\|');

export function tabelaNovidades(commits, urlRepo) {
  const linhas = commits.map(c =>
    `| ${dataPortuguesa(c.data)} | ${c.area} | [${escapar(c.assunto)}](${urlRepo}/commit/${c.hash}) |`);
  return ['| Data | Área | Mudança |', '|---|---|---|', ...linhas].join('\n');
}

export function substituirSecao(texto, nome, conteudo) {
  const re = new RegExp(`(<!-- ${nome}:inicio -->)[\\s\\S]*?(<!-- ${nome}:fim -->)`);
  if (!re.test(texto)) throw new Error(`O README não tem os marcadores <!-- ${nome}:inicio --> e <!-- ${nome}:fim -->`);
  const nl = texto.includes('\r\n') ? '\r\n' : '\n';
  return texto.replace(re, (_, ini, fim) => `${ini}${nl}${conteudo.replace(/\r?\n/g, nl)}${nl}${fim}`);
}

function lerCommits() {
  const SEP = '\x1f', FIM = '\x1e';
  const saida = execFileSync('git', ['log', '-n', '200', `--format=${FIM}%H${SEP}%an${SEP}%as${SEP}%P${SEP}%s`, '--name-only'],
    { encoding: 'utf8', maxBuffer: 32 * 1024 * 1024 });
  return saida.split(FIM).filter(Boolean).map(bloco => {
    const [cabecalho, ...resto] = bloco.split('\n');
    const [hash, autor, data, pais, assunto] = cabecalho.split(SEP);
    const ficheiros = resto.map(l => l.trim()).filter(Boolean);
    return { hash, autor, data, pais: pais.split(' ').filter(Boolean).length, assunto, ficheiros };
  });
}

function principal() {
  const urlRepo = process.env.GITHUB_REPOSITORY
    ? `${process.env.GITHUB_SERVER_URL || 'https://github.com'}/${process.env.GITHUB_REPOSITORY}`
    : 'https://github.com/sebas00nata/PrimeTechCorporate';
  const commits = escolherCommits(lerCommits(), QUANTOS).map(c => ({ ...c, area: areaDosFicheiros(c.ficheiros) }));
  const antes = readFileSync(README, 'utf8');
  const depois = substituirSecao(antes, 'novidades', tabelaNovidades(commits, urlRepo));
  if (depois !== antes) writeFileSync(README, depois);
  console.log(depois !== antes ? 'README atualizado.' : 'README já estava em dia.');
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) principal();
