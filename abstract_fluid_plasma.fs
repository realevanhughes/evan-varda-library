/*{
    "DESCRIPTION": "Abstract Fluid Plasma with Chromatic Aberration",
    "CREDIT": "Custom ISF for VDMX",
    "ISFVSN": "2",
    "INPUTS": [
        {
            "NAME": "speed",
            "TYPE": "float",
            "DEFAULT": 0.4,
            "MIN": 0.0,
            "MAX": 2.0
        },
        {
            "NAME": "scale",
            "TYPE": "float",
            "DEFAULT": 2.5,
            "MIN": 0.5,
            "MAX": 10.0
        },
        {
            "NAME": "intensity",
            "TYPE": "float",
            "DEFAULT": 1.2,
            "MIN": 0.0,
            "MAX": 3.0
        }
    ],
    "CATEGORIES": [
            "Generator"
    ],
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
    float speed;
    float scale;
    float intensity;
};
// Функции Simplex Noise
vec3 mod289(vec3 x) { return x - floor(x * (1.0 / 289.0)) * 289.0; }
vec2 mod289(vec2 x) { return x - floor(x * (1.0 / 289.0)) * 289.0; }
vec3 permute(vec3 x) { return mod289(((x*34.0)+1.0)*x); }

float snoise(vec2 v) {
    const vec4 C = vec4(0.211324865405187, 0.366025403784439,
                       -0.577350269189626, 0.024390243902439);
    vec2 i  = floor(v + dot(v, C.yy));
    vec2 x0 = v - i + dot(i, C.xx);
    vec2 i1 = (x0.x > x0.y) ? vec2(1.0, 0.0) : vec2(0.0, 1.0);
    vec4 x12 = x0.xyxy + C.xxzz;
    x12.xy -= i1;
    i = mod289(i);
    vec3 p = permute(permute(i.y + vec3(0.0, i1.y, 1.0))
                           + i.x + vec3(0.0, i1.x, 1.0));
    vec3 m = max(0.5 - vec3(dot(x0,x0), dot(x12.xy,x12.xy),
                            dot(x12.zw,x12.zw)), 0.0);
    m = m*m;
    m = m*m;
    vec3 x = 2.0 * fract(p * C.www) - 1.0;
    vec3 h = abs(x) - 0.5;
    vec3 ox = floor(x + 0.5);
    vec3 a0 = x - ox;
    m *= 1.79284291400159 - 0.85373472095314 * (a0*a0 + h*h);
    vec3 g;
    g.x = a0.x * x0.x + h.x * x0.y;
    g.yz = a0.yz * x12.xz + h.yz * x12.yw;
    return 130.0 * dot(m, g);
}

void main() {
    // ПРАВИЛЬНЫЙ способ получения нормализованных координат в ISF:
    vec2 uv = gl_FragCoord.xy / RENDERSIZE;
    vec2 p = uv * scale;
    
    // Встроенная переменная времени ISF
    float t = TIME * speed;
    
    // Многослойный noise для создания органичных форм
    float n1 = snoise(p * 2.0 + vec2(t * 0.3, t * 0.2));
    float n2 = snoise(p * 3.0 - vec2(t * 0.2, t * 0.4));
    float n3 = snoise(p * 4.0 + vec2(t * 0.5, -t * 0.3));
    
    // Комбинирование noise для создания эффекта "капель"
    float metaball = 0.0;
    metaball += smoothstep(0.3, 0.7, n1) * 0.5;
    metaball += smoothstep(0.4, 0.8, n2) * 0.3;
    metaball += smoothstep(0.5, 0.9, n3) * 0.2;
    
    // Цветовые каналы с хроматической аберрацией
    float red = snoise(p * 2.5 + vec2(t * 0.4 + 0.1, t * 0.3));
    float green = snoise(p * 2.5 + vec2(t * 0.4, t * 0.3));
    float blue = snoise(p * 2.5 + vec2(t * 0.4 - 0.1, t * 0.3));
    
    vec3 color = vec3(0.0);
    
    // Синий канал (основной)
    color.b = smoothstep(0.2, 0.8, blue) * metaball * intensity;
    
    // Зеленый канал
    color.g = smoothstep(0.3, 0.9, green) * metaball * intensity * 0.8;
    
    // Красный канал
    color.r = smoothstep(0.4, 1.0, red) * metaball * intensity * 0.6;
    
    // Добавление желтого свечения
    float yellow = smoothstep(0.5, 0.9, (red + green) * 0.5) * metaball;
    color.r += yellow * 0.4;
    color.g += yellow * 0.4;
    
    // Эффект общего свечения и гамма-коррекция
    color *= 1.5;
    color = pow(color, vec3(0.8));
    
    fragColor = vec4(color, 1.0);
}