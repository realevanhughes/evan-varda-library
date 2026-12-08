/*{
    "DESCRIPTION": "Mouse-controlled rotating metaballs with dynamic lighting",
    "CREDIT": "shellderr '23, ISF adaptation by Igor Molochevski",
    "VSN": "1.3",
    "CATEGORIES": [
        "Generator",
        "3D"
    ],
    "INPUTS": [
        {
            "NAME": "mouse_X",
            "TYPE": "float",
            "DEFAULT": 0.5,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "mouse X"
        },
        {
            "NAME": "mouse_Y",
            "TYPE": "float",
            "DEFAULT": 0.5,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "mouse Y"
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
    float mouse_X;
    float mouse_Y;
};

#define mouse vec2(mouse_X, mouse_Y)
#define max_steps 26
#define epsilon 0.016
#define num 6

mat3 rotation_matrix(vec2 angles) {
    float cx = cos(angles.x);
    float sx = sin(angles.x);
    float cy = cos(angles.y);
    float sy = sin(angles.y);
    
    return mat3(
        cy, sy*sx, sy*cx,
        0,    cx,   -sx,
        -sy, cy*sx, cy*cx
    );
}

vec3 metaball_position(float id) {
    float t = id * 88.0 + TIME * 1.1;
    return 0.7 * vec3(
        sin(t*1.2) * cos(t*0.82),
        cos(6.0 + t*0.9) * sin(9.0 + t*1.15),
        sin(12.0 + t*0.7) * cos(22.0 + t*1.33)
    );
}

float smooth_min(float a, float b, float k) {
    float h = clamp(0.5 + 0.5*(b-a)/k, 0.0, 1.0);
    return mix(b, a, h) - k*h*(1.0-h);
}

float scene_distance(vec3 p, vec3 balls[num]) {
    float dist = 1e6;
    for(int i = 0; i < num; i++) {
        dist = smooth_min(dist, length(p - 1.2*balls[i]), 0.68);
    }
    return dist - 0.24;
}

vec3 calculate_normal(vec3 p, vec3 balls[num]) {
    const vec2 k = vec2(1, -1);
    return normalize(
        k.xyy * scene_distance(p + k.xyy*0.0001, balls) +
        k.yyx * scene_distance(p + k.yyx*0.0001, balls) +
        k.yxy * scene_distance(p + k.yxy*0.0001, balls) +
        k.xxx * scene_distance(p + k.xxx*0.0001, balls)
    );
}

vec3 lighting(vec3 p, vec3 balls[num]) {
    vec3 n = calculate_normal(p, balls);
    
    // Key light
    vec3 key_dir = normalize(vec3(0.4, 0.7, -0.3));
    float key = pow(clamp(dot(n, key_dir), 0.0, 1.0), 2.2);
    
    // Fill light
    vec3 fill_dir = normalize(vec3(-0.2, 0.5, 0.1));
    float fill = pow(clamp(dot(n, fill_dir), 0.0, 1.0), 2.0);
    
    // Rim light
    vec3 view_dir = normalize(vec3(0, 0, -1));
    float rim = pow(1.0 - clamp(dot(n, view_dir), 0.0, 1.0), 3.0);
    
    return key * vec3(0.4, 0.6, 1.0) +
           fill * vec3(0.7, 0.7, 0.9) +
           rim * vec3(0.8, 0.3, 0.6);
}

vec3 trace_rays(vec3 origin, vec3 dir, vec3 balls[num]) {
    vec3 p = origin;
    for(int i = 0; i < max_steps; i++) {
        float dist = scene_distance(p, balls);
        if(dist < epsilon) {
            return lighting(p, balls);
        }
        p += dist * dir;
    }
    return vec3(0.4, 0.6, 1.0) * (0.9 - length(p.xy)*0.4);
}

void main() {
    // Mouse-controlled rotation
    vec2 mouse_uv = (mouse/RENDERSIZE.xy) * 2.0 - 1.0;
    mat3 rot = rotation_matrix(mouse_uv * 3.1416);
    
    // Screen coordinates
    vec2 uv = (2.0 * gl_FragCoord.xy - RENDERSIZE.xy) / RENDERSIZE.y;
    
    // Setup metaballs
    vec3 balls[num];
    for(int i = 0; i < num; i++) {
        balls[i] = metaball_position(float(i+1));
    }
    
    // Ray setup with rotation
    vec3 ray_origin = vec3(0, 0, -2.2);
    vec3 ray_dir = rot * normalize(vec3(uv * 0.7, 1.0));
    
    vec3 color = trace_rays(ray_origin, ray_dir, balls);
    fragColor = vec4(1.25 * color, 1.0);
}
