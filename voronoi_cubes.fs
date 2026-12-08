/*{
    "CREDIT": "by mojovideotech",
    "DESCRIPTION": "",
    "CATEGORIES": [
        "Generator",
        "Pattern",
        "3D Worlds"
    ],
    "INPUTS": [
        {
            "NAME": "scramble_X",
            "TYPE": "float",
            "DEFAULT": 10.0,
            "MIN": 1.0,
            "MAX": 500.0,
            "LABEL": "scramble X"
        },
        {
            "NAME": "scramble_Y",
            "TYPE": "float",
            "DEFAULT": 100.0,
            "MIN": 1.0,
            "MAX": 500.0,
            "LABEL": "scramble Y"
        },
        {
            "NAME": "seed1",
            "TYPE": "float",
            "DEFAULT": 155,
            "MIN": 34,
            "MAX": 233
        },
        {
            "NAME": "seed2",
            "TYPE": "float",
            "DEFAULT": 377,
            "MIN": 89,
            "MAX": 987
        },
        {
            "NAME": "scale",
            "TYPE": "float",
            "DEFAULT": 10.0,
            "MIN": 0.0,
            "MAX": 20.0
        },
        {
            "NAME": "rate",
            "TYPE": "float",
            "DEFAULT": 1.0,
            "MIN": 0.1,
            "MAX": 3.0
        },
        {
            "NAME": "C",
            "TYPE": "float",
            "DEFAULT": 2.0,
            "MIN": 0.0,
            "MAX": 3.0
        },
        {
            "NAME": "M",
            "TYPE": "float",
            "DEFAULT": 1.0,
            "MIN": 0.0,
            "MAX": 3.0
        },
        {
            "NAME": "Y",
            "TYPE": "float",
            "DEFAULT": 0.5,
            "MIN": 0.0,
            "MAX": 7.0
        },
        {
            "NAME": "Sat",
            "TYPE": "float",
            "DEFAULT": 2.2,
            "MIN": 0.0,
            "MAX": 3.0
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
    float scramble_X;
    float scramble_Y;
    float seed1;
    float seed2;
    float scale;
    float rate;
    float C;
    float M;
    float Y;
    float Sat;
};

#define scramble vec2(scramble_X, scramble_Y)
////////////////////////////////////////////////////////////////////
// VoronoiCubes  by mojovideotech
//
// based on :
// shadertoy.com/\MdSGRc
// glslsandbox.com\/e#47085.0
//
// License Creative Commons Attribution-NonCommercial-ShareAlike 3.0
////////////////////////////////////////////////////////////////////


#ifdef GL_ES
#endif

#extension GL_OES_standard_derivatives : enable


#define    c30    0.866025       // cos 30
#define    twpi   6.283185       // two pi, 2*pi

float n1(float n) { return fract(sin(n) * seed1 + seed2); }

vec2 n2(vec2 n) { return fract(sin(n) * seed1 * seed2); }

vec2  n3(vec2  p) { 
	p = vec2(dot(p, n2(vec2(seed1, seed2))), dot(p, vec2(seed2, seed1))); 
	return n2(p); }

vec4 voronoi( in vec2 x, float mode ) {
    vec2 n = floor(x), f = fract(x);
    vec3 m = vec3(8.0);
	float m2 = 0.0;	
    for( int j=-2; j<=2; j++ )
    for( int i=-2; i<=2; i++ ) {
        vec2 g = vec2( float(i),float(j));
        vec2 o = n3( n + g );
        o = 0.5 + 0.5 * sin((TIME*rate) + twpi * o);
		vec2 r = g - f + o;
		vec2 d0 = vec2( sqrt(dot(r,r)), 1.0 );
		vec2 d2 = vec2( max(abs(r.x) * c30 + r.y * 0.5, -r.y), 
				        step(0.0, 0.5 * abs(r.x) + c30 * r.y) * (1.0 + step(0.0, r.x)));
    	vec2 d = mix( d2, d0, fract(mode));
        if( d.x<m.x ) {
			m2 = m.x;
            m.x = d.x;
            m.y = n1( dot(n + g, scramble));
			m.z = d.y;
        }
		else if( d.x<m2 ) {	m2 = d.x; }
    }
    return vec4( m, m2-m.x );
}

void main( void ) 
{
	float mode = mod(TIME / 5.0, 3.0);
	mode = floor(mode) + smoothstep(0.8, 1.0, fract(mode));
    vec2 p = gl_FragCoord.xy/RENDERSIZE.xx;
    vec4 c = voronoi((24.0 - scale) * p, 2.0);
    vec3 col = 0.5 + 0.95 * sin(c.y * Sat + vec3(C, M, Y));
    col *= sqrt(clamp(1.0 - c.x, 0.0, 1.0));
	col *= clamp(0.5 + (1.0 - c.z / 2.0) * 0.2, 0.0, 1.0);
    fragColor = vec4( col, 1.0 );
}