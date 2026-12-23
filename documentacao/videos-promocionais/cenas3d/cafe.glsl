#version 300 es
// Uma chávena de café num balcão de mármore, com a luz a ser seguida raio a raio. Unidades: centímetros.
precision highp float; precision highp int;
uniform vec2 uTam; uniform float uPassagem, uNivel, uSol, uNata, uColher;
uniform vec3 uOlho, uAlvo; uniform float uZoom, uFoco, uAbre;
out vec4 sai;
#define PI 3.14159265
uvec3 S; 
vec3 acaso3(){ S = S*1664525u+1013904223u; S.x+=S.y*S.z; S.y+=S.z*S.x; S.z+=S.x*S.y; S^=S>>16u; S.x+=S.y*S.z; S.y+=S.z*S.x; S.z+=S.x*S.y; return vec3(S)/4294967295.; }
float h3(vec3 p){ p=fract(p*.3183099+.1); p*=17.; return fract(p.x*p.y*p.z*(p.x+p.y+p.z)); }
float ru(vec3 x){ vec3 i=floor(x),f=fract(x); f=f*f*(3.-2.*f); return mix(mix(mix(h3(i),h3(i+vec3(1,0,0)),f.x),mix(h3(i+vec3(0,1,0)),h3(i+vec3(1,1,0)),f.x),f.y),mix(mix(h3(i+vec3(0,0,1)),h3(i+vec3(1,0,1)),f.x),mix(h3(i+vec3(0,1,1)),h3(i+1.),f.x),f.y),f.z); }
float fb(vec3 p){ float a=.5,s=0.; for(int i=0;i<5;i++){ s+=a*ru(p); p=p*2.03+7.1; a*=.5; } return s; }

float bez(vec2 p,vec2 A,vec2 B,vec2 C){ vec2 a=B-A,b=A-2.*B+C,c=a*2.,d=A-p; float kk=1./dot(b,b),kx=kk*dot(a,b),ky=kk*(2.*dot(a,a)+dot(d,b))/3.,kz=kk*dot(d,a),r,pp=ky-kx*kx,q=kx*(2.*kx*kx-3.*ky)+kz,h=q*q+4.*pp*pp*pp;
  if(h>=0.){ h=sqrt(h); vec2 x=(vec2(h,-h)-q)/2.,uv=sign(x)*pow(abs(x),vec2(1./3.)); float t=clamp(uv.x+uv.y-kx,0.,1.); vec2 w=d+(c+b*t)*t; r=dot(w,w); }
  else { float z=sqrt(-pp),v=acos(q/(pp*z*2.))/3.,m=cos(v),n=sin(v)*1.732050808; vec3 t=clamp(vec3(m+m,-n-m,n-m)*z-kx,0.,1.); vec2 w=d+(c+b*t.x)*t.x,y=d+(c+b*t.y)*t.y; r=min(dot(w,w),dot(y,y)); } return sqrt(r); }
float seg(vec2 p,vec2 a,vec2 b){ vec2 q=p-a,s=b-a; return length(q-s*clamp(dot(q,s)/dot(s,s),0.,1.)); }
float smin(float a,float b,float k){ float h=max(k-abs(a-b),0.)/k; return min(a,b)-h*h*k*.25; }
const vec2 W0=vec2(1.55,1.15),W1=vec2(3.05,1.35),W2=vec2(3.18,5.7);   // parede da chávena (raio, altura)
float raio(float y){ float a=W0.y-2.*W1.y+W2.y,b=2.*(W1.y-W0.y),c=W0.y-y; float t=clamp((-b+sqrt(max(b*b-4.*a*c,0.)))/(2.*a),0.,1.); return mix(mix(W0.x,W1.x,t),mix(W1.x,W2.x,t),t); }

