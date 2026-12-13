// Простой Lambert-шейдер для прототипа KenshiLike.
//
// WHY: в билдах Unity вырезает неиспользуемые шейдеры (shader stripping),
// поэтому Shader.Find("Standard") в собранной игре возвращает null.
// Этот шейдер лежит в папке Resources — ассеты оттуда не вырезаются никогда,
// так что он гарантированно есть в билде и в редакторе.
//
// Что умеет: Lambert-освещение от направленного света, вершинные цвета
// (умножаются на _Color), туман scenes, псевдо-ambient небо/земля.
Shader "KenshiLike/SimpleDiffuse"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color;

            // --- процедурная детализация поверхности ---
            float hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123); }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1.0, 0.0)), u.x),
                            lerp(hash21(i + float2(0.0, 1.0)), hash21(i + float2(1.0, 1.0)), u.x), u.y);
            }

            float fbm2(float2 p)
            {
                float v = 0.0;
                float a = 0.55;
                for (int k = 0; k < 3; k++)
                {
                    v += a * vnoise(p);
                    p = p * 2.07 + float2(13.7, 7.3);
                    a *= 0.5;
                }
                return v;
            }

            // Рисунок поверхности по биому: 0 — пустошь, 1 — скалы, 2 — джунгли,
            // 3 — болото, 4 — заброшенные руины.
            // Альфа вершинного цвета хранит код биома; у пропсов альфа 1 => детали нет.
            float SurfaceDetail(float3 wp, float biome)
            {
                if (biome > 4.5) return 1.0;

                float2 uv = wp.xz;

                if (biome < 0.5)
                {
                    // пустошь: пологие дюны и мелкая зернистость песка
                    float dunes = sin((uv.x * 0.55 + uv.y * 1.35) * 3.0 + fbm2(uv * 0.35) * 6.0) * 0.5 + 0.5;
                    float grain = vnoise(uv * 2.6) - 0.5;
                    return 0.90 + 0.11 * dunes + 0.09 * grain;
                }

                if (biome < 1.5)
                {
                    // скалы: трещины по fbm и горизонтальная слоистость
                    float f = abs(fbm2(uv * 0.85 + float2(3.1, 7.7)) - 0.5);
                    float crack = smoothstep(0.0, 0.04, f);       // 0 на трещине
                    float strata = 0.96 + 0.07 * sin(uv.x * 2.6 + fbm2(uv * 0.22) * 5.0);
                    float grain = vnoise(uv * 3.2) - 0.5;
                    return lerp(0.78, 1.05, crack) * strata + 0.05 * grain;
                }

                if (biome < 2.5)
                {
                    // джунгли: пятна мха и более крупная зернистость
                    float moss = smoothstep(0.28, 0.72, fbm2(uv * 0.8));
                    float grain2 = vnoise(uv * 3.4) - 0.5;
                    return 0.86 + 0.22 * moss + 0.06 * grain2;
                }

                if (biome < 3.5)
                {
                    // болото: мокрые пятна тины и лёгкая рябь
                    float wet = smoothstep(0.35, 0.75, fbm2(uv * 0.7));
                    float ripple = sin(length(uv * 1.3) * 6.0 - _Time.y * 1.2) * 0.5 + 0.5;
                    float grain3 = vnoise(uv * 3.0) - 0.5;
                    return lerp(0.80, 1.02, wet) + 0.05 * ripple * (1.0 - wet) + 0.06 * grain3;
                }

                // руины: пятна плит со швами, тонкие трещины и пепельная пыль
                float2 g = abs(frac(uv * 0.34) - 0.5);
                float seam = smoothstep(0.012, 0.10, min(g.x, g.y));          // 0 на шве плит
                float slabMask = smoothstep(0.45, 0.68, fbm2(uv * 0.12 + float2(4.2, 8.8)));
                float f2 = abs(fbm2(uv * 1.5 + float2(9.1, 4.4)) - 0.5);
                float crack2 = smoothstep(0.0, 0.018, f2);                   // 0 на тонкой трещине
                float ash = vnoise(uv * 2.8) - 0.5;
                float surface = lerp(1.0, min(seam, crack2), slabMask);
                return lerp(0.90, 1.03, min(surface, crack2)) + 0.05 * ash;
            }

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                fixed4 vcolor : COLOR;
                UNITY_FOG_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vcolor = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.worldNormal);
                // Двустороннее освещение: нормаль разворачивается к камере
                float3 viewDir = _WorldSpaceCameraPos - i.worldPos;
                if (dot(n, viewDir) < 0.0) n = -n;

                // Для направленного света _WorldSpaceLightPos0.w == 0, xyz — направление НА источник
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = saturate(dot(n, lightDir));

                // Псевдо-ambient: верх освещён "небесным" цветом, низ — "земляным"
                float3 ambient = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, n.y * 0.5 + 0.5);

                fixed3 lighting = _LightColor0.rgb * ndl + ambient;

                fixed4 col;
                float detail = SurfaceDetail(i.worldPos, i.vcolor.a * 5.0);
                col.rgb = _Color.rgb * i.vcolor.rgb * lighting * detail;
                col.a = _Color.a;

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}