const fs=require('fs');
const NAVY='#0B1B2A',DEEP='#0096C7',CYAN='#00B4D8',SKY='#38BDF8',W='#FFFFFF';
const svg=(b,defs='')=>`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256">${defs?`<defs>${defs}</defs>`:''}${b}</svg>\n`;
// ---- Progresso v2: haste + anel num só traço
const d='M72 206V106A56 56 0 1 1 142.49 160.09';
const prog=(g1,g2,g3)=>svg(`<path d="${d}" fill="none" stroke="url(#g)" stroke-width="40" stroke-linecap="round" stroke-linejoin="round"/>`,
 `<linearGradient id="g" gradientUnits="userSpaceOnUse" x1="96" y1="70" x2="176" y2="176"><stop offset="0" stop-color="${g1}"/><stop offset=".5" stop-color="${g2}"/><stop offset="1" stop-color="${g3}"/></linearGradient>`);
fs.writeFileSync('progresso-color.svg',prog(NAVY,DEEP,SKY));
fs.writeFileSync('progresso-dark.svg',prog(W,CYAN,SKY));
fs.writeFileSync('progresso-black.svg',prog('#000','#000','#000'));
// ---- Painel: P em matriz de pontos 5x7 (painel LED da paragem)
const P=['XXXX.','X...X','X...X','XXXX.','X....','X....','X....'];
const pitch=30,r=11.5,x0=68,y0=38;
// ordem do "percurso": haste de baixo para cima, depois o bojo -> cor graduada
const path=[[0,6],[0,5],[0,4],[0,3],[0,2],[0,1],[0,0],[1,0],[2,0],[3,0],[4,1],[4,2],[3,3],[2,3],[1,3]];
const mix=(a,b,t)=>'#'+[0,2,4].map(i=>Math.round(parseInt(a.substr(1+i,2),16)*(1-t)+parseInt(b.substr(1+i,2),16)*t).toString(16).padStart(2,'0')).join('');
const grad=(c0,c1,c2,t)=>t<.5?mix(c0,c1,t*2):mix(c1,c2,(t-.5)*2);
const panel=(c0,c1,c2,off)=>{let s='';
 for(let row=0;row<7;row++)for(let col=0;col<5;col++){const cx=x0+col*pitch,cy=y0+row*pitch;
  const k=path.findIndex(([c,rr])=>c===col&&rr===row);
  if(k>=0)s+=`<circle cx="${cx}" cy="${cy}" r="${r}" fill="${grad(c0,c1,c2,k/(path.length-1))}"/>`;
  else if(off)s+=`<circle cx="${cx}" cy="${cy}" r="${r}" fill="${off}"/>`;}
 return svg(s);};
fs.writeFileSync('painel-color.svg',panel(NAVY,DEEP,SKY,'#E3EBF1'));
fs.writeFileSync('painel-dark.svg',panel(W,CYAN,SKY,'#16304A'));
fs.writeFileSync('painel-black.svg',panel('#000','#000','#000',null));
fs.writeFileSync('painel-nogrid.svg',panel(NAVY,DEEP,SKY,null));
