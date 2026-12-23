// M32: небо с градиентом (вершинные цвета), диском солнца/луны, свечением и звёздами.
// Купол рисуется первым (renderQueue 998), облака — после него (999), рельеф — 2000.
Shader "KenshiLike/Sky"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _SunDir ("Sun Direction", Vector) = (0.4, 0.7, 0.3, 0)
        _SunColor ("Sun Color", Color) = (1, 0.88, 0.62, 1)
        _Stars ("Stars", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Background"
            "Queue" = "Background"
        }

        Pass
        {
            Cull Off
            ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            fixed4 _Color;
            float4 _SunDir;
            fixed4 _SunColor;
            float _Stars;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 col : COLOR;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.col = v.color;
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                fixed3 col = _Color.rgb * i.col.rgb;

                // Солнце/луна: яркий диск + мягкое свечение вокруг направления на светило.
                float3 sunDir = normalize(_SunDir.xyz);
                float sd = dot(dir, sunDir);
                float disk = smoothstep(0.9994, 0.9998, sd);
                float glow = pow(saturate(sd), 48.0);
                col += _SunColor.rgb * (disk * 2.2 + glow * 0.35) * _SunColor.a;

                // Звёзды ночью: псевдослучайные точки по сферическим координатам.
                float2 suv = float2(atan2(dir.x, dir.z) * 0.15915494, dir.y);
                float2 cell = floor(suv * float2(240.0, 120.0));
                float h = frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
                float star = step(0.9965, h) * saturate(dir.y * 2.0) * _Stars;
                col += star * fixed3(0.85, 0.92, 1.0) * (0.65 + 0.35 * sin(_Time.y * 2.0 + h * 60.0));

                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
}
