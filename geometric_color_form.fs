/*{
    "DESCRIPTION": "A complex combination of a volumetric vector field and a KIFS fractal tunnel.",
    "CREDIT": "Converted by Gemini - geometric color form by nayk - https://www.shadertoy.com/view/lcSfWV",
    "ISFVSN": "2",
    "CATEGORIES": [
        "Generator",
        "Fractal",
        "3D"
    ],
    "INPUTS": [
        {
            "NAME": "fractalScale",
            "TYPE": "float",
            "MIN": 1.0,
            "MAX": 2.5,
            "DEFAULT": 1.7
        },
        {
            "NAME": "glowIntensity",
            "TYPE": "float",
            "MIN": 1.0,
            "MAX": 20.0,
            "DEFAULT": 10.0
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
    float fractalScale;
    float glowIntensity;
};
#ifdef GL_ES
#endif

// Helper for color palette
#define H(h)(cos((h)*6.3+vec3(0,23,21))*.5+.5)

// --- Volumetric Field Phase ---
const int MAXITER = 42;

vec3 field(vec3 p) {
    p *= .1;
    float f = .1;
    // Domain warping through rotation and fractals
    for (int i = 0; i < 5; i++) {
        // 
        p = p.yzx * mat3(.8, .6, 0, -.6, .8, 0, 0, 0, 1);
        p += vec3(.123 * cos(TIME * 0.021) * float(i), .456 * sin(TIME * 0.021) * float(i), .789) * float(i);
        p = abs(fract(p) - .5);
        p *= 2.0;
        f *= 2.0;
    }
    p *= p;
    return sqrt(p + p.yzx) / f - .002;
}

void main() {
    vec2 C = gl_FragCoord.xy;
    vec4 O = vec4(0.0);
    
    // --- Phase 1: Background Vector Field ---
    // Standardizing coordinate system
    vec3 dir_field = normalize(vec3((C - RENDERSIZE * .5) / RENDERSIZE.x, 1.));
    vec3 pos_field = vec3(1., 1., -TIME);
    vec3 color_accum = vec3(0);
    
    // Raymarching through the field
    for (int i = 0; i < MAXITER; i++) {
        vec3 f_vec = field(pos_field);
        float f_dist = min(min(f_vec.x, f_vec.y), f_vec.z);
        pos_field += dir_field * f_dist;
        color_accum += float(MAXITER - i) / (f_vec + .001);
    }
    // Tone mapping for the field
    vec3 field_result = vec3(1. - 1. / (1. + color_accum * (.09 / float(MAXITER * MAXITER))));
    
    // --- Phase 2: KIFS Fractal Tunnel ---
    // 
    vec3 p, d = normalize(vec3((C * 2. - RENDERSIZE.xy) / RENDERSIZE.y, 1));  
    float g = 0.0;
    
    for(float i = 0.0; i < 70.0; i++) {
        // Combine the background field with the raymarching distance
        p = g * d * field_result;
        
        // Modulo repetition
        float a_mod = 30.0;
        p = mod(p - a_mod, a_mod * 2.0) - a_mod;
        
        float s_scale = 2.0;
        float e_step = 0.0;
        
        // Fractal folding loop
        for(int j = 0; j < 8; j++) {
            p = 0.5 - abs(p);
            // Axis swizzling for symmetry
            if (p.x < p.z) p = p.zyx;
            if (p.z < p.y) p = p.xzy;
            
            e_step = fractalScale + sin(TIME * .001) * .1;
            s_scale *= e_step;
            p = abs(p) * e_step - vec3(30.0, 120.0, 25.0);
        }
        
        // Distance estimation and color accumulation
        // 
        float dist_est = length(p.yz) / s_scale;
        g += dist_est;
        
        O.xyz += mix(vec3(1.0), H(g * 0.1), 0.8) * glowIntensity / (dist_est * 8000.0);
    }
    
    fragColor = vec4(O.xyz, 1.0);
}