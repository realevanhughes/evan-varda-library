/*{
    "DESCRIPTION": "Parametric 0b5vr Raymarching Visualizer",
    "CREDIT": "Original by 0b5vr, Parametric Mod by Gemini",
    "CATEGORIES": [
        "Raymarching",
        "Techno",
        "Modular",
        "Generator"
    ],
    "INPUTS": [
        {
            "NAME": "anim_speed",
            "TYPE": "float",
            "LABEL": "Animation Speed",
            "DEFAULT": 1.0,
            "MIN": 0.0,
            "MAX": 4.0
        },
        {
            "NAME": "cam_speed",
            "TYPE": "float",
            "LABEL": "Camera Speed",
            "DEFAULT": 1.0,
            "MIN": 0.0,
            "MAX": 3.0
        },
        {
            "NAME": "module_scale",
            "TYPE": "float",
            "LABEL": "Grid Scale",
            "DEFAULT": 2.0,
            "MIN": 1.0,
            "MAX": 5.0
        },
        {
            "NAME": "led_glow",
            "TYPE": "float",
            "LABEL": "LED Intensity",
            "DEFAULT": 2.0,
            "MIN": 0.0,
            "MAX": 10.0
        },
        {
            "NAME": "case_color_shift",
            "TYPE": "float",
            "LABEL": "Case Hue Shift",
            "DEFAULT": 0.0,
            "MIN": 0.0,
            "MAX": 1.0
        },
        {
            "NAME": "metal_shine",
            "TYPE": "float",
            "LABEL": "Metal Reflectivity",
            "DEFAULT": 1.8,
            "MIN": 0.5,
            "MAX": 5.0
        },
        {
            "NAME": "shadow_darkness",
            "TYPE": "float",
            "LABEL": "Shadow Strength",
            "DEFAULT": 0.5,
            "MIN": 0.0,
            "MAX": 1.0
        }
    ]
}*/

#version 450


layout(location = 0) out vec4 fragColor;
layout(location = 0) in vec2 fragUV;
layout(set = 0, binding = 0) uniform ISFUniforms {
    float TIME;
    float TIMEDELTA;
    uint FRAMEINDEX;
    int PASSINDEX;
    vec2 RENDERSIZE;
    float audio_level;
    float audio_bass;
    float audio_mid;
    float audio_treble;
    float audio_bpm;
    float audio_beat_phase;
    vec4 DATE;
    float PHASE_TIME_0;
    float PHASE_TIME_1;
    float PHASE_TIME_2;
    float PHASE_TIME_3;
};

layout(set = 0, binding = 1) uniform UserParams {
    float anim_speed;
    float cam_speed;
    float module_scale;
    float led_glow;
    float case_color_shift;
    float metal_shine;
    float shadow_darkness;
};
#define lofi(i,j) (floor((i)/(j))*(j))
#define lofir(i,j) (floor((i)/(j) + 0.5)*(j))

const float PI=acos(-1.0);
const float TAU=PI*2.0;

mat2 r2d(float t){
  float c=cos(t),s=sin(t);
  return mat2(c,s,-s,c);
}

mat3 orthbas(vec3 z){
  z=normalize(z);
  vec3 up=abs(z.y)>.999?vec3(0,0,1):vec3(0,1,0);
  vec3 x=normalize(cross(up,z));
  return mat3(x,cross(z,x),z);
}

vec3 hash33(vec3 p3) {
    p3 = fract(p3 * vec3(.1031, .1030, .0973));
    p3 += dot(p3, p3.yxz + 33.33);
    return fract((p3.xxy + p3.yzz) * p3.zyx);
}

struct Grid{
  vec3 s;
  vec3 c;
  vec3 h;
  int i;
  float d;
};

