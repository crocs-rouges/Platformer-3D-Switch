Shader "Custom/CheckPointShader"
{
    Properties
    {
        [MainColor] [HDR] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" 
        "Queue" = "Transparent"
        "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Cull off
            ZTest Always
            Blend One One

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define TAU 6.28318530718

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normals : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normal = TransformObjectToWorldNormal(IN.normals);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float xOffset = cos(IN.uv.x * TAU * 8) * 0.1;
                float waves = cos((IN.uv.y + xOffset - _Time.y * 0.1) * TAU * 5) * 0.5 + 0.5;

                float topRemover = (abs(IN.normal.y) < 0.99);
                waves *= topRemover;
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                color.rgb = lerp(color, half4(0, 0, 0, 1), IN.uv.y);

                color.rgb *= waves;
                color.a = 1 - IN.uv.y;

                return color;
            }
            ENDHLSL
        }
    }
}
