/*{
    "CREDIT": "Generated",
    "DESCRIPTION": "Moving distorted lines across the full screen, inspired by Op Art, with a controllable central line color",
    "CATEGORIES": [
        "Generator",
        "Noise & Flow"
    ],
    "INPUTS": [
        {
            "NAME": "lineSpacing",
            "TYPE": "float",
            "MIN": 10.0,
            "MAX": 200.0,
            "DEFAULT": 90.0
        },
        {
            "NAME": "speed",
            "TYPE": "float",
            "MIN": 0.0,
            "MAX": 5.0,
            "DEFAULT": 1.0
        },
        {
            "NAME": "distortionAmount",
            "TYPE": "float",
            "MIN": 0.0,
            "MAX": 1.0,
            "DEFAULT": 0.15
        },
        {
            "NAME": "betweenLineColor",
            "TYPE": "color",
            "DEFAULT": [
                0.0,
                0.0,
                0.0,
                1.0
            ]
        },
        {
            "NAME": "otherLineColor",
            "TYPE": "color",
            "DEFAULT": [
                1.0,
                1.0,
                1.0,
                1.0
            ]
        },
        {
            "NAME": "centralLineColor",
            "TYPE": "color",
            "DEFAULT": [
                1.0,
                0.0,
                0.0,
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
    float lineSpacing;
    float speed;
    float distortionAmount;
    vec4 betweenLineColor;
    vec4 otherLineColor;
    vec4 centralLineColor;
};
void main() {
    // 1. 화면 좌표 정규화 및 16:9 종횡비 보정
    // 16:9 쿼드에 적용해도 원이 타원으로 찌그러지지 않도록 RENDERSIZE를 사용합니다.
    vec2 st = fragUV;
    vec2 uv = st - 0.5;
    uv.x *= RENDERSIZE.x / RENDERSIZE.y;

    // 2. 원형 마스크 제거 (이전 코드의 #2 섹션 삭제)

    // 3. 라인 왜곡(Distortion) 및 움직임 생성
    // TIME 변수를 사용하여 시간이 지남에 따라 파동이 서서히 변하도록 합니다.
    float wave = sin(uv.y * 12.0 - TIME * speed) * 0.5 + 
                 cos(uv.y * 4.0 + uv.x * 3.0 + TIME * (speed * 0.5)) * 0.5;

    // X축 좌표를 파동에 따라 왜곡시킵니다.
    float distortedX = uv.x + wave * distortionAmount;

    // 4. 라인 패턴 생성 (사인파를 활용하여 간격 조절)
    // 원본 이미지의 날카로운 Zebra stripe 효과를 위해 linePhase와 sin을 분리하여 계산합니다.
    float linePhase = distortedX * lineSpacing;
    float lineVal = sin(linePhase);

    // 선의 경계를 원본 이미지처럼 날카롭게 만듭니다.
    float sharpLines = smoothstep(-0.05, 0.05, lineVal);

    // 5. 정중앙 라인 식별 및 색상 적용
    // 정중앙의 라인은 linePhase가 0에서 PI 사이인 구간입니다.
    const float PI = 3.14159265359;
    
    // 중앙 라인 마스크를 생성합니다. (0.0에서 PI 사이일 때 1.0)
    // distortionAmount에 따라 중앙 라인의 위치와 형태가 미세하게 변합니다.
    float isCentralLineRange = step(0.0, linePhase) * step(linePhase, PI);

    // 이 마스크를 사용하여 '기타 라인 색상'과 '중앙 라인 색상'을 섞습니다.
    vec4 currentLineColor = mix(otherLineColor, centralLineColor, isCentralLineRange);

    // 6. 최종 색상 합성
    // '라인 사이 색상'과 '현재 라인 색상'을 sharpLines 마스크에 따라 섞습니다.
    // 마스크가 제거되어 패턴이 화면 가득 그려집니다.
    vec4 finalColor = mix(betweenLineColor, currentLineColor, sharpLines);

    fragColor = finalColor;
}