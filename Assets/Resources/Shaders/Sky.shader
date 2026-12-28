// M32/M37: небо с градиентом (вершинные цвета), диском солнца/луны, свечением,
// звёздами и процедурным слоем высотных облаков (fbm-шум, дрейф, подсветка у солнца).
// Купол рисуется первым (renderQueue 998), облака-меши — после него (999), рельеф — 2000.
Shader "KenshiLike/Sky"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _SunDir ("Sun Direction", Vector) = (0.4, 0.7, 0.3, 0)
        _SunColor ("Sun Color", Color) = (1, 0.88, 0.62, 1)
        _Stars ("Stars", Float) = 0
        _CloudAmount ("Cloud amount", Range(0, 1)) = 0.45
        _CloudSpeed ("Cloud drift speed", Float) = 0.006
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
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            fixed4 _Color;
            float4 _SunDir;
            fixed4 _SunColor;
            float _Stars;
            float _CloudAmount;
            float _CloudSpeed;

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

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float VNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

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

                // M37: высотные облака — перспективная проекция направления + 3 октавы шума
                float cover = saturate(_CloudAmount);
                if (dir.y > 0.01 && cover > 0.01)
                {
                    float2 cuv = dir.xz / max(0.12, dir.y + 0.25) * 1.5;
                    float2 q = cuv + float2(_Time.y * _CloudSpeed, _Time.y * _CloudSpeed * 0.4);
                    float n = VNoise(q) * 0.55;
                    q = q * 2.07 + float2(13.1, 7.7);
                    n += VNoise(q) * 0.28;
                    q = q * 2.03 + float2(3.7, 19.3);
                    n += VNoise(q) * 0.14;

                    float shape = smoothstep(0.50 - cover * 0.22, 0.78, n);
                    float horizon = smoothstep(0.01, 0.18, dir.y);
                    float cloudMask = shape * horizon * saturate(cover * 1.35);

                    float day = saturate(_SunColor.a);
                    float sunSide = saturate(dot(dir, sunDir) * 0.5 + 0.5);
                    fixed3 cloudCol = lerp(fixed3(0.30, 0.33, 0.42), fixed3(1.04, 0.98, 0.90), day);
                    cloudCol *= 0.78 + 0.38 * sunSide;
                    cloudCol *= _Color.rgb; // ночью облака темнее
                    cloudCol += _SunColor.rgb * pow(saturate(dot(dir, sunDir)), 6.0) * 0.35 * day;
                    col = lerp(col, cloudCol, cloudMask * 0.72);
                }

                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
}