const vec3 PN=vec3(-11.5,0,-8.5);
// materiais: 1 porcelana, 2 café, 3 metal, 4 massa, 5 creme, 6 porcelana do prato de trás
vec2 mapa(vec3 p){
  vec2 r=vec2(1e3,0); float R=length(p.xz), lim=length(p-vec3(1,2.6,0))-8.6;
  if(lim>1.){ r=vec2(lim,1); }
  else {
    vec2 q=vec2(R,p.y);
    float pires=min(bez(q,vec2(2.5,.42),vec2(4.7,.4),vec2(6.7,1.45)),seg(q,vec2(0,.42),vec2(2.5,.42)))-.17;
    pires=smin(pires,length(q-vec2(2.6,.2))-.18,.25);
    float cup=min(bez(q,W0,W1,W2)-.17,seg(q,vec2(0,1.1),vec2(1.6,1.15))-.17);
    cup=smin(cup,length((q-vec2(1.6,.82))*vec2(1,.8))-.17,.3);
    vec2 h=vec2(p.x*.94+p.z*.34,p.y); float z=-p.x*.34+p.z*.94;
    float a=min(bez(h,vec2(2.95,4.9),vec2(5.7,5.2),vec2(4.7,3.4)),bez(h,vec2(4.7,3.4),vec2(4.,2.3),vec2(2.7,2.4)));
    float asa=length(vec2(a,z*.62))-.21; cup=smin(cup,max(asa,2.75-R),.35);
    float d=min(pires,cup); r=vec2(d,1);
    float cr=raio(uNivel)-.05, cafe=max(abs(p.y-uNivel+.12)-.12,R-cr); if(cafe<r.x) r=vec2(cafe,2);
    if(uColher>.5){ vec3 c=p-vec3(.6,1.02,4.75); float an=.28; c.xz=mat2(cos(an),-sin(an),sin(an),cos(an))*c.xz; c.y-=.012*c.x*c.x+.05*c.x*.2;
      float larg=mix(.17,.33,smoothstep(0.,5.2,c.x)); vec3 e=abs(c-vec3(1.4,0,0))-vec3(3.7,.035,larg-.05); float cabo=(length(max(e,0.))+min(max(e.x,max(e.y,e.z)),0.)-.05)*.8;
      vec3 b=c-vec3(-3.3,.12,0); float el=(length(b/vec3(1.35,.5,.85))-1.)*.5; float concha=max(abs(el)-.035,b.y-.08); float s=smin(cabo,concha*.8,.18); if(s<r.x) r=vec2(s,3); }
  }
  if(uNata>0.){ vec3 n=p-PN; float l2=length(n-vec3(0,1.6,0))-7.6;
    if(l2>1.){ if(l2<r.x) r=vec2(l2,6); }
    else { vec2 q=vec2(length(n.xz),n.y); float pr=min(bez(q,vec2(3.2,.35),vec2(5.,.35),vec2(6.6,1.05)),seg(q,vec2(0,.35),vec2(3.2,.35)))-.16; if(pr<r.x) r=vec2(pr,6);
      if(uNata>.5){ float an=atan(n.z,n.x), k=smoothstep(.5,3.2,n.y); float on=.10*sin(an*9.+sin(an*4.)*1.5)*k+.05*sin(n.y*15.+an*3.)*k+.07*(ru(n*2.6)-.5);
        float borda=mix(2.35,3.55,clamp((n.y-.5)/2.7,0.,1.))+on; float massa=max(max(q.x-borda,n.y-3.25-.16*sin(an*7.)*.6-.12*ru(vec3(an*4.,1,1))),.5-n.y)*.7; float vazio=max(q.x-borda+.33,2.55-n.y); massa=max(massa,-vazio*.7); if(massa<r.x) r=vec2(massa,4);
        float cr=max(length(vec3(n.x,(n.y-1.35)*2.4,n.z))-3.3,q.x-borda+.2)*.45-.05*ru(n*1.6); if(cr<r.x) r=vec2(cr,5); }
      else { vec3 m=n-vec3(0,.52,0); vec2 g=floor(m.xz*1.1); vec3 o=vec3((g.x+.5)/1.1,0,(g.y+.5)/1.1); float hh=h3(vec3(g,3.)); float mig=(hh>.72&&length(o.xz)<3.1)?length((m-o-vec3(hh-.86,0,.2*fract(hh*37.)))*vec3(1,1.5,1))-.09-.12*fract(hh*91.):.35; if(mig<r.x) r=vec2(mig*.8,4); } } }
  return r;
}
vec3 normal(vec3 p){ vec2 e=vec2(1,-1)*.004; return normalize(e.xyy*mapa(p+e.xyy).x+e.yyx*mapa(p+e.yyx).x+e.yxy*mapa(p+e.yxy).x+e.xxx*mapa(p+e.xxx).x); }
// marcha; o balcão e o fundo são planos exatos
bool toca(vec3 o,vec3 d,vec3 c,float R){ vec3 q=c-o; float b=dot(q,d),h=dot(q,q)-b*b; return h<R*R&&(b>0.||dot(q,q)<R*R); }
float marcha(vec3 o,vec3 d,float mx,out float m){ m=0.; float t=0.; 
  if(!toca(o,d,vec3(1,2.6,0),8.7)&&!(uNata>0.&&toca(o,d,PN+vec3(0,1.6,0),7.7))) return 1e5; // quase todos os raios acabam aqui
  if(o.y>9.&&d.y<0.) t=(o.y-9.)/-d.y; 
  for(int i=0;i<150;i++){ vec3 p=o+d*t; if(p.y<-.1||(p.y>9.&&d.y>0.)||t>mx) return 1e5; vec2 r=mapa(p); if(r.x<.0025){ m=r.y; return t; } t+=r.x*.92; } return 1e5; }

