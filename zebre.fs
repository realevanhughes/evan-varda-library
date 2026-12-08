/*{
    "CREDIT": "Joseph Fiola",
    "DESCRIPTION": "zebre wave gen",
    "ISFVSN": "2.0",
    "CATEGORIES": [
        "Generator",
        "Noise & Flow"
    ],
    "INPUTS": [
        {"NAME": "lineScale", "TYPE": "float", "DEFAULT": 2.0, "MIN": 0.0005, "MAX": 10.0},
        {"NAME": "harmonic", "TYPE": "float", "DEFAULT": 2.0, "MIN": 0.0, "MAX": 200.0},
        {"NAME": "lineOffsetSpeed", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 100.0},
        {"NAME": "brightness", "TYPE": "float", "DEFAULT": 1.5, "MIN": 0.1, "MAX": 10.0},
        {"NAME": "contrast", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 0.5},
        {"NAME": "contrastShift", "TYPE": "float", "DEFAULT": 0.0, "MIN": -0.5, "MAX": 0.5},
        {"NAME": "randomMultiply", "TYPE": "float", "DEFAULT": 43758.5453, "MIN": 0.0, "MAX": 50000.0},
        {"NAME": "randomAmtX", "TYPE": "float", "DEFAULT": 12.9898, "MIN": 0.0, "MAX": 100.0},
        {"NAME": "randomAmtY", "TYPE": "float", "DEFAULT": 78.233, "MIN": 0.0, "MAX": 100.0},
        {"NAME": "originX", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0},
        {"NAME": "originY", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0},
        {"NAME": "xyStretchX", "TYPE": "float", "DEFAULT": 6.0, "MIN": 0.0, "MAX": 100.0},
        {"NAME": "xyStretchY", "TYPE": "float", "DEFAULT": 3.0, "MIN": 0.0, "MAX": 100.0},
        {"NAME": "xyNoiseFactorX", "TYPE": "float", "DEFAULT": 10.0, "MIN": 0.0, "MAX": 100.0},
        {"NAME": "xyNoiseFactorY", "TYPE": "float", "DEFAULT": 12.0, "MIN": 0.0, "MAX": 100.0}
    ]
}*/

#version 450

layout(location = 0) out vec4 fragColor;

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
    float lineScale;
    float harmonic;
    float lineOffsetSpeed;
    float brightness;
    float contrast;
    float contrastShift;
    float randomMultiply;
    float randomAmtX;
    float randomAmtY;
    float originX;
    float originY;
    float xyStretchX;
    float xyStretchY;
    float xyNoiseFactorX;
    float xyNoiseFactorY;
};

#define randomAmt vec2(randomAmtX, randomAmtY)
#define origin vec2(originX, originY)
#define xyStretch vec2(xyStretchX, xyStretchY)
#define xyNoiseFactor vec2(xyNoiseFactorX, xyNoiseFactorY)

float random(in vec2 st) {
    return fract(sin(dot(st, randomAmt)) * randomMultiply);
}

float noise(vec2 st) {
    vec2 i = floor(st);
    vec2 f = fract(st);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(
        mix(random(i + vec2(0.0, 0.0)), random(i + vec2(1.0, 0.0)), u.x),
        mix(random(i + vec2(0.0, 1.0)), random(i + vec2(1.0, 1.0)), u.x),
        u.y
    );
}

mat2 rotate2d(float angle) {
    return mat2(
        cos(angle * xyNoiseFactor.x), -sin(angle),
        sin(angle * xyNoiseFactor.y), cos(angle)
    );
}

float lines(in vec2 pos, float b) {
    pos *= lineScale;
    return smoothstep(
        0.0, 0.5 + b * 0.5,
        abs(sin(pos.x * 3.1415) + b * 2.0) * brightness
    );
}

void main() {
    vec2 st = gl_FragCoord.xy / RENDERSIZE.xy;
    st -= origin;
    st.y *= RENDERSIZE.y / RENDERSIZE.x;

    vec2 pos = st.yx * xyStretch;
    float pattern = pos.x;

    pos = rotate2d(noise(pos)) * pos * harmonic
        + vec2(TIME * lineOffsetSpeed);

    pattern = lines(pos, 0.5);
    pattern += smoothstep(
        contrast + contrastShift,
        1.0 - contrast + contrastShift,
        pattern
    );

    fragColor = vec4(vec3(pattern), 1.0);
}
