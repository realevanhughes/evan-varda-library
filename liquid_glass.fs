/*{
    "CREDIT": "by claude",
    "CATEGORIES": [
        "Generator",
        "Distortion"
    ],
    "DESCRIPTION": "Magnifying lens shader with multiple shape options and background image support",
    "INPUTS": [
        {
            "NAME": "inputImage",
            "TYPE": "image",
            "LABEL": "Background Image"
        },
        {
            "NAME": "useImage",
            "TYPE": "bool",
            "DEFAULT": false,
            "LABEL": "Use Image Instead of Noise"
        },
        {
            "NAME": "shapeType",
            "TYPE": "long",
            "VALUES": [
                0,
                1,
                2,
                3,
                4
            ],
            "LABELS": [
                "Circle",
                "Box",
                "Rounded Box",
                "Hexagon",
                "Torus"
            ],
            "DEFAULT": 2,
            "LABEL": "Shape Type"
        },
        {
            "NAME": "size",
            "TYPE": "float",
            "DEFAULT": 2.0,
            "MIN": -1.0,
            "MAX": 5.0
        },
        {
            "NAME": "shapeScale",
            "TYPE": "float",
            "DEFAULT": 0.8,
            "MIN": 0.3,
            "MAX": 3.0,
            "LABEL": "Shape Size"
        },
        {
            "NAME": "roundness",
            "TYPE": "float",
            "DEFAULT": 0.5,
            "MIN": 0.0,
            "MAX": 0.5,
            "LABEL": "Roundness (Box)"
        },
        {
            "NAME": "torusThickness",
            "TYPE": "float",
            "DEFAULT": 0.3,
            "MIN": 0.1,
            "MAX": 0.8,
            "LABEL": "Torus Thickness"
        },
        {
            "NAME": "layers",
            "TYPE": "float",
            "DEFAULT": 3.1,
            "MIN": 2.0,
            "MAX": 12.0
        },
        {
            "NAME": "seed",
            "TYPE": "float",
            "DEFAULT": 33.0,
            "MIN": 3.0,
            "MAX": 333.0
        },
        {
            "NAME": "refractionIn",
            "TYPE": "float",
            "DEFAULT": 0.86,
            "MIN": 0.1,
            "MAX": 1.0
        },
        {
            "NAME": "refractionOut",
            "TYPE": "float",
            "DEFAULT": 0.5,
            "MIN": 0.1,
            "MAX": 1.0
        },
        {
            "NAME": "colorWarp1",
            "TYPE": "float",
            "DEFAULT": 2.0,
            "MIN": -3.0,
            "MAX": 6.0
        },
        {
            "NAME": "colorWarp2",
            "TYPE": "float",
            "DEFAULT": 3.0,
            "MIN": -5.0,
            "MAX": 10.0
        },
        {
            "NAME": "rate",
            "TYPE": "float",
            "DEFAULT": 0.1,
            "MIN": -1.5,
            "MAX": 1.5
        },
        {
            "NAME": "shadowStrength",
            "TYPE": "float",
            "DEFAULT": 0.3,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Shadow Strength"
        },
        {
            "NAME": "borderGlow",
            "TYPE": "float",
            "DEFAULT": 0.7,
            "MIN": 0.0,
            "MAX": 2.0,
            "LABEL": "Border Glow"
        },
        {
            "NAME": "glassOpacity",
            "TYPE": "float",
            "DEFAULT": 0.17,
            "MIN": 0.0,
            "MAX": 0.5,
            "LABEL": "Glass Tint Opacity"
        }
    ]
}*/

#version 450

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

layout(set = 0, binding = 1) uniform sampler texSampler;
layout(set = 0, binding = 2) uniform texture2D inputImage;

layout(set = 0, binding = 3) uniform UserParams {
    bool useImage;
    int shapeType;
    float size;
    float shapeScale;
    float roundness;
    float torusThickness;
    float layers;
    float seed;
    float refractionIn;
    float refractionOut;
    float colorWarp1;
    float colorWarp2;
    float rate;
    float shadowStrength;
    float borderGlow;
    float glassOpacity;
};
layout(location = 0) out vec4 fragColor;
layout(location = 0) in vec2 fragUV;
#define M_PI 3.1415926535

