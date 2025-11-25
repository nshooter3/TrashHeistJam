Shader "UI/HoleMask"
{
     Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _HoleTex ("Hole Mask", 2D) = "white" {}
        _HoleUVRect ("Hole UV Rect", Vector) = (0,0,1,1) // x,y = UV start, z,w = UV scale
        _Color ("Color", Color) = (0,0,0,0.5)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            sampler2D _HoleTex;
            float4 _HoleUVRect;
            float4 _Color;

            v2f vert (appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float4 mainCol = _Color;

                float2 holeUV = (i.uv - _HoleUVRect.xy) / _HoleUVRect.zw;
                float holeAlpha = tex2D(_HoleTex, holeUV).a;

                // If hole mask's alpha is > 0.5, remove that pixel
                if (holeAlpha > 0.5)
                    discard;

                return mainCol;
            }
            ENDCG
        }
    }
}
