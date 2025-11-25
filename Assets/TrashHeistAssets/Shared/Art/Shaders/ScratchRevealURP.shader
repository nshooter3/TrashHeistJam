Shader "UI/ScratchRevealURP"
{
    Properties
    {
        _MainTex ("Base Texture", 2D) = "white" {}
        _ScratchTex ("Scratch Texture", 2D) = "black" {}
        _ScratchAmount ("Scratch Amount", Range(0,1)) = 0.5
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalRenderPipeline" }
        LOD 100
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "UI"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float2 uv           : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION;
                float2 uv           : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_ScratchTex);
            SAMPLER(sampler_ScratchTex);

            float4 _MainTex_ST;
            float4 _ScratchTex_ST;
            float _ScratchAmount;
            float4 _Color;

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                float4 baseCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * _Color;
                float scratchVal = SAMPLE_TEXTURE2D(_ScratchTex, sampler_ScratchTex, IN.uv).r;

                float scratchMask = smoothstep(_ScratchAmount - 0.1, _ScratchAmount + 0.1, scratchVal);

                float alpha = baseCol.a * (1.0 - scratchMask);
                return float4(baseCol.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