float TT = TIME * rate;
vec3 light = vec3(50.0, 5.0, 20.0);

// SDF functions for different shapes
float sdSphere(vec3 p, float r) {
	return length(p) - r;
}

float sdBox(vec3 p, vec3 b) {
	vec3 q = abs(p) - b;
	return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0);
}

float sdRoundBox(vec3 p, vec3 b, float r) {
	vec3 q = abs(p) - b;
	return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0) - r;
}

float sdHexPrism(vec3 p, vec2 h) {
	const vec3 k = vec3(-0.8660254, 0.5, 0.57735);
	p = abs(p);
	p.xy -= 2.0 * min(dot(k.xy, p.xy), 0.0) * k.xy;
	vec2 d = vec2(
		length(p.xy - vec2(clamp(p.x, -k.z*h.x, k.z*h.x), h.x)) * sign(p.y - h.x),
		p.z - h.y
	);
	return min(max(d.x, d.y), 0.0) + length(max(d, 0.0));
}

float sdTorus(vec3 p, vec2 t) {
	vec2 q = vec2(length(p.xz) - t.x, p.y);
	return length(q) - t.y;
}

// Generic shape intersection using sphere tracing
vec2 iShape(in vec3 ro, in vec3 rd, int shape) {
	vec2 t = vec2(-1.0);
	float maxDist = 20.0;
	float dist = 0.0;
	
	for(int i = 0; i < 100; i++) {
		vec3 p = ro + rd * dist;
		float d;
		
		if(shape == 0) { // Sphere
			d = sdSphere(p, shapeScale);
		} else if(shape == 1) { // Box
			d = sdBox(p, vec3(shapeScale));
		} else if(shape == 2) { // Rounded Box
			d = sdRoundBox(p, vec3(shapeScale), roundness);
		} else if(shape == 3) { // Hexagon
			d = sdHexPrism(p, vec2(shapeScale, shapeScale * 0.5));
		} else { // Torus
			d = sdTorus(p, vec2(shapeScale, shapeScale * torusThickness));
		}
		
		if(d < 0.001) {
			t.x = dist;
			// Find exit point
			for(int j = 0; j < 50; j++) {
				dist += 0.02;
				p = ro + rd * dist;
				if(shape == 0) d = sdSphere(p, shapeScale);
				else if(shape == 1) d = sdBox(p, vec3(shapeScale));
				else if(shape == 2) d = sdRoundBox(p, vec3(shapeScale), roundness);
				else if(shape == 3) d = sdHexPrism(p, vec2(shapeScale, shapeScale * 0.5));
				else d = sdTorus(p, vec2(shapeScale, shapeScale * torusThickness));
				
				if(d > 0.001) {
					t.y = dist;
					break;
				}
			}
			break;
		}
		
		dist += d;
		if(dist > maxDist) break;
	}
	
	return t;
}

