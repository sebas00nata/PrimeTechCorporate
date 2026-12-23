#version 300 es
// A lezíria vista da janela do autocarro, contra o sol baixo de dezembro.
precision highp float;
uniform vec2 uTam; uniform float uPassagem, uTempo; out vec4 sai;
float h1(vec2 p){ vec3 q=fract(vec3(p.xyx)*.1031); q+=dot(q,q.yzx+33.33); return fract((q.x+q.y)*q.z); }
float ru(vec2 x){ vec2 i=floor(x),f=fract(x); f=f*f*(3.-2.*f); return mix(mix(h1(i),h1(i+vec2(1,0)),f.x),mix(h1(i+vec2(0,1)),h1(i+1.),f.x),f.y); }
float fb(vec2 p){ float a=.5,s=0.; for(int i=0;i<6;i++){ s+=a*ru(p); p=mat2(1.6,1.2,-1.2,1.6)*p+5.3; a*=.5; } return s; }
const float V=19.; // metros por segundo
vec3 ceu(vec2 d){ float y=max(d.y,0.); vec3 c=mix(vec3(.80,.58,.36),vec3(.30,.40,.52),smoothstep(0.,.36,y)); c+=vec3(1.5,.92,.42)*exp(-length((d-vec2(-.62,.05))*vec2(1.,1.5))*3.6);
  float n=fb(vec2(d.x*1.1+uTempo*.002,d.y*5.)*1.6+2.); c=mix(c,vec3(.98,.84,.68),.55*smoothstep(.45,.75,n)*smoothstep(.02,.16,y)); return c; }
vec3 nevoa(vec3 c,float z,vec2 d){ return mix(c,ceu(vec2(d.x,.015))*.8,1.-exp(-z/1100.)); }
// fila de árvores a z metros: altura ao longo de x
vec4 arvores(vec2 d,float z,float x0,float alt,float cheio,float s){ float X=x0+d.x*z,Y=2.3+d.y*z; if(Y>alt*1.6) return vec4(0); float px=z/uTam.y*1.2;
  float o=0.; vec3 k=vec3(0); for(int i=-1;i<=1;i++){ float c=floor(X/6.)+float(i),r=h1(vec2(c,s)); if(r>cheio) continue; float cx=(c+.5+.5*(h1(vec2(c,s+3.))-.5))*6.,h=alt*(.55+.6*h1(vec2(c,s+7.))),w=h*mix(.13,.42,h1(vec2(c,s+9.)));
      vec2 q=vec2((X-cx)/w,(Y-h*.58)/(h*.46)); float b=fb(vec2(X,Y)*1.1+c*9.); float a=1.-smoothstep(-.12,.12,length(q)-.82-.55*(b-.5)); a=max(a,(1.-smoothstep(.12,.12+px,abs(X-cx)))*step(Y,h*.5)*step(0.,Y));
      if(a>o){ o=a; float luz=clamp(-q.x*.55+q.y*.35+.45+1.1*(b-.5),0.,1.); k=mix(vec3(.022,.026,.014),vec3(.30,.20,.07),luz*luz*luz); } }
  float seb=alt*.16*(.5+fb(vec2(X*.35,s))); if(Y<seb&&Y>-1.&&o<.9){ k=mix(vec3(.028,.030,.015),vec3(.15,.115,.04),fb(vec2(X,Y)*2.)); o=1.; } return vec4(k,o); }
vec3 campo(vec2 d,float x0){ float z=2.3/max(-d.y,1e-4),X=x0+d.x*z; float gr=z/uTam.y;                       // tamanho de um ponto, em metros
  float fx=floor(z/55.+.35*fb(vec2(X*.004,2.))),tal=h1(vec2(floor(X/190.+fx*.37),fx+3.));                                // talhões: erva, restolho e terra lavrada
  vec3 c=tal<.45?mix(vec3(.085,.105,.022),vec3(.17,.165,.038),fb(vec2(X*.03,z*.02))):tal<.75?mix(vec3(.22,.165,.065),vec3(.30,.225,.09),fb(vec2(X*.05,z*.03))):mix(vec3(.105,.070,.042),vec3(.15,.10,.06),fb(vec2(X*.04,z*.03)));
  float reg=.5+.5*sin((X+.5*fb(vec2(z*.1,X*.1)))*6.2831/2.4); c*=1.-.30*reg*step(.45,tal)*smoothstep(.12,.03,gr)*smoothstep(12.,20.,z);
  c*=.45+1.1*fb(vec2(X*.32,z*.16)); c*=mix(1.,.45+1.1*fb(vec2(X*2.2,z*1.1)),exp(-gr*9.));
  c+=vec3(.30,.20,.07)*pow(fb(vec2(X*.9,z*.5)),3.)*smoothstep(-.7,.9,-d.x)*1.3;                                          // pontas da erva acesas pelo sol
  c=mix(c,vec3(.030,.032,.015),.8*smoothstep(2.,.4,abs(z-15.-1.2*fb(vec2(X*.08,1.)))));                                  // vala
  float er=smoothstep(14.,11.5,z+1.5*fb(vec2(X*.4,4.))); vec3 e=mix(vec3(.055,.055,.018),vec3(.36,.26,.10),fb(vec2(X*1.1,z*1.7))); e*=.25+1.4*fb(vec2(X*4.,z*4.)); c=mix(c,e,er);
  float ag=smoothstep(3.,1.5,abs(z-118.-8.*sin(X*.008))); c=mix(c,ceu(vec2(d.x,.10))*.85,ag);                            // canal de rega
  return nevoa(c,z,d); }