const vec3 SOL=normalize(vec3(-.80,.47,-.26));
// janela grande à esquerda (plano x=-140): por onde entram o sol e o céu
float vidro(vec2 zy){ if(zy.x<-125.||zy.x>75.||zy.y<12.||zy.y>150.) return 0.; vec2 g=abs(vec2(mod(zy.x+125.,50.)-25.,mod(zy.y-12.,69.)-34.5)); return step(g.x,21.)*step(g.y,31.5); }
vec3 ceu(float y){ return mix(vec3(1.25,1.12,.95),vec3(.75,.95,1.25),clamp(y*1.6,0.,1.))*3.2; }
vec3 fundo(vec3 o,vec3 d){ // sala do café, desfocada: só tem de parecer certa em manchas
  if(d.x<0.){ float t=(-140.-o.x)/d.x; vec3 p=o+d*t; if(vidro(p.zy)>0.){ float y=p.y; vec3 rua=mix(vec3(1.5,1.3,1.05)*1.5,ceu(d.y),smoothstep(44.,50.,y+3.*sin(p.z*.05))); return rua; } if(p.z>-250.&&p.z<75.&&p.y<170.) return vec3(.10,.075,.055); }
  if(d.z<0.){ float t=(-230.-o.z)/d.z; vec3 p=o+d*t; if(p.y<190.&&p.y>-90.){ 
      vec3 c=vec3(.30,.225,.15)*(.75+.4*exp(-abs(p.x+140.)*.008));                       // azulejo creme
      vec2 a=abs(fract(p.xy/vec2(15.))-.5); c*=1.-.25*smoothstep(.46,.49,max(a.x,a.y));
      if(p.y>26.&&p.y<92.&&p.x>-60.&&p.x<150.){ c=vec3(.055,.032,.018); float pr=mod(p.y-26.,33.); if(pr<2.5) c=vec3(.16,.09,.045); else { float k=floor(p.x/9.),h=h3(vec3(k,floor((p.y-26.)/33.),2.)); float x=abs(fract(p.x/9.)-.5); if(h>.22&&pr<14.+13.*h&&x<.3-.17*smoothstep(12.,20.,pr)*step(.5,h)) c=mix(mix(vec3(.05,.10,.04),vec3(.22,.09,.02),step(.45,fract(h*7.))),vec3(.42,.36,.27),step(.8,fract(h*13.)))*(1.+3.*smoothstep(.12,.05,abs(x-.1))*step(fract(p.x/9.),.5)); } }
      if(p.y<18.&&p.x>-20.&&p.x<95.){ float br=.5+.5*sin(p.y*.55+1.); c=mix(vec3(.05),vec3(.55,.5,.44),br*br)*step(3.,mod(p.x+20.,38.)); }   // máquina cromada
      if(p.y<34.&&p.y>-70.){ vec2 g=floor(p.xy/15.); float h=h3(vec3(g,5.)); vec2 l=(fract(p.xy/15.)-.5)*15.-(vec2(fract(h*17.),fract(h*53.))-.5)*7.; if(h>.60) c+=mix(vec3(7.,3.6,1.3),vec3(5.,4.4,3.4),step(.88,h))*(h-.45)*3.*smoothstep(2.6,2.,length(l)); }   // luzes da vitrina
      for(int i=0;i<4;i++){ vec2 l=p.xy-vec2(-95.+float(i)*62.,128.-6.*float(i%2)); c+=vec3(9.,5.4,2.4)*smoothstep(7.5,6.,length(l)); }
      return c; } }
  return mix(vec3(.13,.095,.065),vec3(.20,.16,.12),smoothstep(-.2,.9,d.y)); }