vec3 nShape(in vec3 pos, int shape) {
	vec2 e = vec2(0.001, 0.0);
	float d;
	
	if(shape == 0) d = sdSphere(pos, shapeScale);
	else if(shape == 1) d = sdBox(pos, vec3(shapeScale));
	else if(shape == 2) d = sdRoundBox(pos, vec3(shapeScale), roundness);
	else if(shape == 3) d = sdHexPrism(pos, vec2(shapeScale, shapeScale * 0.5));
	else d = sdTorus(pos, vec2(shapeScale, shapeScale * torusThickness));
	
	vec3 n = vec3(
		d - (shape == 0 ? sdSphere(pos - e.xyy, shapeScale) :
		     shape == 1 ? sdBox(pos - e.xyy, vec3(shapeScale)) :
		     shape == 2 ? sdRoundBox(pos - e.xyy, vec3(shapeScale), roundness) :
		     shape == 3 ? sdHexPrism(pos - e.xyy, vec2(shapeScale, shapeScale * 0.5)) :
		     sdTorus(pos - e.xyy, vec2(shapeScale, shapeScale * torusThickness))),
		d - (shape == 0 ? sdSphere(pos - e.yxy, shapeScale) :
		     shape == 1 ? sdBox(pos - e.yxy, vec3(shapeScale)) :
		     shape == 2 ? sdRoundBox(pos - e.yxy, vec3(shapeScale), roundness) :
		     shape == 3 ? sdHexPrism(pos - e.yxy, vec2(shapeScale, shapeScale * 0.5)) :
		     sdTorus(pos - e.yxy, vec2(shapeScale, shapeScale * torusThickness))),
		d - (shape == 0 ? sdSphere(pos - e.yyx, shapeScale) :
		     shape == 1 ? sdBox(pos - e.yyx, vec3(shapeScale)) :
		     shape == 2 ? sdRoundBox(pos - e.yyx, vec3(shapeScale), roundness) :
		     shape == 3 ? sdHexPrism(pos - e.yyx, vec2(shapeScale, shapeScale * 0.5)) :
		     sdTorus(pos - e.yyx, vec2(shapeScale, shapeScale * torusThickness)))
	);
	return normalize(n);
}

vec4 mod289(vec4 x) { return x - floor(x * (1.0 / 289.0)) * 289.0; }
vec4 permute(vec4 x) { return mod289(((x*34.0)+1.0)*x); }
vec4 taylorInvSqrt(vec4 r) { return 1.79284291400159 - 0.85373472095314 * r; }
vec2 fade(vec2 t) { return t*t*t*(t*(t*6.0-15.0)+10.0); }

float cnoise(vec2 P) {
	vec4 Pi = floor(P.xyxy) + vec4(0.0, 0.0, 1.0, 1.0);
	vec4 Pf = fract(P.xyxy) - vec4(0.0, 0.0, 1.0, 1.0);
	Pi = mod289(Pi);
	vec4 ix = Pi.xzxz; 
	vec4 iy = Pi.yyww;
	vec4 fx = Pf.xzxz;
	vec4 fy = Pf.yyww;
	vec4 i = permute(permute(ix) + iy);
	vec4 gx = fract(i * (1.0 / seed)) * 2.0 - 1.0;
	vec4 gy = abs(gx) - 0.5;
	vec4 tx = floor(gx + 0.5);
	gx = gx - tx;
	vec2 g00 = vec2(gx.x,gy.x);
	vec2 g10 = vec2(gx.y,gy.y);
	vec2 g01 = vec2(gx.z,gy.z);
	vec2 g11 = vec2(gx.w,gy.w);
	vec4 norm = taylorInvSqrt(vec4(dot(g00, g00), dot(g01, g01), dot(g10, g10), dot(g11, g11)));
	g00 *= norm.x; g01 *= norm.y; g10 *= norm.z; g11 *= norm.w;
	float n00 = dot(g00, vec2(fx.x, fy.x));
	float n10 = dot(g10, vec2(fx.y, fy.y));
	float n01 = dot(g01, vec2(fx.z, fy.z));
	float n11 = dot(g11, vec2(fx.w, fy.w));
	vec2 fade_xy = fade(Pf.xy);
	vec2 n_x = mix(vec2(n00, n01), vec2(n10, n11), fade_xy.x);
	float n_xy = mix(n_x.x, n_x.y, fade_xy.y);
	return layers * n_xy;
}

vec4 getFragColor(float noiseValue) {
	vec4 fragColor;
	fragColor.r = fract(noiseValue);
	fragColor.g = fract(colorWarp1 * fragColor.r);
	fragColor.b = fract(colorWarp2 * fragColor.g);
	fragColor.a = 1.0;
	return fragColor;
}

vec3 getBackground(vec2 uv) {
	if(useImage) {
		return texture(sampler2D(inputImage, texSampler), mod(uv + vec2(TT * 0.1, 0.0), 1.0)).rgb;
	} else {
		return getFragColor(cnoise(vec2(TT + uv.x, uv.y))).rgb;
	}
}

