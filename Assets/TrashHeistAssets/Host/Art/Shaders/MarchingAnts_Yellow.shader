Shader "Custom/MarchingAnts_AlphaClipped"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        _Color("Color", Color) = (1,1,1,1)
        _Speed("Speed", Range(0, 5)) = 1.0
        _Tiling("Tiling", Vector) = (1,1,0,0)
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
        _MyZTest("ZTest Mode", Float) = 0
        _BlackAmount ("Darken Amount", Range(0,1)) = 0
        [ToggleUI] _EnableDarken ("Enable Darken", Float) = 0

        // ==== NEW: match SG property names ====
        _Opacity_Fadout_Length ("Opacity Fadout Length (0-1)", Range(0,1)) = 0.0
        _Opacity_Fadout_Offset ("Opacity Fadout Offset (0-1)", Range(0,1)) = 0.0
        _Opacity_Fadeout_Effect_Strength ("Opacity Fadeout Effect Strength", Range(0,1)) = 1.0
    }

    SubShader
    {
        // Render as Transparent for smooth fade
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200

        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            ZTest [_MyZTest]

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0; // LineRenderer provides 0..1 along X in Stretch mode
            };

            struct v2f
            {
                float2 uvTiled : TEXCOORD0; // for texture scrolling/tiling
                float  u01     : TEXCOORD1; // normalized 0..1 along line (for fade)
                float4 vertex  : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Tiling;
            float  _Speed;
            float4 _Color;
            float  _Cutoff;
            float  _BlackAmount;
            float  _EnableDarken;

            // NEW
            float _Opacity_Fadout_Length;
            float _Opacity_Fadout_Offset;
            float _Opacity_Fadeout_Effect_Strength;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex  = UnityObjectToClipPos(v.vertex);

                // Keep your existing tiling path for the ants texture
                float2 uv = TRANSFORM_TEX(v.uv, _MainTex) * _Tiling.xy;
                o.uvTiled = uv;

                // Preserve raw normalized U for fade (independent of _Tiling)
                o.u01 = saturate(v.uv.x);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Marching offset (scroll X)
                float2 uv = i.uvTiled;
                uv.x -= _Time.y * _Speed;

                fixed4 col = tex2D(_MainTex, uv) * _Color;

                // ==== NEW: fade factor based on normalized distance along the line ====
                // t = (u - offset) / length -> 0..1 across the fade region
                float len = max(_Opacity_Fadout_Length, 1e-6);
                float t   = saturate((i.u01 - _Opacity_Fadout_Offset) / len);
                float fade01 = 1.0 - t; // 1 at start of fade region, 0 at end
                // strength=0 -> no fade, strength=1 -> full fade
                float fade = lerp(1.0, fade01, saturate(_Opacity_Fadeout_Effect_Strength));

                // Apply to alpha BEFORE clipping so the cutoff trims at the tail
                col.a *= fade;

                // Alpha clip keeps crisp dot edges while still letting tail disappear
                clip(col.a - _Cutoff);

                // Optional darken override you already had
                float enabled = step(0.5, _EnableDarken);
                float factor  = lerp(1.0, _BlackAmount, enabled);
                col.rgb *= factor;

                return col;
            }
            ENDCG
        }
    }

    FallBack "Hidden/InternalErrorShader"
}