// A soft band of haze along the bottom of the sky, in the scene's fog colour (Lighting > Environment > Fog).
// Distant ground and water fade to that same colour, so the world melts into the sky instead of ending in a line.
// Put it on a big sphere around the scene. It is drawn behind everything else, at no particular distance.
Shader "Custom/HorizonHaze"
{
    Properties
    {
        _BandHeight ("Band Height (degrees above the horizon)", Range(1, 45)) = 12
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "HorizonHaze"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _BandHeight;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                // Always centred on the camera, and pushed back to the far plane like a skybox.
                o.direction = positionOS.xyz;
                o.positionCS = TransformWorldToHClip(_WorldSpaceCameraPos + positionOS.xyz * 100.0);
                o.positionCS.z = UNITY_RAW_FAR_CLIP_VALUE * o.positionCS.w;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float up = normalize(input.direction).y;
                float alpha = 1.0 - smoothstep(0.0, sin(radians(_BandHeight)), up);
                return half4(unity_FogColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
