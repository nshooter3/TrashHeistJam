Shader "Custom/MarchingAnts"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}   // Texture for dashes
        _Color("Color", Color) = (1,1,1,1)     // Tint color (default: white)
        _Speed("Speed", Range(0.1, 5)) = 1.0   // Scrolling speed of dashes
        _Tiling("Tiling", Vector) = (1,1,0,0)  // Tiling factor
    }
        SubShader
        {
            Tags { "Queue" = "Transparent+100" "RenderType" = "Transparent" }
            LOD 200
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha    // Enable alpha blending for transparency

            Pass
            {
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
                float4 _Color;

                // Vertex function
                v2f vert(appdata v)
                {
                    v2f o;
                    o.vertex = UnityObjectToClipPos(v.vertex);

                    // Apply tiling to the texture UVs
                    o.uv = TRANSFORM_TEX(v.uv, _MainTex) * _Tiling.xy;
                    return o;
                }

                // Fragment function
                fixed4 frag(v2f i) : SV_Target
                {
                    // Offset the texture coordinates over time to scroll the texture
                    float2 uv = i.uv;
                    uv.x -= _Time.y * _Speed;

                    // Sample the texture
                    fixed4 col = tex2D(_MainTex, uv);

                    // Multiply the texture color by the user-set color and ensure alpha is preserved
                    col *= _Color;

                    // Keep the alpha value as it is in the texture (for transparency)
                    return fixed4(col.rgb, col.a * _Color.a); // Ensure alpha is handled correctly
                }
                ENDCG
            }
        }
            FallBack "Unlit/Transparent"
}