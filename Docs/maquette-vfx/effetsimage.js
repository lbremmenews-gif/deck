// Effets sur l'image entière (24 décembre, Loïc : « ajoute des effets de post processing »). Le même calcul que
// Unity/Assets/_Project/Resources/Shaders/LivreImage.shader, sur de vraies captures du jeu, pour régler les forces sans Unity.
// node effetsimage.js <sortie> <ambiance> <capture.png>… ; options : choc=0..1 (âge de l'onde d'un gros coup), x= y= (son centre, uv), fusain=0..1, force=0..1, nom=
// Toute force changée ici se recopie dans UI/ImageFx.cs (Moods), et l'inverse.
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const MOODS = JSON.parse(fs.readFileSync(path.join(__dirname, 'effetsimage.json'), 'utf8'));
const FS_COMMON = `#version 300 es
precision highp float; in vec2 uv; out vec4 o; uniform sampler2D src; uniform sampler2D halo; uniform vec2 texel;
float luma(vec3 c){ return dot(c, vec3(0.2126,0.7152,0.0722)); }
`;
const PRE = FS_COMMON + `
void main(){ vec3 c=vec3(0.); for(int i=0;i<4;i++){ vec2 d=vec2(float(i&1)-.5,float(i>>1)-.5)*2.; c+=texture(src,uv+d*texel).rgb; } c*=.25;
 float l=sqrt(luma(c)); float m=max(c.r,max(c.g,c.b)); float s=(m-min(c.r,min(c.g,c.b)))/max(m,1e-3);
 // seules les couleurs franches rayonnent (néon, or, vermillon) : le papier crème, lui, ne brille pas
 float w=smoothstep(.40,.80,sqrt(m))*smoothstep(.30,.75,s); o=vec4(c*w,l); }`;
const BLUR = FS_COMMON + `uniform vec2 dir;
void main(){ float g[5]=float[](.2270270,.1945946,.1216216,.0540541,.0162162); vec4 c=texture(src,uv)*g[0];
 for(int i=1;i<5;i++){ c+=texture(src,uv+dir*float(i))*g[i]; c+=texture(src,uv-dir*float(i))*g[i]; } o=c; }`;
const FINAL = FS_COMMON + `
uniform vec4 A; uniform vec4 B; uniform vec4 C; uniform vec4 shock; uniform vec3 shadowT; uniform vec3 lightT; uniform float force; uniform float seed;
// A : halo, saturation, contraste, vignette   B : papier, grain, teinte, plaques (px)   C : fusain, aquarelle, -, -   shock : x, y, rayon, force
float hash(vec2 p){ vec3 q=fract(vec3(p.xyx)*.1031); q+=dot(q,q.yzx+33.33); return fract((q.x+q.y)*q.z); }
float noise(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.-2.*f); return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y); }
void main(){
 vec2 asp=vec2(16./9.,1.); vec2 p=uv;
 if(shock.w>0.){ vec2 d=(uv-shock.xy)*asp; float r=length(d); float x=(r-shock.z)/.07; float ring=exp(-x*x)*-x; p-=d/max(r,1e-3)/asp*ring*shock.w; }
 vec3 c=texture(src,p).rgb;
 vec4 h=texture(halo,p);
 vec3 hal=h.rgb*A.x*(1.-smoothstep(.18,.46,h.a));
 c=1.-(1.-clamp(c,0.,1.))*(1.-clamp(hal,0.,1.));
 // sur le clair, la couleur déteint comme une aquarelle : elle teinte, elle ne blanchit jamais
 float cm=max(c.r,max(c.g,c.b)), cs=(cm-min(c.r,min(c.g,c.b)))/max(cm,1e-3);
 float hm=max(h.r,max(h.g,h.b)); vec3 wash=mix(vec3(1.),(h.rgb+.02)/(hm+.02),clamp(hm*C.y*smoothstep(.30,.62,h.a)*(1.-cs),0.,.5)); c*=wash;
 vec3 g=sqrt(c); float l=dot(g,vec3(.299,.587,.114));
 float mx=max(g.r,max(g.g,g.b)), mn=min(g.r,min(g.g,g.b)); float sat=(mx-mn)/max(mx,1e-3);
 g=mix(vec3(l),g,1.+(A.y-1.)*(1.-.6*sat));
 g=mix(g,g*g*(3.-2.*g),A.z);
 l=dot(g,vec3(.299,.587,.114));
 g+= (shadowT-.5)*B.z*(1.-l)*(1.-l)*smoothstep(.0,.25,l+.12);
 g*= mix(vec3(1.),lightT,B.z*l);
 if(B.w>0.){ vec2 off=vec2(B.w,B.w*.45)/vec2(1920.,1080.); float rr=length((uv-shock.xy)*asp), zone=exp(-(rr*rr)/.16), here=dot(sqrt(c),vec3(.299,.587,.114));
  float a=clamp((here-dot(sqrt(texture(src,p+off).rgb),vec3(.299,.587,.114)))*1.6,0.,1.)*zone, b=clamp((here-dot(sqrt(texture(src,p-off).rgb),vec3(.299,.587,.114)))*1.6,0.,1.)*zone;
  g=mix(g,vec3(.80,.24,.16),a*.85); g=mix(g,vec3(.15,.29,.62),b*.85*(1.-a)); }
 g=mix(g,vec3(l)*vec3(1.02,1.,.96),C.x);
 vec2 px=uv*vec2(1920.,1080.);
 float tooth=noise(px*.55)*.6+noise(px*vec2(.13,.9))*.4;
 float ink=1.-smoothstep(.70,.95,l);
 g+=(smoothstep(.62,.95,tooth))*B.x*ink*vec3(1.,.95,.85);
 g+=(hash(floor(px)+seed*17.)-.5)*B.y;
 vec2 q=(uv-.5)*2.; float v=smoothstep(.75,1.45,length(q*vec2(.95,1.)));
 g*=1.-v*A.w*vec3(.8,1.,1.25);
 g=clamp(g,0.,1.); vec3 res=g*g; o=vec4(mix(texture(src,uv).rgb,res,force),1.); }`;
