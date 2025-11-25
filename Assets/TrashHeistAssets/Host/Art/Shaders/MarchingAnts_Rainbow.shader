Shader "Custom/MarchingAnts_RainbowDotted"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        _Speed("Scroll Speed", Range(0.1, 5)) = 1.0
        _Tiling("Tiling", Vector) = (1,1,0,0)
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
        _MyZTest("ZTest Mode", Float) = 4 // default to LessEqual (4)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        LOD 200

        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            ZTest [_MyZTest] // Allow control via material inspector

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Tiling;
            float _Speed;
            float _Cutoff;
            float _MyZTest; // for inspector purposes only, not used in code

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex) * _Tiling.xy;
                return o;
            }

            float3 HSVtoRGB(float3 hsv)
            {
                float h = hsv.x;
                float s = hsv.y;
                float v = hsv.z;

                float4 K = float4(1.0, 2.0/3.0, 1.0/3.0, 3.0);
                float3 p = abs(frac(h + K.xyz) * 6.0 - K.www);
                return v * lerp(K.xxx, saturate(p - K.xxx), s);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                uv.x -= _Time.y * _Speed;

                fixed4 texCol = tex2D(_MainTex, uv);
                clip(texCol.a - _Cutoff); // dotted pattern

                // Rainbow hue scroll
                float hue = frac(uv.x);
                float3 rgb = HSVtoRGB(float3(hue, 1, 1));

                return float4(rgb, 1); // full alpha
            }
            ENDCG
        }
    }
}