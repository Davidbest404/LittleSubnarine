Shader "Custom/MapStyle"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _SepiaStrength ("Sepia", Range(0,1)) = 0.6
        _GridStrength ("Grid", Range(0,1)) = 0.2
        _VignetteStrength ("Vignette", Range(0,1)) = 0.4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _SepiaStrength;
            float _GridStrength;
            float _VignetteStrength;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float2 uv : TEXCOORD0; float4 vertex : SV_POSITION; };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);

                // Сепия
                float gray = dot(col.rgb, float3(0.299, 0.587, 0.114));
                float3 sepia = float3(gray * 1.07, gray * 0.94, gray * 0.74);
                col.rgb = lerp(col.rgb, sepia, _SepiaStrength);

                // Сетка каждые 1/16 (переменная переименована!)
                float2 gridUV = frac(i.uv * 16.0);
                float gridLine = step(0.98, max(gridUV.x, gridUV.y));
                col.rgb = lerp(col.rgb, float3(0.3, 0.25, 0.15), gridLine * _GridStrength);

                // Виньетка
                float2 d = i.uv - 0.5;
                float vig = smoothstep(0.7, 0.4, length(d));
                col.rgb *= lerp(1.0, vig, _VignetteStrength);

                return col;
            }
            ENDCG
        }
    }
}