module.exports = { PRE, BLUR, FINAL };
if (require.main === module) (async () => {
  const [out, mood, ...rest] = process.argv.slice(2);
  const files = rest.filter(a => !/^\w+=/.test(a)), opt = Object.fromEntries(rest.filter(a => /^\w+=/.test(a)).map(a => a.split('=')));
  fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(), pg = await b.newPage();
  for (const f of files) {
    const url = await pg.evaluate(async ({ img, PRE, BLUR, FINAL, m, opt }) => {
      const im = new Image(); im.src = img; await im.decode();
      const W = 1920, H = 1080, cv = document.createElement('canvas'); cv.width = W; cv.height = H;
      const gl = cv.getContext('webgl2', { preserveDrawingBuffer: true }); gl.getExtension('EXT_color_buffer_float'); gl.getExtension('OES_texture_float_linear');
      const VS = `#version 300 es
out vec2 uv; void main(){ vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2); uv=p; gl_Position=vec4(p*2.-1.,0,1); }`;
      const prog = fs => { const p = gl.createProgram(); for (const [t, s] of [[gl.VERTEX_SHADER, VS], [gl.FRAGMENT_SHADER, fs]]) { const sh = gl.createShader(t); gl.shaderSource(sh, s); gl.compileShader(sh); if (!gl.getShaderParameter(sh, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(sh)); gl.attachShader(p, sh); } gl.linkProgram(p); return p; };
      const tex = (w, h, data) => { const t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t); if (data) { gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true); gl.texImage2D(gl.TEXTURE_2D, 0, gl.SRGB8_ALPHA8, gl.RGBA, gl.UNSIGNED_BYTE, data); } else gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA16F, w, h, 0, gl.RGBA, gl.HALF_FLOAT, null); for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v); return t; };
      gl.bindVertexArray(gl.createVertexArray());
      const pass = (p, t, dst, w, h, set) => { gl.bindFramebuffer(gl.FRAMEBUFFER, dst ? (() => { const f = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, dst, 0); return f; })() : null); gl.viewport(0, 0, w, h); gl.useProgram(p); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, t); gl.uniform1i(gl.getUniformLocation(p, 'src'), 0); if (set) set(n => gl.getUniformLocation(p, n)); gl.drawArrays(gl.TRIANGLES, 0, 3); };
      const src = tex(W, H, im), q = tex(480, 270), a = tex(240, 135), c = tex(240, 135);
      const pre = prog(PRE), blur = prog(BLUR);
      pass(pre, src, q, 480, 270, u => gl.uniform2f(u('texel'), 1 / W, 1 / H));
      pass(blur, q, a, 240, 135, u => gl.uniform2f(u('dir'), 1.5 / 240, 0));
      pass(blur, a, c, 240, 135, u => gl.uniform2f(u('dir'), 0, 1.5 / 135));
      pass(blur, c, a, 240, 135, u => gl.uniform2f(u('dir'), 3 / 240, 0));
      pass(blur, a, c, 240, 135, u => gl.uniform2f(u('dir'), 0, 3 / 135));
      // sortie : linéaire vers sRGB à la main
      const finP = prog(FINAL.replace('o=vec4(mix(', 'o=vec4(srgb(mix(').replace(',force),1.); }', ',force)),1.); }').replace('float hash', 'vec3 srgb(vec3 x){ return mix(12.92*x,1.055*pow(max(x,vec3(1e-6)),vec3(1./2.4))-.055,step(.0031308,x)); }\nfloat hash'));
      const age = +(opt.choc || 0);
      pass(finP, src, null, W, H, u => {
        gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, c); gl.uniform1i(u('halo'), 1);
        gl.uniform4f(u('A'), m.halo, m.saturation, m.contraste, m.vignette); gl.uniform4f(u('B'), m.papier, m.grain, m.teinte, age > 0 ? 1.5 + 5 * (1 - age) : 0); gl.uniform4f(u('C'), +(opt.fusain || 0), m.aquarelle, 0, 0);
        gl.uniform4f(u('shock'), +(opt.x || .7), +(opt.y || .55), 0.04 + age * .8, age > 0 ? .017 * (1 - age) : 0);
        gl.uniform3f(u('shadowT'), ...m.ombres); gl.uniform3f(u('lightT'), ...m.lumieres); gl.uniform1f(u('force'), +(opt.force || 1)); gl.uniform1f(u('seed'), 3);
      });
      return cv.toDataURL('image/png');
    }, { img: 'data:image/png;base64,' + fs.readFileSync(f).toString('base64'), PRE, BLUR, FINAL, m: MOODS[mood], opt });
    fs.writeFileSync(path.join(out, path.basename(f, '.png') + '_' + mood + (opt.nom || '') + '.png'), Buffer.from(url.split(',')[1], 'base64'));
  }
  await b.close();
})();
