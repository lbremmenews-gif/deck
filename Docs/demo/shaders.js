const NOISE_GLSL = `
precision highp float;
float hash(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
float vnoise(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);
  return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
float fbm(vec2 p){float a=.5,s=0.;for(int i=0;i<5;i++){s+=a*vnoise(p);p=p*2.03+vec2(17.1,9.2);a*=.5;}return s;}
`;
const BG_FRAG = NOISE_GLSL + `
uniform vec2 uRes; uniform float uTime; uniform float uDark; uniform float uPulse;
void main(){
  vec2 uv=gl_FragCoord.xy/uRes; vec2 p=(gl_FragCoord.xy-.5*uRes)/uRes.y;
  float boil=floor(uTime*8.)/8.;
  vec3 paper=vec3(.905,.865,.775);
  float fib=fbm(vec2(p.x*3.,p.y*90.))*.5+fbm(p*220.)*.5;
  float blotch=fbm(p*2.2+vec2(0.,boil*.02));
  vec3 col=paper*(.93+.1*fib)-vec3(.05,.06,.09)*smoothstep(.45,.8,blotch);
  float wash=fbm(p*1.6+vec2(uTime*.015,-uTime*.01));
  float edge=smoothstep(.35,1.05,length(p*vec2(.82,1.15)));
  float ink=edge*smoothstep(.3,.75,wash+edge*.45);
  col=mix(col,vec3(.085,.075,.07),ink*.92);
  float hatch=step(.62,fract((p.x*1.3+p.y)*46.+fbm(p*9.+boil)*1.4))*smoothstep(.25,.7,edge)*(1.-ink)*.22;
  col-=hatch;
  col=mix(col,vec3(.1,.05,.16),uDark*(.35+.5*edge));
  col+=uPulse*vec3(.25,.2,.08)*(1.-edge);
  col+=(hash(gl_FragCoord.xy+boil*91.)-.5)*.045;
  gl_FragColor=vec4(col,1.);
}`;
const FX_FRAG = NOISE_GLSL + `
uniform vec2 uRes; uniform float uTime;
uniform vec4 uA[12]; uniform vec4 uB[12];
const vec3 INK=vec3(.07,.06,.055);
vec4 over(vec4 d, vec3 c, float a){a=clamp(a,0.,1.);return vec4(d.rgb*(1.-a)+c*a, d.a*(1.-a)+a);}
vec3 suitCol(float q){ if(q<1.)return vec3(.16,.3,.52); if(q<2.)return vec3(.8,.2,.1); if(q<3.)return vec3(.16,.5,.4); return vec3(.88,.66,.1); }
void main(){
  vec4 o=vec4(0.);
  for(int i=0;i<12;i++){
    vec4 A=uA[i]; vec4 Bv=uB[i]; float type=A.w; if(type<0.) continue;
    float a=uTime-A.z; if(a<0.) continue;
    float sc=Bv.x, seed=Bv.y;
    vec2 p=(gl_FragCoord.xy-A.xy)/uRes.y/sc; float d=length(p); float ang=atan(p.y,p.x);
    if(type<.5){ // tache d'encre
      float life=.75; if(a>life) continue; float g=1.-exp(-a*14.);
      float n=fbm(vec2(ang*2.4+seed,seed*3.)+p*5.);
      float r=.105*g*(.55+.9*n);
      float blob=smoothstep(r,r-.012,d);
      float streak=smoothstep(.62,.8,vnoise(vec2(ang*9.+seed*7.,seed)))*smoothstep(.34*g,.05,d)*step(.02,d);
      float drops=smoothstep(.83,.9,vnoise(p*42.+seed*13.))*smoothstep(.3*g,.08,d);
      float fade=1.-smoothstep(.4,life,a);
      o=over(o,INK,max(blob,max(streak*.9,drops))*fade);
    } else if(type<1.5){ // brûlure
      float life=.9; if(a>life) continue;
      vec2 q=p*vec2(1.5,.95)+vec2(0.,-.03-a*.04);
      float f=fbm(vec2(q.x*9.+seed,q.y*7.-a*4.5));
      float shape=smoothstep(.16,.0,length(q))*(1.+.6*f);
      float v=shape*(.55+f);
      float fade=1.-smoothstep(.5,life,a);
      vec3 c=mix(vec3(.75,.12,.05),vec3(1.,.82,.25),smoothstep(.45,1.1,v));
      c=mix(INK,c,smoothstep(.28,.5,v));
      o=over(o,c,smoothstep(.3,.6,v)*fade*.88*step(.12,f));
      float emb=step(.93,vnoise(vec2(p.x*60.+seed,p.y*60.-a*40.)))*smoothstep(.25,.02,d)*fade;
      o=over(o,vec3(1.,.6,.1),emb);
    } else if(type<2.5){ // deniers
      float life=.85; if(a>life) continue; float fade=1.-smoothstep(.45,life,a);
      float ring=smoothstep(.008,0.,abs(d-a*.24))+smoothstep(.005,0.,abs(d-a*.15));
      float coins=0.;
      for(int k=0;k<7;k++){ float fk=float(k); float an=fk*.9+seed; vec2 c=vec2(cos(an),sin(an))*(.04+a*(.16+.04*hash(vec2(fk,seed))))+vec2(0.,-a*a*.25+a*.1);
        float cd=length((p-c)*vec2(1./max(.25,abs(cos(a*14.+fk))),1.)); coins=max(coins,smoothstep(.016,.012,cd)-.6*smoothstep(.009,.006,cd)); }
      o=over(o,vec3(.9,.68,.12),max(ring*.8,coins)*fade);
      o=over(o,INK,smoothstep(.019,.016,d)*0.);
    } else if(type<3.5){ // coupe / soin
      float life=.9; if(a>life) continue; float fade=1.-smoothstep(.4,life,a);
      float rays=pow(abs(sin(ang*7.+seed+a*1.5)),10.)*smoothstep(.22*min(1.,a*5.),0.,d);
      float glow=exp(-d*20.)*.9;
      float halo=smoothstep(.01,0.,abs(d-.06-a*.06));
      vec3 c=mix(vec3(.16,.5,.4),vec3(.97,.98,.9),glow);
      o=over(o,c,max(max(rays*.8,glow),halo)*fade);
    } else if(type<4.5){ // entaille
      float life=.5; if(a>life) continue; float fade=1.-smoothstep(.25,life,a);
      float c0=cos(.7+seed),s0=sin(.7+seed); vec2 q=vec2(p.x*c0+p.y*s0,-p.x*s0+p.y*c0);
      float sweep=step(q.x,-.2+a*3.2)*step(-.2,q.x)*step(q.x,.2);
      float w=.013*(1.-abs(q.x)*4.5);
      float core=smoothstep(w,w*.3,abs(q.y))*sweep;
      float edge=smoothstep(w*2.6,w,abs(q.y+.004*sin(q.x*90.)))*sweep;
      float spray=smoothstep(.8,.9,vnoise(p*55.+seed*5.))*smoothstep(.07,.0,abs(q.y))*sweep;
      o=over(o,INK,max(edge,spray)*fade);
      o=over(o,vec3(.97,.95,.88),core*fade);
    } else if(type<5.5){ // ombre
      float life=1.3; if(a>life) continue; float fade=sin(min(1.,a/life)*3.1416);
      float n=fbm(vec2(ang*1.6+seed+a*.6,d*9.+a*3.));
      float al=smoothstep(.3,.02,d)*smoothstep(.32,.62,n);
      vec3 c=mix(vec3(.05,.02,.09),vec3(.32,.1,.5),smoothstep(.55,.9,n));
      o=over(o,c,al*fade);
      float eye=smoothstep(.02,.012,length(p*vec2(1.,2.2+2.*abs(sin(a*5.)))))*fade;
      o=over(o,vec3(.95,.9,1.),eye*.9);
    } else if(type<6.5){ // armure
      float life=.6; if(a>life) continue; float fade=1.-smoothstep(.3,life,a);
      float r=.07+.02*(1.-exp(-a*12.));
      float ring=smoothstep(.007,.002,abs(d-r));
      float hatch=step(.5,fract((p.x-p.y)*110.))*smoothstep(r,r-.025,d)*step(d,r)*.4;
      o=over(o,vec3(.2,.25,.3),max(ring,hatch)*fade);
    } else if(type<7.5){ // grand arcane
      float life=1.7; if(a>life) continue; float fade=1.-smoothstep(1.1,life,a);
      float rot=a*.9; float sect=mod(floor((ang+rot+3.1416)/1.5708),4.);
      float rays=smoothstep(.2,.9,abs(sin((ang+rot)*8.)))*smoothstep(0.,.25,a);
      float reach=smoothstep(a*2.4,a*2.4-.5,d);
      vec3 c=suitCol(sect);
      o=over(o,c,rays*reach*.72*fade);
      float ring=smoothstep(.03,0.,abs(d-a*1.5))+smoothstep(.02,0.,abs(d-a*.9));
      o=over(o,INK,ring*fade);
      float sun=smoothstep(.13,.115,d)*(1.-smoothstep(.1,.095,d)*.0);
      o=over(o,vec3(.97,.93,.8),sun*fade);
      float face=smoothstep(.1,.095,d)*step(.5,fract(d*40.-a*3.))*.0;
      o=over(o,vec3(1.),smoothstep(.22,0.,a)*.85);
    } else if(type<8.5){ // hypnose
      float life=.9; if(a>life) continue; float fade=1.-smoothstep(.5,life,a);
      float sp=sin(d*110.-ang*2.-a*14.);
      o=over(o,vec3(.45,.12,.5),smoothstep(.12,.1,d)*smoothstep(0.,.6,sp)*fade);
    } else { // greffe / boutique
      float life=.9; if(a>life) continue; float fade=1.-smoothstep(.5,life,a);
      float st=pow(abs(cos(ang*2.)),40.)+pow(abs(sin(ang*2.)),40.);
      o=over(o,vec3(.95,.8,.3),st*smoothstep(.16*min(1.,a*6.),0.,d)*fade);
    }
  }
  gl_FragColor=o;
}`;
const VERT = `attribute vec2 p; void main(){gl_Position=vec4(p,0.,1.);}`;
function mkGL(canvas, frag, alpha) {
  const gl = canvas.getContext('webgl', { premultipliedAlpha: true, alpha, antialias: false });
  if (!gl) return null;
  const sh = (t, s) => { const o = gl.createShader(t); gl.shaderSource(o, s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) console.error(gl.getShaderInfoLog(o)); return o; };
  const pr = gl.createProgram(); gl.attachShader(pr, sh(gl.VERTEX_SHADER, VERT)); gl.attachShader(pr, sh(gl.FRAGMENT_SHADER, frag)); gl.linkProgram(pr); gl.useProgram(pr);
  const b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, b); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
  const loc = gl.getAttribLocation(pr, 'p'); gl.enableVertexAttribArray(loc); gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);
  const u = n => gl.getUniformLocation(pr, n);
  return { gl, u };
}
