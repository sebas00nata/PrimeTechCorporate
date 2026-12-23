#version 300 es
// A estrada da cena filmada: vazia, com as nuvens a passar, ou com um autocarro a chegar.
// O plano sai virado ao espelho: assim o autocarro vem do lado da paragem.
precision highp float;
uniform vec2 uTam; uniform float uPassagem, uDist, uMistura, uLargo, uEspera, uDesfoque; uniform vec2 uCentro; uniform sampler2D tA, tB; out vec4 sai;
const vec2 F=vec2(1344,768); const float f=1100.; uniform vec2 uLomba; /* desvio da lomba em relação ao fim da cena, em pontos */ uniform float uForte; /* 0 = ainda não se vê, 1 = vê-se todo */ const float H=1.55, LADO=4.0;
float h1(vec3 p){ p=fract(p*.1031); p+=dot(p,p.zyx+31.32); return fract((p.x+p.y)*p.z); }
float cx(vec3 p,vec3 b,float r){ vec3 q=abs(p)-b+r; return length(max(q,0.))+min(max(q.x,max(q.y,q.z)),0.)-r; }
// autocarro: frente em z=0, 12 m para trás; x para a direita da imagem, y para cima
float casco(vec3 p){ float inc=max(p.y-1.2,0.)*.07; return min(cx(p-vec3(0,1.72,6.+inc*.5),vec3(1.25,1.38,6.-inc*.5),.16),cx(p-vec3(0,3.12,7.),vec3(.85,.14,2.6),.1)); }
float rodas(vec3 p){ float r=1e3; for(int i=0;i<2;i++){ vec3 q=p-vec3(0,.48,i==0?2.6:8.9); r=min(r,max(length(q.yz)-.48,abs(q.x)-1.2)); } return r; }
float espelhos(vec3 p){ p.x=abs(p.x); return min(cx(p-vec3(1.47,2.25,-.12),vec3(.1,.24,.07),.04),cx(p-vec3(1.33,2.6,-.02),vec3(.17,.03,.03),.02)); }
vec4 carro(vec2 px,vec2 semente){ // cor e opacidade
  vec3 o=vec3(0,H,0),d=normalize(vec3((px.x-680.-uLomba.x)/f,-(px.y-(354.+uLomba.y))/f,1.)), c=vec3(-LADO,0,uDist); o-=c; float t=max(uDist-6.,0.);
  for(int i=0;i<90;i++){ vec3 p=o+d*t; float a=min(min(casco(p),rodas(p)),espelhos(p)); if(a<.008){
      vec3 q=p; vec2 e=vec2(.01,0); vec3 n=normalize(vec3(casco(q+e.xyy)-casco(q-e.xyy),casco(q+e.yxy)-casco(q-e.yxy),casco(q+e.yyx)-casco(q-e.yyx)));
      vec3 k=vec3(.44,.50,.53); k*=.82+.18*clamp(n.y+.6,0.,1.); k=mix(k,vec3(.62,.60,.54),clamp(n.y,0.,1.)*.8);     // branco à sombra, como a parede da casa
      k=mix(k,vec3(1.25,.98,.62),smoothstep(.35,.95,-n.x)*.95);                                                          // sol rasante na aresta
      if(rodas(p)<casco(p)) k=vec3(.05,.052,.055); if(espelhos(p)<casco(p)) k=vec3(.07);
      if(n.z<-.4){ vec2 a=vec2(abs(q.x),q.y);
        if(a.y>1.22&&a.y<2.62&&a.x<1.13){ float s=(a.y-1.22)/1.4; k=mix(vec3(.030,.036,.042),vec3(.30,.36,.40),smoothstep(.45,1.,s+.10*sin(q.x*3.+1.))*.75); if(abs(q.x)<.018) k*=.5; if(s<.16) k=vec3(.06); k+=.05*smoothstep(.3,.0,abs(q.x-.45-.2*s)); }  // para-brisas com o céu refletido
        else if(a.y>=2.66&&a.y<2.96&&a.x<.95) k=vec3(.035,.037,.04);                                                    // painel de destino, apagado
        else if(a.y<.52) k=mix(k,vec3(.10,.11,.115),.8);
        if(abs(a.y-.78)<.13&&abs(a.x-.93)<.2) k=vec3(3.4,3.1,2.5); }
      if(abs(n.x)>.6&&q.y>1.45&&q.y<2.55&&q.z>.5&&q.z<11.6){ k=vec3(.10,.12,.13)+.10*(q.y-1.45); if(fract(q.z/1.7)<.05) k=vec3(.05); }
      if(q.y<.40) k*=.55; return vec4(k,1); } t+=a*.9; if(t>uDist+30.) break; }
  return vec4(0); }
