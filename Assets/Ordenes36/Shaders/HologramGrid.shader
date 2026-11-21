Shader "AndesSim/HologramGrid"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.22, 0.95, 0.54, 0.35)
        _RimColor ("Rim Color", Color) = (0.26, 0.78, 1.0, 1.0)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 2.4
        _MainTex ("Grid Texture", 2D) = "white" {}
        _TexTiling ("Grid Tiling", Vector) = (4, 4, 0, 0)
        _ScanFreq ("Scanline Frequency", Float) = 48.0
        _ScanSpeed ("Scanline Speed", Float) = 2.5
        _ScanStrength ("Scanline Strength", Range(0.0, 1.0)) = 0.35
        _Alpha ("Master Alpha", Range(0.0, 1.0)) = 0.65
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "HologramForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half _RimPower;
                float4 _MainTex_ST;
                float4 _TexTiling;
                half _ScanFreq;
                half _ScanSpeed;
                half _ScanStrength;
                half _Alpha;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag(Varyings IN, half facing : VFACE) : SV_Target
            {
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float3 n = normalize(IN.normalWS) * (facing > 0 ? 1.0 : -1.0);
                half ndotv = saturate(abs(dot(n, viewDirWS)));
                half fresnel = pow(1.0h - ndotv, _RimPower);

                float2 gridUV = IN.uv * _TexTiling.xy;
                half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, gridUV);

                half scan = 0.5h + 0.5h * sin(IN.uv.y * _ScanFreq - _Time.y * _ScanSpeed);
                half scanFactor = lerp(1.0h, 0.55h + 0.45h * scan, _ScanStrength);

                half3 col = lerp(_BaseColor.rgb, _RimColor.rgb, fresnel * 0.75h);
                col += _BaseColor.rgb * texCol.rgb * 0.45h;
                col *= scanFactor;

                half alpha = saturate((_BaseColor.a + fresnel * 0.55h + texCol.a * 0.18h) * _Alpha * scanFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