void base(vec3 n,out vec3 a,out vec3 b){ a=normalize(abs(n.y)>.9?cross(n,vec3(1,0,0)):cross(n,vec3(0,1,0))); b=cross(n,a); }
vec3 cosseno(vec3 n){ vec2 u=acaso3().xy; vec3 a,b; base(n,a,b); float r=sqrt(u.x),f=2.*PI*u.y; return normalize(a*r*cos(f)+b*r*sin(f)+n*sqrt(1.-u.x)); }
vec3 marmore(vec3 p){ vec3 q=vec3(p.xz*.055,0.); vec3 w=vec3(fb(q*1.3+3.),fb(q*1.3+11.),0.); float n=fb(q*1.6+w*2.2); float v=pow(1.-abs(2.*n-1.),14.); float v2=pow(1.-abs(2.*fb(q*4.2+w*3.+5.)-1.),20.)*.5; float nu=fb(q*.9+w); vec3 c=mix(vec3(.62,.585,.54),vec3(.45,.425,.40),smoothstep(.35,.7,nu)*.7); return mix(c,vec3(.20,.185,.175),clamp(v*.75+v2*.45,0.,.85)); }

vec3 cor(vec3 o,vec3 d){
  vec3 L=vec3(0),T=vec3(1); bool esp=true;
  for(int k=0;k<6;k++){
    float m,t=marcha(o,d,400.,m); float tb=d.y<0.?-o.y/d.y:1e5; vec3 pb=o+d*tb; bool balcao=tb<t&&pb.z>-34.&&pb.z<40.&&abs(pb.x)<130.;
    if(balcao){ t=tb; m=10.; }
    if(t>9e4){ vec3 f=fundo(o,d); if(!esp&&k>0) f=min(f,vec3(4.)); L+=T*f; break; }
    vec3 p=o+d*t, n=balcao?vec3(0,1,0):normal(p); if(dot(n,d)>0.) n=-n;
    vec3 alb=vec3(.8); float f0=.04,rug=.03; bool metal=false;
    if(m==10.){ alb=k==0?marmore(p):vec3(.56,.53,.49); rug=.035+.05*fb(p*.8)+.03*ru(p*9.); f0=.045; }
    else if(m==1.||m==6.){ alb=vec3(.83,.815,.78); rug=.02; f0=.05; float R=length(p.xz);
      if(m==1.&&uNivel<4.&&p.y>uNivel&&R<raio(p.y)&&p.y<5.2){ float an=atan(p.z,p.x); float mk=smoothstep(4.62,4.5,p.y+.22*fb(vec3(an*1.5,2,2))); float an2=exp(-pow((p.y-4.45-.1*sin(an*2.))*7.,2.)); float esc=fb(vec3(an*5.,p.y*.55,1.)); float q=mk*(.16+.6*smoothstep(.45,.75,esc))*smoothstep(5.,uNivel,p.y*.75)+an2*.75*smoothstep(.3,.6,fb(vec3(an*4.,p.y*5.,3.))); q+=.8*smoothstep(uNivel+.35,uNivel,p.y+.15*esc); alb=mix(alb,vec3(.20,.085,.03),clamp(q,0.,.92)); } 
      // marca dos lábios na borda, só depois de beber
      if(m==1.&&uNivel<4.){ float an=atan(p.z,p.x)-1.9; float mk=exp(-an*an*14.)*smoothstep(4.7,5.5,p.y)*step(R,3.5); alb=mix(alb,vec3(.42,.24,.13),.55*mk*smoothstep(.35,.6,fb(p*3.))); } }
    else if(m==2.){ float R=length(p.xz)/raio(uNivel); vec2 e=p.xz; float a=.8*fb(vec3(e*.5,1.)); e+=vec2(fb(vec3(e*.7,2.)),fb(vec3(e*.7,8.)))*2.2; float cr=fb(vec3(e*1.5,3.)); float bo=ru(vec3(p.xz*9.,1.))*ru(vec3(p.xz*21.,4.));
      if(uNivel>4.) alb=mix(vec3(.23,.095,.028),vec3(.50,.27,.10),smoothstep(.32,.68,cr*.8+.25*R*R+a*.12)); else { alb=mix(vec3(.022,.009,.004),vec3(.30,.15,.06),smoothstep(.72,.98,R+.35*(cr-.5))*.8); }
      alb*=.86+.4*bo; alb=mix(alb,vec3(.16,.065,.02),smoothstep(.93,1.,R)*.5); f0=.03; rug=uNivel>4.?.12:.015; n=normalize(n+.03*vec3(ru(vec3(p.xz*2.,1.))-.5,0,ru(vec3(p.xz*2.,5.))-.5)); }
    else if(m==3.){ metal=true; alb=vec3(.78,.75,.71); rug=.07; }
    else if(m==4.){ vec3 q=p-PN; float x=fb(q*2.2); alb=mix(vec3(.62,.36,.13),vec3(.30,.12,.035),smoothstep(.35,.7,x+.18*smoothstep(2.4,3.3,q.y))); rug=.35; f0=.04; }
    else if(m==5.){ vec3 q=p-PN; float x=fb(q*vec3(1.25,1.,1.25)+4.); alb=mix(vec3(.86,.55,.13),vec3(.85,.42,.07),fb(q*3.)); alb=mix(alb,vec3(.09,.028,.01),smoothstep(.50,.62,x)); rug=.10; f0=.045; }
    vec3 x=acaso3(); float F=f0+(1.-f0)*pow(1.-max(dot(n,-d),0.),5.); 
    if(m==10.) F*=.85;
    if(metal||x.x<F){ if(metal) T*=alb; vec3 h=normalize(n+rug*(acaso3()*2.-1.)*.9); d=reflect(d,h); if(dot(d,n)<=0.) d=reflect(d,n); o=p+n*.012; esp=true;
      // brilho do sol em superfícies polidas
      float s=smoothstep(cos(.05+rug*.8),1.,dot(d,SOL)); if(s>0.){ float mm; vec3 w=o+SOL*((-140.-o.x)/SOL.x); if(vidro(w.zy+vec2(uSol,0))>0.&&marcha(o,SOL,60.,mm)>9e4) L+=T*vec3(1.,.78,.52)*s*(metal?40.:26.)/(1.+rug*60.); } }
    else { T*=alb; esp=false; vec3 s=normalize(SOL+.022*(acaso3()*2.-1.)); o=p+n*.012; float nl=dot(n,s);
      if(nl>0.){ vec3 w=o+s*((-140.-o.x)/s.x); if(vidro(w.zy+vec2(uSol,0))>0.){ float mm; if(marcha(o,s,60.,mm)>9e4) L+=T*vec3(1.,.77,.50)*7.5*nl; } }
      // céu visto pela janela: amostra direta de um ponto do vidro
      vec3 j=acaso3(); vec3 w=vec3(-140.,12.+138.*j.x,-125.+200.*j.y); vec3 v=w-o; float D=dot(v,v); v/=sqrt(D); float nv=dot(n,v); if(nv>0.&&vidro(w.zy)>0.){ float mm; if(marcha(o,v,60.,mm)>9e4) L+=T*(w.y>47.?ceu(v.y):vec3(2.2,1.9,1.55))*nv*(-v.x)*138.*200./(D*PI); }
      d=cosseno(n);
      // o que o raio difuso apanhar da janela já foi contado acima
      float mm; if(k<5){ float tj=d.x<0.?(-140.-o.x)/d.x:-1.; if(tj>0.&&vidro((o+d*tj).zy)>0.&&marcha(o,d,400.,mm)>9e4&&!(d.y<0.)) break; } }
    if(k>2){ float q=max(T.x,max(T.y,T.z)); if(acaso3().x>q) break; T/=q; }
  }
  return L;
}
void main(){
  S=uvec3(gl_FragCoord.xy,uPassagem*7919.+13.); acaso3(); acaso3();
  vec3 j=acaso3(); vec2 u=(gl_FragCoord.xy+j.xy-.5-.5*uTam)/uTam.y;
  vec3 z=normalize(uAlvo-uOlho),x=normalize(cross(z,vec3(0,1,0))),y=cross(x,z);
  vec3 d=normalize(z*uZoom+x*u.x+y*u.y); vec3 f=uOlho+d*(uFoco/dot(d,z));
  vec3 q=acaso3(); float r=sqrt(q.x)*uAbre,a=2.*PI*q.y; vec3 o=uOlho+(x*cos(a)+y*sin(a))*r; d=normalize(f-o);
  vec3 c=cor(o,d); if(any(isnan(c))||any(isinf(c))) c=vec3(0); sai=vec4(min(c,vec3(14.)),1);
}