float ru(vec2 x){ vec2 i=floor(x),q=fract(x); q=q*q*(3.-2.*q); return mix(mix(h1(vec3(i,1.)),h1(vec3(i+vec2(1,0),1.)),q.x),mix(h1(vec3(i+vec2(0,1),1.)),h1(vec3(i+1.,1.)),q.x),q.y); }
float fb(vec2 p){ float a=.5,s=0.; for(int i=0;i<5;i++){ s+=a*ru(p); p=mat2(1.6,1.2,-1.2,1.6)*p+3.7; a*=.5; } return s; }
// minutos a passar: nuvens altas no céu e a sombra delas no chão (uEspera em segundos de filme; 0 = nada)
vec3 passa(vec3 c,vec2 px){
  float y=px.y-353.; float claro=dot(c,vec3(.3,.6,.1));
  if(px.x>782.&&px.y>222.){ px.x=840.; y=206.; }                  // o abrigo está todo à mesma distância: escurece por igual
  if(y<0.){ float ceu=smoothstep(.50,.62,claro)*smoothstep(0.,-14.,y); vec2 q=vec2((px.x-680.)/(26.-y),190./(26.-y)); vec2 w=q*vec2(1.25,2.1)+vec2(uEspera*.12,uEspera*.34);
    float n=fb(w+.8*fb(w*1.7+uEspera*.05)); float d=smoothstep(.40,.74,n); vec3 nu=mix(vec3(.93,.87,.78),vec3(.66,.66,.68),smoothstep(.55,.9,n)); return mix(c,nu,d*.72*ceu*smoothstep(-4.,-70.,y)); }
  float z=f*H/(y+1.),x=(px.x-680.)*z/f; float n=fb(vec2(x*.020,z*.011)+vec2(uEspera*.50,uEspera*.28)); float s=smoothstep(.44,.62,n); return c*mix(vec3(1),mix(vec3(1.05,1.04,1.02),vec3(.50,.56,.64),s*.85),smoothstep(8.,34.,y)); }
void main(){
  vec2 r=vec2(h1(vec3(gl_FragCoord.xy,uPassagem)),h1(vec3(gl_FragCoord.yx,uPassagem+77.)));
  vec2 u=gl_FragCoord.xy/uTam; u.x=1.-u.x; float alto=uLargo*uTam.y/uTam.x;
  vec2 px=uCentro+(u-.5)*vec2(uLargo,-alto);                      // posição na imagem original (y para baixo)
  px+=(r-.5)*uLargo/uTam.x;
  { float a=6.2831*h1(vec3(gl_FragCoord.xy+31.,uPassagem+5.)),b=sqrt(h1(vec3(gl_FragCoord.yx+17.,uPassagem+9.))); px+=uDesfoque*b*vec2(cos(a),sin(a)); }   // fora de foco: disco da lente
  vec2 uv=vec2(px.x,F.y-px.y)/F; vec3 c=mix(texture(tA,uv).rgb,texture(tB,uv).rgb,uMistura), v=vec3(0); vec2 e=vec2(1.3)/F;
  for(int i=0;i<4;i++){ vec2 g=uv+e*vec2(i<2?1:-1,i%2==0?1:-1); v+=mix(texture(tA,g).rgb,texture(tB,g).rgb,uMistura)*.25; } c+=(c-v)*.45;
  float placa=smoothstep(.20,.36,dot(c,vec3(.3,.6,.1)));          // a placa escura está à frente do autocarro
  if(uEspera>0.) c=passa(c,px);
  c=pow(max(c,0.),vec3(2.2)); if(uDist>900.){ sai=vec4(pow(c,vec3(1./2.2)),1); return; }
  float esc=f/uDist; vec2 pe=vec2(680.+uLomba.x-LADO*esc,(354.+uLomba.y)+H*esc);
  float estrada=smoothstep(358.5,361.,px.y-uLomba.y);                      // antes da lomba não se vê o chão
  vec2 so=(px-pe-vec2(.9,.10)*esc)/(vec2(2.0,.24)*esc); c*=1.-uForte*.62*exp(-dot(so,so)*1.4)*estrada;
  so=(px-pe-vec2(0,-.02)*esc)/(vec2(1.25,.10)*esc); c*=1.-uForte*.6*exp(-dot(so,so)*1.6)*estrada;
  float g1=sqrt(-2.*log(max(r.x,1e-4)))*.62,g2=6.2831*r.y; vec4 k=carro(px+vec2(cos(g2),sin(g2))*g1,r);         // tão suave como o resto da filmagem
  if(px.y>361.5+0.*esc||px.y<361.5){ vec3 neb=pow(vec3(.80,.74,.62),vec3(2.2)); k.rgb=mix(pow(k.rgb,vec3(2.2)),neb,clamp(uDist/520.,0.,.4)); c=mix(c,k.rgb,k.a*uForte*(uDist>120.?placa:1.)); }
  for(int i=0;i<2;i++){ vec2 l=pe+vec2(i==0?-.93:.93,-.78)*esc-px; float a=dot(l,l)/(esc*esc); c+=uForte*vec3(1.,.86,.62)*(.75*exp(-a*7.)+.16*exp(-a*.8)*mix(.22,1.,smoothstep(50.,110.,uDist))+.03*exp(-sqrt(a)*.9)*mix(.4,1.,smoothstep(50.,110.,uDist))); }
  vec2 rf=(px-pe-vec2(0,.55)*esc)/(vec2(1.3,.6)*esc); c+=uForte*vec3(1.,.8,.5)*.05*exp(-dot(rf,rf))*estrada;
  sai=vec4(pow(c,vec3(1./2.2)),1);
}
