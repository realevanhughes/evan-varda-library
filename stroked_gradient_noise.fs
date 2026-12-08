/*{
    "ISFVSN": "2.0",
    "DESCRIPTION": "Retro organic blob bands with vintage print contour",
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
            "DEFAULT": 0.35,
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
            "NAME": "StrokeThickness",
            "TYPE": "float",
            "DEFAULT": 0.035,
            "MIN": 0.0,
            "MAX": 0.2
        },
        {
            "NAME": "InkVariation",
            "TYPE": "float",
            "DEFAULT": 0.6,
            "MIN": 0.0,
            "MAX": 2.0
        },
        {
            "NAME": "PrintWobble",
            "TYPE": "float",
            "DEFAULT": 0.15,
            "MIN": 0.0,
            "MAX": 1.0
        },
        {
            "NAME": "StrokeOpacity",
            "TYPE": "float",
            "DEFAULT": 1.0,
            "MIN": 0.0,
            "MAX": 1.0
        },
        {
            "NAME": "StrokeColor",
            "TYPE": "color",
            "DEFAULT": [
                0.42,
                0.42,
                0.42,
                1.0
            ]
        },
        {
            "NAME": "Color1",
            "TYPE": "color",
            "DEFAULT": [
                0.95,
                0.88,
                0.75,
                1.0
            ]
        },
        {
            "NAME": "Color2",
            "TYPE": "color",
            "DEFAULT": [
                0.93,
                0.65,
                0.72,
                1.0
            ]
        },
        {
            "NAME": "Color3",
            "TYPE": "color",
            "DEFAULT": [
                0.98,
                0.49,
                0.13,
                1.0
            ]
        },
        {
            "NAME": "Color4",
            "TYPE": "color",
            "DEFAULT": [
                0.97,
                0.82,
                0.29,
                1.0
            ]
        },
        {
            "NAME": "Color5",
            "TYPE": "color",
            "DEFAULT": [
                0.45,
                0.72,
                0.7,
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
    float StrokeThickness;
    float InkVariation;
    float PrintWobble;
    float StrokeOpacity;
    vec4 StrokeColor;
    vec4 Color1;
    vec4 Color2;
    vec4 Color3;
    vec4 Color4;
    vec4 Color5;
};
#ifdef GL_ES
#endif

//--------------------------------
// Rotation
//--------------------------------
mat2 rot(float a){
    float s = sin(a);
    float c = cos(a);
    return mat2(c,-s,s,c);
}

float ttime(){
    return TIME * Speed;
}

//--------------------------------
// Organic noise (cheap + stable)
//--------------------------------
float inkNoise(vec2 p){
    return sin(p.x*3.1)+sin(p.y*2.7)+sin((p.x+p.y)*2.3);
}

//--------------------------------
// Base field
//--------------------------------
float field(vec2 p){

    float t = ttime();

    return
        sin(p.x*1.2+t) +
        sin(p.y*1.7-t*1.2) +
        sin((p.x+p.y)*1.1+t*0.7);
}

void main(){

    vec2 uv = fragUV;

    uv -= 0.5;
    uv *= rot(Rotate);
    uv *= Scale;

    float t = ttime();

    //--------------------------------
    // Vintage print wobble
    //--------------------------------
    uv += PrintWobble *
          vec2(
            sin(uv.y*4.0+t),
            cos(uv.x*4.0-t)
          ) * 0.05;

    //--------------------------------
    // Flow warp
    //--------------------------------
    uv.x += sin(uv.y*2.0+t)*Warp;
    uv.y += cos(uv.x*2.0-t*1.3)*Warp;

    float f = field(uv);
    f = f*0.5 + 0.5;

    float scaled = f * Bands;
    float bandIndex = floor(scaled);
    float bandFrac = fract(scaled);

    //--------------------------------
    // Ink thickness variation
    //--------------------------------
    float pressure =
        inkNoise(uv*1.5+t) * 0.5 + 0.5;

    float thickness =
        StrokeThickness *
        mix(1.0, pressure, InkVariation);

    //--------------------------------
    // Anti-aliased contour
    //--------------------------------
    float px =
        1.0 / min(RENDERSIZE.x,RENDERSIZE.y);

    float distEdge = abs(bandFrac-0.5);

    float strokeMask =
        smoothstep(
            thickness+px,
            thickness-px,
            distEdge
        );

    //--------------------------------
    // Colors
    //--------------------------------
    vec3 col;

    if (bandIndex < 1.0) col = Color1.rgb;
    else if (bandIndex < 2.0) col = Color2.rgb;
    else if (bandIndex < 3.0) col = Color3.rgb;
    else if (bandIndex < 4.0) col = Color4.rgb;
    else col = Color5.rgb;

    //--------------------------------
    // Print contour blend
    //--------------------------------
    col = mix(
        col,
        StrokeColor.rgb,
        strokeMask * StrokeOpacity
    );

    fragColor = vec4(col,1.0);
}