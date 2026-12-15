const fs=require('fs');
const NAVY='#0B1B2A',DEEP='#0096C7',CYAN='#00B4D8',SKY='#38BDF8',W='#FFFFFF';
const svg=(b,defs='')=>`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256">${defs?`<defs>${defs}</defs>`:''}${b}</svg>\n`;
// ---- Y: Linhas (três rotas paralelas)
const L=[ 'M40 224V98A66 66 0 0 1 106 32H134A82 82 0 0 1 134 196H124',
          'M66 224V98A40 40 0 0 1 106 58H134A56 56 0 0 1 134 170H124',
          'M92 224V98A14 14 0 0 1 106 84H134A30 30 0 0 1 134 144H124'];
const ends=[[124,196],[124,170],[124,144]];
const lin=(cols,dot)=>svg(L.map((d,i)=>`<path d="${d}" fill="none" stroke="${cols[i]}" stroke-width="18" stroke-linecap="round"/>`).join('')+
  (dot?ends.map(([x,y])=>`<circle cx="${x}" cy="${y}" r="4" fill="${dot}"/>`).join(''):''));
fs.writeFileSync('linhas-color.svg',lin([NAVY,DEEP,SKY],W));
fs.writeFileSync('linhas-dark.svg',lin([W,CYAN,SKY],NAVY));
fs.writeFileSync('linhas-black.svg',lin(['#000','#000','#000'],W));
// ---- X: Progresso (bojo = anel de progresso)
const arc='M72 106A56 56 0 1 1 142.49 160.09';
const prog=(stem,g1,g2,g3)=>svg(`<rect x="52" y="50" width="40" height="176" rx="20" fill="${stem}"/><path d="${arc}" fill="none" stroke="url(#g)" stroke-width="40" stroke-linecap="round"/>`,
 `<linearGradient id="g" gradientUnits="userSpaceOnUse" x1="70" y1="70" x2="190" y2="170"><stop offset="0" stop-color="${g1}"/><stop offset=".55" stop-color="${g2}"/><stop offset="1" stop-color="${g3}"/></linearGradient>`);
fs.writeFileSync('progresso-color.svg',prog(NAVY,NAVY,DEEP,SKY));
fs.writeFileSync('progresso-dark.svg',prog(W,W,CYAN,SKY));
fs.writeFileSync('progresso-black.svg',prog('#000','#000','#000','#000'));
// ---- Z: Encontro (haste + círculo que se cruzam)
const circ='M210 104A72 72 0 1 1 66 104A72 72 0 1 1 210 104Z M164 104A26 26 0 1 0 112 104A26 26 0 1 0 164 104Z';
const enc=(stem,c,ov)=>svg(`<rect x="46" y="32" width="52" height="192" rx="26" fill="${stem}"/><path d="${circ}" fill="${c}" fill-rule="evenodd"/><path d="M98 68V140H66V68Z" fill="${ov}" clip-path="url(#k)"/>`,
 `<clipPath id="k"><path d="${circ}" clip-rule="evenodd"/></clipPath>`);
fs.writeFileSync('encontro-color.svg',enc(NAVY,CYAN,'#05668D'));
fs.writeFileSync('encontro-dark.svg',enc(W,CYAN,SKY));
fs.writeFileSync('encontro-black.svg',enc('#000','#000','#000'));
