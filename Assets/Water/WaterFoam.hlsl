#ifndef WATER_FOAM_INCLUDED
#define WATER_FOAM_INCLUDED

// Foam for WaterShaderFoam.shadergraph (used by its "WaterFoam" Custom Function node).
// Adds a ragged foam edge where the water meets the sand, foam lines that roll in towards the beach,
// and a foam ring around steep things standing in the water (rocks, posts, ...).

float WaterFoam_Hash(float2 p)
{
    p = frac(p * float2(0.1031, 0.1030));
    p += dot(p, p.yx + 33.33);
    return frac((p.x + p.y) * p.x);
}

// Smooth random blobs, 0..1.
float WaterFoam_Noise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);

    float a = WaterFoam_Hash(i);
    float b = WaterFoam_Hash(i + float2(1, 0));
    float c = WaterFoam_Hash(i + float2(0, 1));
    float d = WaterFoam_Hash(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

// SceneEyeDepth: distance (along the camera's forward axis) to the ground behind the water.
// ShoreDepth:    how deep the water may be (metres, straight down) and still have foam.
// ObjectWidth:   the same, but for steep objects standing in the water.
void WaterFoam_float(float3 BaseColor, float Alpha, float Smoothness,
                     float SceneEyeDepth, float3 PositionWS,
                     float4 FoamColor, float ShoreDepth, float ObjectWidth, float Speed, float Scale,
                     out float3 OutColor, out float OutAlpha, out float OutSmoothness)
{
    OutColor = BaseColor;
    OutAlpha = Alpha;
    OutSmoothness = Smoothness;

#ifndef SHADERGRAPH_PREVIEW
    // Where the ground behind this water pixel is, and how far below the surface that is.
    float waterEyeDepth = max(-TransformWorldToView(PositionWS).z, 0.001);
    float3 groundWS = _WorldSpaceCameraPos + (PositionWS - _WorldSpaceCameraPos) * (SceneEyeDepth / waterEyeDepth);
    float depthBelow = max(PositionWS.y - groundWS.y, 0.0);

    // Flat ground (a beach) or a steep side (a rock)? Ignore pixels where the depth jumps, e.g. an object's outline.
    float3 normal = normalize(cross(ddy(groundWS), ddx(groundWS)) + float3(0, 1e-6, 0));
    float steep = smoothstep(0.3, 0.6, 1.0 - abs(normal.y)) * step(fwidth(SceneEyeDepth), 0.5);
    float foamDepth = max(lerp(ShoreDepth, ObjectWidth, steep), 0.001);

    float t = depthBelow / foamDepth; // 0 at the water's edge, 1 where the foam ends
    if (t < 1.0)
    {
        float time = _TimeParameters.x * Speed;
        float2 uv = PositionWS.xz * Scale;

        // Two layers drifting in different directions, so the foam seems to bubble.
        float noise = WaterFoam_Noise(uv + float2(time, time * 0.6)) * 0.6
                    + WaterFoam_Noise(uv * 2.7 - float2(time * 0.8, time * 1.1)) * 0.4;

        // The edge itself: solid at the sand, then breaking up.
        float edge = smoothstep(0.0, 0.15, noise * 0.55 - t + 0.05);

        // Lines rolling in towards the beach, bent and broken by the noise.
        float wave = frac(t * 1.5 + time * 0.5 + noise * 0.35);
        float lines = smoothstep(0.72, 0.86, wave) * smoothstep(1.0, 0.94, wave);
        lines *= smoothstep(0.35, 0.6, noise) * (1.0 - t);

        float foam = saturate(max(edge, lines)) * FoamColor.a;

        OutColor = lerp(BaseColor, FoamColor.rgb, foam);
        OutAlpha = lerp(Alpha, 1.0, foam);
        OutSmoothness = lerp(Smoothness, 0.1, foam); // foam is matte
    }
#endif
}

void WaterFoam_half(half3 BaseColor, half Alpha, half Smoothness,
                    float SceneEyeDepth, float3 PositionWS,
                    half4 FoamColor, half ShoreDepth, half ObjectWidth, half Speed, half Scale,
                    out half3 OutColor, out half OutAlpha, out half OutSmoothness)
{
    float3 c; float a; float s;
    WaterFoam_float(BaseColor, Alpha, Smoothness, SceneEyeDepth, PositionWS,
                    FoamColor, ShoreDepth, ObjectWidth, Speed, Scale, c, a, s);
    OutColor = c; OutAlpha = a; OutSmoothness = s;
}

#endif