Grid dogrid(vec3 ro,vec3 rd){
  Grid r;
  // module_scale parametresi burada devreye giriyor
  r.s=vec3(module_scale, module_scale, 100.0);
  for(int i=0;i<3;i++){
    r.c=(floor(ro/r.s)+0.5)*r.s;
    r.h=hash33(r.c);
    r.i=i;

    if(r.h.x < 0.4){
      break;
    }else if(i==0){
      r.s=vec3(module_scale, module_scale * 0.5, 100.0);
    }else if(i==1){
      r.s=vec3(module_scale * 0.5, module_scale * 0.5, 100.0);
    }
  }
  
  vec3 src=-(ro-r.c)/rd;
  vec3 dst=abs(0.501*r.s/rd);
  vec3 bv=src+dst;
  float b=min(min(bv.x,bv.y),bv.z);
  r.d=b;
  
  return r;
}

float sdbox(vec3 p,vec3 s){
  vec3 d=abs(p)-s;
  return length(max(d,0.0))+min(0.0,max(max(d.x,d.y),d.z));
}

float sdbox(vec2 p,vec2 s){
  vec2 d=abs(p)-s;
  return length(max(d,0.0))+min(0.0,max(d.x,d.y));
}

vec4 map(vec3 p,Grid grid){
  p-=grid.c;
  // anim_speed fader ve knob hareketlerini etkiler
  float aTime = TIME * anim_speed;
  p.z+=0.4*sin(2.0*aTime+1.0*fract(grid.h.z*28.0)+0.3*(grid.c.x+grid.c.y));
  
  vec3 psize=grid.s/2.0;
  psize.z=1.0;
  psize-=0.02;
  float d=sdbox(p+vec3(0.0,0.0,1.0),psize)-0.02;
  
  float pcol=1.0;
  vec3 pt=p;
  
  if(grid.i==0){
    if(grid.h.y < 0.3){
      vec3 c=vec3(0.0);
      pt.xy*=r2d(PI/4.0);
      c.xy=lofir(pt.xy, 0.1);
      pt.xy-=c.xy;
      pt.xy*=r2d(-PI/4.0);
      float r=0.02*smoothstep(0.9,0.7,abs(p.x))*smoothstep(0.9,0.7,abs(p.y));
      d=max(d,-(length(pt.xy)-r));
    }else if(grid.h.y < 0.5){
      vec3 c=vec3(0.0);
      c.x=clamp(lofir(pt.x, 0.2), -0.6, 0.6);
      pt.x-=c.x;
      d=max(d,-(sdbox(pt.xy,vec2(0.0,0.7))-0.03));
      pt.y-=0.5-smoothstep(-0.5,0.5,sin(aTime+c.x+grid.h.z*100.0));
      float d2=sdbox(pt,vec3(0.02,0.07,0.07))-0.03;
      if(d2<d) return vec4(d2,2.0*step(abs(pt.y),0.02),step(abs(pt.y),0.02),0.0);
    }else if(grid.h.y < 0.6){
      d=max(d,-(sdbox(p.xy,vec2(0.9,0.9)+0.02)));
      float d2=sdbox(p,vec3(0.9,0.9,0.05));
      if(d2<d) return vec4(d2,4.0*step(abs(p.x),0.7)*step(abs(p.y),0.7),0.0,0.0);
    }else if(grid.h.y < 1.0){
      float ani=smoothstep(-0.5,0.5,sin(aTime+grid.h.z*100.0));
      pt.xy*=r2d(PI/6.0*5.0*mix(-1.0,1.0,ani));
      float d2=max(length(pt.xy)-0.63+0.05*pt.z-0.02*cos(8.0*atan(pt.y,pt.x)), abs(pt.z)-0.4);
      if(d2<d) return vec4(d2,3.0*step(length(pt.xy),0.45),smoothstep(0.01,0.0,length(pt.xy-vec2(0.0,0.53))-0.03),0.0);
    }
  }else if(grid.i==1){
    if(grid.h.y < 0.4){
      d=max(d,-(sdbox(p.xy,vec2(0.9,0.05))));
      float ani=smoothstep(-0.2,0.2,sin(aTime+grid.h.z*100.0));
      pt.x-=mix(-0.8,0.8,ani);
      float d2=max(sdbox(pt,vec3(0.07,0.25,0.4))+0.05*p.z, -p.z);
      if(d2<d) return vec4(d2,0.0,smoothstep(0.01,0.0,abs(p.y)-0.02),0.0);
    }
  }
  return vec4(d,0.0,pcol,0.0);
}