float getShapeDist(vec3 p, int shape) {
	if(shape == 0) return sdSphere(p, shapeScale);
	else if(shape == 1) return sdBox(p, vec3(shapeScale));
	else if(shape == 2) return sdRoundBox(p, vec3(shapeScale), roundness);
	else if(shape == 3) return sdHexPrism(p, vec2(shapeScale, shapeScale * 0.5));
	else return sdTorus(p, vec2(shapeScale, shapeScale * torusThickness));
}

float softShadow(vec3 ro, vec3 rd, float mint, float maxt, float k) {
	float res = 1.0;
	float t = mint;
	for(int i = 0; i < 32; i++) {
		float h = getShapeDist(ro + rd * t, shapeType);
		res = min(res, k * h / t);
		t += clamp(h, 0.02, 0.2);
		if(res < 0.005 || t > maxt) break;
	}
	return clamp(res, 0.0, 1.0);
}

void main() {
	float aspectRatio = RENDERSIZE.x / RENDERSIZE.y;
	vec2 uv = gl_FragCoord.xy / RENDERSIZE.xy;
	vec3 ro = vec3(0.0, 0.0, 5.0 - size);
	vec3 rd = normalize(vec3((-1.0 + 2.0 * uv) * vec2(aspectRatio, 1.0), -1.0));
	
	vec2 t = iShape(ro, rd, shapeType);
	vec3 col;
	
	if(t.x > 0.0) {
		vec3 E = ro + t.x * rd;
		vec3 N = nShape(E, shapeType);
		vec3 L = normalize(light);
		
		// Fresnel effect for glass-like border
		float fresnel = pow(1.0 - max(0.0, dot(-rd, N)), 3.0);
		
		// Reflection
		vec3 reflectColor = vec3(0.0);
		float lambertTerm = dot(N, L);
		if(lambertTerm > 0.0) {
			float w = pow(1.0 - max(0.0, dot(normalize(L + normalize(-E)), normalize(-E))), 5.0);
			reflectColor += (1.0 - w) * pow(max(0.0, dot(reflect(-L, normalize(-E)), normalize(-E))), 100.0);
		}
		
		// Refraction
		vec3 refractionVec = refract(rd, N, refractionIn);
		vec2 t2 = iShape(E + refractionVec * 0.01, refractionVec, shapeType);
		
		if(t2.x > 0.0) {
			E += refractionVec * t2.y;
			N = nShape(E, shapeType);
			refractionVec = refract(refractionVec, N, refractionOut);
		}
		
		vec2 refractUV = vec2(refractionVec.x + uv.x, refractionVec.y + uv.y);
		vec3 bgColor = getBackground(refractUV);
		
		// Border glow gradient
		vec3 borderColor = vec3(0.8, 0.9, 1.0) * borderGlow * fresnel;
		
		// Glass tint
		vec3 glassTint = vec3(0.95, 0.97, 1.0);
		
		// Combine effects
		col = mix(bgColor, reflectColor, reflectColor);
		col = mix(col, glassTint, glassOpacity * (1.0 - fresnel));
		col += borderColor;
	} else {
		col = getBackground(uv);
		
		// Add soft shadow around the shape
		if(shadowStrength > 0.0) {
			float dist = getShapeDist(ro + rd * 10.0, shapeType);
			float shadow = smoothstep(0.0, 0.5, dist / shapeScale);
			shadow = mix(0.7, 1.0, shadow);
			
			// Calculate distance to shape edge for shadow falloff
			vec2 tShadow = iShape(ro, rd, shapeType);
			if(tShadow.x < 0.0) {
				float edgeDist = length(vec2(getShapeDist(ro + rd * 4.0, shapeType)));
				float shadowFactor = smoothstep(shapeScale * 2.5, shapeScale * 0.8, edgeDist);
				shadow = mix(1.0, shadow, shadowFactor * shadowStrength);
				col *= shadow;
			}
		}
	}
	
	fragColor = vec4(col, 1.0);
}