// arbustos e canas junto à vala: passam depressa e ficam arrastados
vec4 moita(vec2 d,float z,float x0,float s){ float X=x0+d.x*z,Y=2.3+d.y*z; float c=fb(vec2(X*.09,s)),h=max(0.,(c-.50)*9.)*(.6+.8*fb(vec2(X*.9,s+2.)))+.55*fb(vec2(X*2.6,s+4.)); if(Y>h||Y<-.2) return vec4(0);
  float b=.45*fb(vec2(X*1.6,Y*1.9)+s)+.55*fb(vec2(X*7.,Y*6.)+s); vec3 k=mix(vec3(.030,.031,.013),vec3(.19,.135,.048),smoothstep(.30,.95,b*.8+.42*Y/max(h,.4)-.08)); return vec4(k,smoothstep(0.,.5,h-Y+.5*(fb(vec2(X*9.,Y*9.))-.35))); }
// mata ao longe: uma só mancha, com copas de alturas diferentes
vec4 mata(vec2 d,float z,float x0,float alt,float s){ float X=x0+d.x*z,Y=2.3+d.y*z; float h=alt*(.10+1.5*smoothstep(.36,.75,fb(vec2(X*.006,s)))*(.55+.5*fb(vec2(X*.045,s+3.)))+.30*fb(vec2(X*.16,s+5.))+.12*fb(vec2(X*.6,s+8.)));
  float b=fb(vec2(X*.22,Y*.30)+s); return vec4(mix(vec3(.030,.034,.018),vec3(.17,.125,.05),smoothstep(.35,.85,b+.25*Y/h)),smoothstep(0.,1.6,h-Y)*step(-2.,Y)); }
