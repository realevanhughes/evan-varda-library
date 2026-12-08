/*{
    "CREDIT": "by axiomcrux",
    "DESCRIPTION": "",
    "CATEGORIES": [
        "Generator",
        "Pattern"
    ],
    "INPUTS": [
        {
            "NAME": "scale",
            "TYPE": "float",
            "DEFAULT": 0.5
        },
        {
            "NAME": "colorInput",
            "TYPE": "color",
            "DEFAULT": [
                1.0,
                1.0,
                1.0,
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
    float scale;
    vec4 colorInput;
};
void main() {
// Created by inigo quilez - iq/2014
// License Creative Commons Attribution-NonCommercial-ShareAlike 3.0 Unported License.

    vec2  px = (fragUV-0.5)*64.*scale;
    float id = 0.5 + 0.5*cos(TIME + sin(dot(floor(px+0.5),vec2(113.1,17.81)))*43758.545);
    vec3  co = 0.5 + 0.5*cos(TIME + 3.5*id + vec3(0.0,1.57,3.14) );
    vec2  pa = smoothstep( 0.0, 0.2, id*(0.5 + 0.5*cos(6.2831*px)) );
    
    fragColor = vec4( co*pa.x*pa.y, 1.0 )*colorInput;
}
