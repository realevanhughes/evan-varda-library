/*{
    "CREDIT": "by mojovideotech",
    "DESCRIPTION": "based on http://glslsandbox.com/e#42684.2",
    "CATEGORIES": [
        "Generator",
        "Pattern"
    ],
    "INPUTS": [
        {
            "NAME": "scale",
            "TYPE": "float",
            "DEFAULT": 1.5,
            "MIN": 0.25,
            "MAX": 5.0
        },
        {
            "NAME": "rate",
            "TYPE": "float",
            "DEFAULT": 0.5,
            "MIN": -2.0,
            "MAX": 2.0
        },
        {
            "NAME": "loops",
            "TYPE": "float",
            "DEFAULT": 7.0,
            "MIN": 1.0,
            "MAX": 16.0
        },
        {
            "NAME": "phase",
            "TYPE": "float",
            "DEFAULT": 0.5,
            "MIN": 0.001,
            "MAX": 0.999
        },
        {
            "NAME": "rot",
            "TYPE": "bool",
            "DEFAULT": false
        },
        {
            "NAME": "sparse",
            "TYPE": "bool",
            "DEFAULT": true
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
    float rate;
    float loops;
    float phase;
    bool rot;
    bool sparse;
};
////////////////////////////////////////////////////////////
// TwistyColoredBars  by mojovideotech
//
// based on :
// Twisting Bars  by @hintz
// glslsandbox.com/\e#42684.4
//
// Creative Commons Attribution-NonCommercial-ShareAlike 3.0
////////////////////////////////////////////////////////////


void main()
{
	vec2 o = ((gl_FragCoord.xy - RENDERSIZE.xy/2.0)*scale)/RENDERSIZE.y;
	if (rot) o.xy = o.yx; 
	float T = TIME * rate, p = 0.5+floor(5.0*o.x), q;
	if (sparse) q = 0.4; 
		else q = 0.2; 
	o.x = mod(o.x, q) - 0.1;
	o.y+=p;
	vec4 s = 0.1*cos(1.6*vec4(0,1,2,3)+p*phase*T+sin(o.y*loops+p*loops+cos(T))),
	e = s.yzwx, 
	f = min(o.x-s,e-o.x);
	fragColor = dot(clamp(-1.0+f*RENDERSIZE.y,0.0,1.0),28.0*(s-e))*(s-0.22)+f*0.5;
}