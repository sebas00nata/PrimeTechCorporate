#version 300 es
// Aproxima devagar a chávena e faz subir o fumo do café, iluminado pela janela.
precision highp float; uniform vec2 uTam; uniform float uPassagem,uTempo,uZoom; uniform sampler2D tA; out vec4 sai;
float h1(vec2 p){ vec3 q=fract(vec3(p.xyx)*.1031); q+=dot(q,q.yzx+33.33); return fract((q.x+q.y)*q.z); }
float ru(vec2 x){ vec2 i=floor(x),f=fract(x); f=f*f*f*(f*(f*6.-15.)+10.); return mix(mix(h1(i),h1(i+vec2(1,0)),f.x),mix(h1(i+vec2(0,1)),h1(i+1.),f.x),f.y); }
float fb(vec2 p){ float a=.5,s=0.; for(int i=0;i<5;i++){ s+=a*ru(p); p=mat2(1.6,1.2,-1.2,1.6)*p+5.3; a*=.5; } return s; }
void main(){
  vec2 g=gl_FragCoord.xy+vec2(h1(gl_FragCoord.xy+uPassagem),h1(gl_FragCoord.yx+uPassagem*3.))-.5; vec2 u=g/uTam; vec2 c=vec2(.56,.50); vec2 uv=c+(u-c)/uZoom*.985;
  vec3 k=pow(texture(tA,uv).rgb,vec3(2.2));
  vec2 p=(uv-vec2(.571,.545))*vec2(uTam.x/uTam.y,1.);            // origem: a boca da chávena
  float t=uTempo+7., y=p.y; 
  float w=.055+.30*max(y,0.); float desvio=.10*(fb(vec2(y*2.2-t*.42,t*.10))-.5)*smoothstep(0.,.25,y)*2.2+.05*y; float x=(p.x-desvio)/w;
  vec2 q=vec2(x*1.15,y*2.4-t*.50); vec2 d=vec2(fb(q*1.1+vec2(0.,t*.12)),fb(q*1.1+vec2(4.,-t*.10)))-.5; float n=fb(q*vec2(1.7,.75)+d*2.6);
  float fio=pow(1.-abs(2.*n-1.),5.)+.35*smoothstep(.45,.8,n); float a=fio*exp(-x*x*1.5)*smoothstep(-.035,.05,y)*exp(-max(y,0.)*3.6)*smoothstep(0.,.02,y+.03);
  float luz=.7+.5*smoothstep(.9,-.9,x); k+=vec3(1.,.90,.76)*a*luz*.30;
  sai=vec4(pow(k,vec3(1./2.2)),1);
}