vec3 nmap(vec3 p,Grid grid,float dd){
  vec2 d=vec2(0.0,dd);
  return normalize(vec3(
    map(p+d.yxx,grid).x-map(p-d.yxx,grid).x,
    map(p+d.xyx,grid).x-map(p-d.xyx,grid).x,
    map(p+d.xxy,grid).x-map(p-d.xxy,grid).x
  ));
}

struct March{ vec4 isect; vec3 rp; float rl; Grid grid; };

March domarch(vec3 ro,vec3 rd,int iter){
  float rl=1E-2; vec3 rp=ro+rd*rl; vec4 isect; Grid grid; float gridlen=rl;
  for(int i=0;i<100;i++){
    if (i >= iter) break;
    if(gridlen<=rl){ grid=dogrid(rp,rd); gridlen+=grid.d; }
    isect=map(rp,grid);
    rl=min(rl+isect.x*0.8,gridlen);
    rp=ro+rd*rl;
    if(abs(isect.x)<1E-4 || rl>50.0) break;
  }
  return March(isect,rp,rl,grid);
}

void main() {
  vec2 uv = gl_FragCoord.xy / RENDERSIZE.xy;
  vec2 p=uv*2.0-1.0; p.x*=RENDERSIZE.x/RENDERSIZE.y;
  
  float cTime = TIME * cam_speed;
  float canim=smoothstep(-0.2,0.2,sin(cTime));
  vec3 co=mix(vec3(-6.0,-8.0,-40.0),vec3(0.0,-2.0,-40.0),canim);
  vec3 ct=vec3(0.0,0.0,-50.0);
  co.xy+=cTime; ct.xy+=cTime;
  mat3 cb=orthbas(co-ct);
  vec3 ro=co+cb*vec3(4.0*p*r2d(mix(0.5,0.0,canim)),0.0);
  vec3 rd=cb*normalize(vec3(0.0,0.0,-2.0));
  
  March march=domarch(ro,rd,100);
  vec3 col=vec3(0.0);
  
  if(march.isect.x<1E-2){
    vec3 basecol=vec3(0.5);
    vec3 speccol=vec3(0.2);
    float specpow=30.0;
    float mtl=march.isect.y; float mtlp=march.isect.z;
    
    if(mtl==0.0){
      vec3 hue = 0.9 + 0.3 * sin(case_color_shift * 6.28 + vec3(0,2,4));
      basecol=mix(vec3(0.04), hue, mtlp);
    }else if(mtl==1.0 || mtl==2.0 || mtl==4.0){
      basecol=vec3(0.0); speccol=vec3(0.5);
      col += mtlp * led_glow * vec3(2.0, 0.5, 0.5);
    }else if(mtl==3.0){
      basecol=vec3(0.2); speccol=vec3(metal_shine); specpow=100.0;
    }
    
    vec3 n=nmap(march.rp,march.grid,1E-4);
    vec3 v=-rd; vec3 l=normalize(vec3(1.0,3.0,5.0));
    float dotnl=max(0.0,dot(n,l));
    float shadow=mix(1.0, step(1E-1,domarch(march.rp,l,30).isect.x), shadow_darkness);
    col += shadow * dotnl * (basecol/PI + speccol*pow(max(0.0,dot(n,normalize(l+v))),specpow));
  }
  
  fragColor = vec4(pow(col,vec3(0.4545)), 1.0);
}