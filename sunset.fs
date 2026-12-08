/*{
    "DESCRIPTION": "Mountain silhouettes at golden hour with configurable peaks and atmosphere",
    "CREDIT": "Claude",
    "ISFVSN": "2",
    "CATEGORIES": [
        "Generator",
        "Simulation"
    ],
    "INPUTS": [
        {
            "NAME": "numMountains",
            "TYPE": "float",
            "DEFAULT": 4,
            "MIN": 1,
            "MAX": 8,
            "LABEL": "Number of Layers"
        },
        {
            "NAME": "peakFrequency",
            "TYPE": "float",
            "DEFAULT": 3.0,
            "MIN": 1.0,
            "MAX": 10.0,
            "LABEL": "Peak Frequency"
        },
        {
            "NAME": "peakSharpness",
            "TYPE": "float",
            "DEFAULT": 0.5,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Peak Sharpness"
        },
        {
            "NAME": "jaggedness",
            "TYPE": "float",
            "DEFAULT": 0.3,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Jaggedness"
        },
        {
            "NAME": "baseHeight",
            "TYPE": "float",
            "DEFAULT": 0.3,
            "MIN": 0.1,
            "MAX": 0.6,
            "LABEL": "Base Height"
        },
        {
            "NAME": "heightVariation",
            "TYPE": "float",
            "DEFAULT": 0.25,
            "MIN": 0.05,
            "MAX": 0.5,
            "LABEL": "Height Variation"
        },
        {
            "NAME": "sunPosition",
            "TYPE": "float",
            "DEFAULT": 0.15,
            "MIN": 0.0,
            "MAX": 0.4,
            "LABEL": "Sun Height"
        },
        {
            "NAME": "sunHorizontal",
            "TYPE": "float",
            "DEFAULT": 0.7,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Sun Horizontal"
        },
        {
            "NAME": "atmosphereDensity",
            "TYPE": "float",
            "DEFAULT": 0.5,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Atmosphere Density"
        },
        {
            "NAME": "animate",
            "TYPE": "bool",
            "DEFAULT": false,
            "LABEL": "Animate Sun"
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
    float numMountains;
    float peakFrequency;
    float peakSharpness;
    float jaggedness;
    float baseHeight;
    float heightVariation;
    float sunPosition;
    float sunHorizontal;
    float atmosphereDensity;
    bool animate;
};
// Optimized hash function - single computation
float hash(float n) {
    return fract(sin(n) * 43758.5453123);
}

// Optimized 1D noise using mix instead of smoothstep for performance
float noise1D(float x) {
    float i = floor(x);
    float f = fract(x);
    // Cubic interpolation (cheaper than smoothstep in some GPUs)
    float u = f * f * (3.0 - 2.0 * f);
    return mix(hash(i), hash(i + 1.0), u);
}

// Fractional Brownian Motion - optimized with early amplitude cutoff
float fbm(float x, float sharpness, float jaggedAmount) {
    float value = 0.0;
    float amplitude = 0.5;
    float frequency = 1.0;
    
    // Base layer - smooth mountains
    value += noise1D(x * frequency) * amplitude;
    
    // Add detail layers based on jaggedness (skip if jaggedAmount is low)
    if (jaggedAmount > 0.1) {
        amplitude *= 0.5;
        frequency *= 2.0;
        value += noise1D(x * frequency) * amplitude * jaggedAmount;
        
        if (jaggedAmount > 0.3) {
            amplitude *= 0.5;
            frequency *= 2.0;
            value += noise1D(x * frequency) * amplitude * jaggedAmount;
        }
    }
    
    // Apply sharpness via power function
    // sharpness 0 = rounded, sharpness 1 = sharp peaks
    float sharpPower = mix(1.0, 0.5, sharpness);
    return pow(value, sharpPower);
}

// Generate mountain height at x position for a specific layer
float mountainHeight(float x, float layer, float totalLayers) {
    // Layer-specific offset for variation
    float layerOffset = layer * 17.31;
    float layerScale = 1.0 + layer * 0.3;
    
    // Calculate height using fbm
    float freq = peakFrequency * layerScale;
    float h = fbm(x * freq + layerOffset, peakSharpness, jaggedness);
    
    // Scale and position based on layer (back layers are taller, front layers shorter)
    float layerRatio = layer / totalLayers;
    float maxH = baseHeight + heightVariation * (1.0 - layerRatio * 0.5);
    float minH = baseHeight * (0.3 + layerRatio * 0.4);
    
    return mix(minH, maxH, h);
}

void main() {
    vec2 uv = gl_FragCoord.xy / RENDERSIZE.xy;
    
    // Sun position (optionally animated)
    float sunY = sunPosition;
    float sunX = sunHorizontal;
    if (animate) {
        sunY = 0.15 + 0.1 * sin(TIME * 0.1);
        sunX = 0.3 + 0.4 * (0.5 + 0.5 * sin(TIME * 0.05));
    }
    vec2 sunPos = vec2(sunX, sunY);
    
    // === SKY GRADIENT (Golden Hour) ===
    // Vertical gradient from warm horizon to cooler sky
    vec3 skyTop = vec3(0.15, 0.25, 0.45);      // Deep blue
    vec3 skyMid = vec3(0.95, 0.55, 0.25);       // Orange
    vec3 skyHorizon = vec3(1.0, 0.85, 0.5);     // Warm yellow
    
    float skyGrad = uv.y;
    vec3 skyColor;
    if (skyGrad < 0.3) {
        skyColor = mix(skyHorizon, skyMid, skyGrad / 0.3);
    } else {
        skyColor = mix(skyMid, skyTop, (skyGrad - 0.3) / 0.7);
    }
    
    // === SUN ===
    float distToSun = length(uv - sunPos);
    
    // Sun disc
    float sunDisc = 1.0 - smoothstep(0.03, 0.035, distToSun);
    vec3 sunColor = vec3(1.0, 0.95, 0.8);
    
    // Sun glow (optimized - single exp call)
    float sunGlow = exp(-distToSun * 4.0) * 0.8;
    vec3 glowColor = vec3(1.0, 0.7, 0.3);
    
    // Combine sky with sun
    vec3 color = skyColor + sunColor * sunDisc + glowColor * sunGlow;
    
    // === MOUNTAINS ===
    int layers = int(numMountains);
    
    // Process layers back to front
    for (int i = 0; i < 8; i++) {
        if (i >= layers) break;
        
        float layer = float(layers - 1 - i); // Back to front
        float layerRatio = layer / float(layers);
        
        // Get mountain height at this x position
        float mtnHeight = mountainHeight(uv.x, layer, float(layers));
        
        // Check if pixel is below mountain line
        if (uv.y < mtnHeight) {
            // Mountain silhouette color (darker in front, lighter/hazier in back)
            // Back layers get more atmospheric haze (purple/blue tint)
            float haze = layerRatio * atmosphereDensity;
            
            // Base silhouette color - dark with slight variation per layer
            vec3 silhouetteBase = vec3(0.05, 0.03, 0.08) * (1.0 + layer * 0.3);
            
            // Atmospheric haze color (golden hour purple/orange)
            vec3 hazeColor = mix(
                vec3(0.4, 0.2, 0.3),  // Purple haze
                vec3(0.6, 0.35, 0.25), // Orange haze near sun
                smoothstep(0.3, 0.0, abs(uv.x - sunX))
            );
            
            // Blend silhouette with haze based on distance
            vec3 mtnColor = mix(silhouetteBase, hazeColor, haze);
            
            // Rim lighting effect on peaks (edges catching sun)
            float rimLight = 0.0;
            if (i > 0) { // Not the front-most layer
                // Simple rim approximation - stronger near sun horizontal position
                float sunProximity = 1.0 - abs(uv.x - sunX);
                float edgeGlow = smoothstep(mtnHeight - 0.01, mtnHeight, uv.y);
                rimLight = edgeGlow * sunProximity * haze * 0.5;
            }
            
            color = mtnColor + vec3(1.0, 0.6, 0.2) * rimLight;
        }
    }
    
    // === POST PROCESSING ===
    // Subtle vignette
    float vignette = 1.0 - 0.3 * length(uv - 0.5);
    color *= vignette;
    
    // Slight warm tint to unify the image
    color = mix(color, color * vec3(1.05, 0.98, 0.9), 0.2);
    
    // Clamp and output
    fragColor = vec4(clamp(color, 0.0, 1.0), 1.0);
}