// erva alta da berma: tapa a linha direita da vala
vec4 erva(vec2 d,float z,float x0,float alt,float s){ float X=x0+d.x*z,Y=2.3+d.y*z,h=alt*(.25+.9*fb(vec2(X*.5,s))+.7*fb(vec2(X*5.,s+2.))); return vec4(mix(vec3(.07,.062,.022),vec3(.36,.25,.095),clamp(Y/h,0.,1.)*(.4+.9*fb(vec2(X*6.,Y*2.)))),smoothstep(0.,.18,h-Y)*smoothstep(-.35,.05,Y)); }
void main(){
  vec2 g=gl_FragCoord.xy; vec3 r=vec3(h1(g+uPassagem*1.37),h1(g.yx+uPassagem*2.11+9.),h1(g+uPassagem*3.7+55.));
  float t=uTempo+(r.z)*(1./48.); float ab=.010*sin(t*9.3)*.12+.004*sin(t*23.)*.12;                                      // obturador a 180 graus e a estrada a tremer
  vec2 p=(g+r.xy-.5-.5*uTam)/uTam.y; vec2 d=vec2(p.x+.10,p.y+.05+ab)*.60; float x0=V*t;
  vec3 c; if(d.y<-.0008) c=campo(d,x0); else c=ceu(d);
  float serra=.012+.016*fb(vec2(d.x*2.5+x0*.0002,3.)); if(d.y>-.001&&d.y<serra) c=mix(c,vec3(.52,.42,.33),.7);
  vec4 a=mata(d,1500.,x0,26.,1.); c=mix(c,nevoa(a.rgb,1700.,d),a.a);
  a=mata(d,760.,x0,17.,21.); c=mix(c,nevoa(a.rgb,760.,d),a.a);
  a=arvores(d,420.,x0,17.,.75*smoothstep(.45,.6,fb(vec2((x0+d.x*420.)*.008,17.))),2.); c=mix(c,nevoa(a.rgb,420.,d),a.a*step(d.y,.05));
  { float X=x0+d.x*300.,Y=2.3+d.y*300.,m=mod(X,260.)-90.; if(abs(m)<9.&&Y>0.&&Y<7.-.0*m){ float te=4.2+max(0.,2.6-abs(m)*.29); if(Y<te){ vec3 k=Y<4.2?mix(vec3(.80,.70,.55),vec3(.40,.44,.48),step(-2.,m)):vec3(.42,.16,.08); if(Y>1.2&&Y<2.6&&abs(mod(m,4.)-2.)<.5) k=vec3(.10); c=nevoa(k,300.,d); } } }
  a=arvores(d,190.,x0,17.,.13*step(.4,fb(vec2((x0+d.x*190.)*.012,7.)))+.02,4.); c=mix(c,nevoa(a.rgb,170.,d),a.a*step(-.012,d.y)+a.a*step(d.y,-.012)*step(-.014,d.y));
  a=moita(d,46.,x0,11.); c=mix(c,a.rgb,a.a);
  a=erva(d,47.,x0,1.1,3.); c=mix(c,a.rgb,a.a*.8);
  a=moita(d,16.,x0,31.); c=mix(c,a.rgb,a.a);
  a=erva(d,14.6,x0,.75,9.); c=mix(c,a.rgb,a.a);
  a=erva(d,10.5,x0,.6,13.); c=mix(c,a.rgb*1.1,a.a*.9);
  { float z=12.5,X=x0+d.x*z,Y=2.3+d.y*z,m=mod(X+4.,46.)-23.; if(abs(m)<.13&&Y>-0.&&Y<8.6) c=mix(vec3(.26,.17,.09),vec3(.03,.025,.02),smoothstep(-.1,.1,m)); 
    float q=m/23.; for(int i=0;i<2;i++){ float yy=8.1-float(i)*.5-1.1*(1.-q*q); float w=smoothstep(.035,.012,abs(Y-yy)); c=mix(c,vec3(.10,.10,.11),w*.75); } }
  // reflexo do interior no vidro: a luz da janela do outro lado e um varão, muito ténues
  { vec2 k=p-vec2(.38,.10); float ref=smoothstep(.34,.20,abs(k.x+.06*k.y))*smoothstep(.33,.20,abs(k.y)); float mont=smoothstep(.010,.022,abs(k.x+.02)); c+=vec3(.55,.62,.70)*.050*ref*mont; c+=vec3(.9,.75,.5)*.035*smoothstep(.016,.004,abs(p.x+.62+.03*p.y)); }
  // pingos secos e pó, acesos pelo sol, fora de foco
  for(int i=0;i<2;i++){ float es=i==0?9.:17.; vec2 q=p*es+float(i)*13.; vec2 ce=floor(q); float h=h1(ce+3.); vec2 o=vec2(h1(ce+11.),h1(ce+23.))*.6+.2; float di=length(fract(q)-o),ra=mix(.05,.15,fract(h*31.)); float sol=exp(-length(p-vec2(-.95,.12))*1.5); if(h>.55) c+=vec3(1.,.80,.52)*(.05+.40*sol)*smoothstep(ra,ra*.65,di)*(.55+.45*smoothstep(ra*.4,ra,di))*.42; }
  // véu de luz do sol baixo
  c+=vec3(1.,.70,.38)*.16*exp(-length((p-vec2(-1.02,.10))*vec2(.8,1.2))*1.9);
  float suj=fb(p*vec2(7.,9.)+4.)*fb(p*31.); c+=vec3(.95,.78,.55)*.05*suj*smoothstep(-.2,.45,p.y);                      // pó no vidro, contra a luz
  // caixilho: borracha escura e chapa cinzenta, fora de foco
  vec2 bo=(r.xy-.5)*.030; vec2 w=p+bo; float cx=length(max(abs(w-vec2(-.18,.05))-vec2(1.12,.47)+.09,0.))-.09; 
  if(cx>0.){ vec3 k=vec3(.006); if(cx>.022) k=mix(vec3(.012,.012,.013),vec3(.030,.024,.018),smoothstep(-.5,.5,-w.y)); if(cx>.020&&cx<.030) k=vec3(.16,.105,.055)*(1.2-smoothstep(-.9,.7,w.x)); c=k; }
  sai=vec4(max(c,0.),1);
}
