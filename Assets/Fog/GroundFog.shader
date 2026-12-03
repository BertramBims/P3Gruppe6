// Low, rolling fog that hugs the ground. Used by the mesh that GroundFog.cs builds.
// For every pixel it walks from the top of the fog layer down to whatever is behind it (sand, a duck, a crab)
// and adds up the fog on the way, so things really stand IN the fog and stick out of the top.
Shader "Custom/GroundFog"
{
    Properties
    {
        _FogColor ("Fog Color", Color) = (0.86, 0.89, 0.93, 1)
        _Density ("Density (per metre)", Range(0, 3)) = 0.6
        _MaxOpacity ("Max Opacity (keeps units visible)", Range(0, 1)) = 0.6
        _Coverage ("Coverage (0 = few wisps, 1 = everywhere)", Range(0, 1)) = 0.8
        _Softness ("Softness of the edges", Range(0.05, 1)) = 0.4

        [NoScaleOffset] _NoiseTex ("Noise (tileable)", 2D) = "gray" {}
        _BankSize ("Fog Bank Size (metres)", Range(5, 150)) = 85
        _Wind ("Wind (x, z in metres per second)", Vector) = (1.2, 0.5, 0, 0)
        _Swirl ("Swirl", Range(0, 0.3)) = 0.08

        _SunStrength ("Sun / Moon Strength", Range(0, 2)) = 0.55
        _AmbientStrength ("Sky Light Strength", Range(0, 2)) = 1
        _SkyTint ("Sky Colour Amount (0 = grey fog)", Range(0, 1)) = 0.25
        _NightGlow ("Minimum Brightness (for dark nights)", Range(0, 0.5)) = 0.06
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "GroundFog"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            #define STEPS 8

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _FogColor;
                float4 _Wind;
                float _Density;
                float _MaxOpacity;
                float _Coverage;
                float _Softness;
                float _BankSize;
                float _Swirl;
                float _SunStrength;
                float _AmbientStrength;
                float _SkyTint;
                float _NightGlow;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 groundAndFade : TEXCOORD0; // x = height of the ground below (world), y = fade at the outer edge
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 groundAndFade : TEXCOORD1;
                float hazeFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.groundAndFade = input.groundAndFade;
                o.hazeFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // How much fog there could be at this spot, 0..1. Two layers drift at different speeds and bend each other,
            // which makes the fog roll instead of just sliding past.
            float FogNoise(float2 xz)
            {
                float2 wind = _Wind.xy * _Time.y;
                float2 uv = (xz - wind) / _BankSize;
                float swirl = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, uv * 0.7 + _Time.y * 0.004, 0).r - 0.5;
                float big = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, uv + swirl * _Swirl, 0).r;
                float small = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, (xz - wind * 1.6) / _BankSize * 2.9 - swirl * _Swirl * 2.0, 0).r;
                return big * 0.7 + small * 0.3;
            }

            // h = height in the fog layer, 0 at the ground and 1 at the top. Thick spots billow up higher than thin ones.
            float FogDensity(float noise, float h)
            {
                float amount = noise - (1.0 - _Coverage) - h * 0.35;
                return smoothstep(0.0, _Softness, amount) * (1.0 - h);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 entry = input.positionWS;
                float ground = input.groundAndFade.x;
                float layerHeight = max(entry.y - ground, 0.01);

                float3 fromCamera = entry - _WorldSpaceCameraPos;
                float3 dir = normalize(fromCamera);

                // Where the thing behind the fog is.
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float entryDepth = max(-TransformWorldToView(entry).z, 0.001);
                float toScene = length(fromCamera) * (sceneDepth / entryDepth - 1.0);

                // Walk until we hit something or reach the bottom of the layer.
                float toGround = layerHeight / max(-dir.y, 0.05);
                float pathLength = clamp(toScene, 0.0, toGround);

                float stepLength = pathLength / STEPS;
                float jitter = InterleavedGradientNoise(input.positionCS.xy, 0);
                float fog = 0.0;

                for (int i = 0; i < STEPS; i++)
                {
                    float3 p = entry + dir * (stepLength * (i + jitter));
                    float h = saturate((p.y - ground) / layerHeight);
                    fog += FogDensity(FogNoise(p.xz), h) * stepLength;
                }

                float alpha = (1.0 - exp(-fog * _Density)) * _MaxOpacity * input.groundAndFade.y * _FogColor.a;

                // Light: same sun/moon and sky as the rest of the scene, so it follows the day/night cycle.
                // The side of a fog bank that faces the light is a bit brighter.
                Light sun = GetMainLight();
                float2 toSun = sun.direction.xz * 2.5;
                float relief = saturate(0.75 + (FogNoise(entry.xz) - FogNoise(entry.xz + toSun)) * 3.0);
                // Only a hint of the sky's colour: fully blue fog looks like water.
                float3 sky = SampleSH(float3(0, 1, 0));
                sky = lerp(Luminance(sky).xxx, sky, _SkyTint);
                float3 light = sun.color * (_SunStrength * relief) + sky * _AmbientStrength + _NightGlow;

                // Far away, fade into the same distance haze as the rest of the world.
                return half4(MixFog(_FogColor.rgb * light, input.hazeFactor), alpha);
            }
            ENDHLSL
        }
    }
}
