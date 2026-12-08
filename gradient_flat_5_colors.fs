/*{
    "ISFVSN": "2.0",
    "DESCRIPTION": "Organic flowing color blob bands with color controls",
    "CREDIT": "ChatGPT",
    "CATEGORIES": [
        "Generator",
        "Noise & Flow"
    ],
    "INPUTS": [
        {
            "NAME": "Scale",
            "TYPE": "float",
            "DEFAULT": 3.0,
            "MIN": 0.5,
            "MAX": 10.0
        },
        {
            "NAME": "Warp",
            "TYPE": "float",
            "DEFAULT": 0.6,
            "MIN": 0.0,
            "MAX": 3.0
        },
        {
            "NAME": "Speed",
            "TYPE": "float",
            "DEFAULT": 0.4,
            "MIN": 0.0,
            "MAX": 5.0
        },
        {
            "NAME": "Bands",
            "TYPE": "float",
            "DEFAULT": 5.0,
            "MIN": 2.0,
            "MAX": 10.0
        },
        {
            "NAME": "Rotate",
            "TYPE": "float",
            "DEFAULT": 0.0,
            "MIN": 0.0,
            "MAX": 6.28318
        },
        {
            "NAME": "Color1",
            "TYPE": "color",
            "DEFAULT": [
                0.41,
                0.78,
                0.63,
                1.0
            ]
        },
        {
            "NAME": "Color2",
            "TYPE": "color",
            "DEFAULT": [
                0.67,
                0.39,
                0.7,
                1.0
            ]
        },
        {
            "NAME": "Color3",
            "TYPE": "color",
            "DEFAULT": [
                0.95,
                0.91,
                0.34,
                1.0
            ]
        },
        {
            "NAME": "Color4",
            "TYPE": "color",
            "DEFAULT": [
                0.85,
                0.46,
                0.48,
                1.0
            ]
        },
        {
            "NAME": "Color5",
            "TYPE": "color",
            "DEFAULT": [
                0.92,
                0.92,
                0.68,
                1.0
            ]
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
    float Scale;
    float Warp;
    float Speed;
    float Bands;
    float Rotate;
    vec4 Color1;
    vec4 Color2;
    vec4 Color3;
    vec4 Color4;
    vec4 Color5;
};
#ifdef GL_ES
#endif

// Rotation matrix
mat2 rot(float a){
    float s = sin(a);
    float c = cos(a);
    return mat2(c,-s,s,c);
}

// Global animated time
float animTime(){
    return TIME * Speed;
}

// Smooth field
float field(vec2 p) {

    float t = animTime();

    float n =
        sin(p.x * 1.2 + t) +
        sin(p.y * 1.7 - t*1.2) +
        sin((p.x + p.y) * 1.1 + t*0.7);

    return n;
}

void main() {

    vec2 uv = fragUV;

    uv -= 0.5;
    uv *= rot(Rotate);
    uv *= Scale;

    float t = animTime();

    // Domain warp
    float warp1 = sin(uv.y * 2.0 + t) * Warp;
    float warp2 = cos(uv.x * 2.0 - t * 1.3) * Warp;

    uv.x += warp1;
    uv.y += warp2;

    float f = field(uv);

    // Normalize
    f = f * 0.5 + 0.5;

    float band = floor(f * Bands) / Bands;

    vec3 col;

    // User color palette
    if (band < 0.2)
        col = Color1.rgb;
    else if (band < 0.4)
        col = Color2.rgb;
    else if (band < 0.6)
        col = Color3.rgb;
    else if (band < 0.8)
        col = Color4.rgb;
    else
        col = Color5.rgb;

    fragColor = vec4(col, 1.0);
}