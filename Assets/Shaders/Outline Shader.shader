Shader "Custom/URP/InvertedHullOutline"
{
    Properties
    {
        [HDR] _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Outline Width (Pixels)", Range(0.0, 20.0)) = 4.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float fogFactor    : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(IN.normalOS);

                float4 positionHCS = TransformWorldToHClip(positionWS);
                float3 normalHCS   = mul((float3x3)UNITY_MATRIX_VP, normalWS);

                float len = length(normalHCS.xy);
                float2 dir = (len > 1e-5) ? (normalHCS.xy / len) : float2(0.0, 0.0);

                // Extrusion en Clip Space pour une épaisseur constante en pixels
                positionHCS.xy += dir * (_OutlineWidth * 2.0 / _ScreenParams.xy) * positionHCS.w;

                OUT.positionHCS = positionHCS;
                OUT.fogFactor   = ComputeFogFactor(positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                if (_OutlineWidth <= 0.001)
                    discard;

                UNITY_SETUP_INSTANCE_ID(IN);
                half4 col = _OutlineColor;
                col.rgb = MixFog(col.rgb, IN.fogFactor);
                return col;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
