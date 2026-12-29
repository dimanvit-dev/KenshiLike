// Лёгкая постобработка KenshiLike (Built-in RP, без внешних пакетов):
// 0 — выделение ярких участков (bloom prefilter/downsample)
// 1 — разделительное гауссово размытие
// 2 — композит: bloom + ACES-тонмаппинг + цветокоррекция + SSAO по глубине + виньетка
// 3 — FXAA
Shader "Hidden/KenshiLike/PostFX"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BloomTex ("Bloom", 2D) = "black" {}
        _Threshold ("Bloom threshold", Float) = 0.75
        _BloomIntensity ("Bloom intensity", Float) = 0.55
        _Exposure ("Exposure", Float) = 1.06
        _Contrast ("Contrast", Float) = 1.08
        _Saturation ("Saturation", Float) = 1.10
        _Vignette ("Vignette", Float) = 0.16
        _Tint ("Tint", Color) = (1.02, 1.0, 0.97, 1)
        _BlurDir ("Blur direction", Vector) = (0, 0, 0, 0)
        _AOStrength ("AO strength", Range(0, 1)) = 0.38
        _AORadius ("AO radius (m)", Float) = 0.6
        _AOTanHalfFov ("AO tan half fov", Float) = 0.5
        _AOAspect ("AO aspect", Float) = 1.777
        _GodRayIntensity ("God ray intensity", Float) = 0
        _SunScreen ("Sun screen position", Vector) = (0.5, 0.5, 0, 0)
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        sampler2D _BloomTex;
        float _Threshold;
        float _BloomIntensity;
        float _Exposure;
        float _Contrast;
        float _Saturation;
        float _Vignette;
        fixed4 _Tint;
        float4 _BlurDir;
        sampler2D _CameraDepthTexture;
        float _AOStrength;
        float _AORadius;
        float _AOTanHalfFov;
        float _AOAspect;
        sampler2D _GodRayTex;
        float _GodRayIntensity;
        float4 _SunScreen;
        float _KLLightning; // M38: глобальный импульс молнии (WeatherVisuals)

        struct v2f
        {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        v2f vert(appdata_img v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord;
            return o;
        }

        half3 ACESFilm(half3 x)
        {
            const half a = 2.51;
            const half b = 0.03;
            const half c = 2.43;
            const half d = 0.59;
            const half e = 0.14;
            return saturate((x * (a * x + b)) / (x * (c * x + d) + e));
        }

        // Восстановление позиции в пространстве камеры по линейной глубине
        float3 ViewPosFromDepth(float2 uv, float depth)
        {
            float2 ndc = uv * 2.0 - 1.0;
            return float3(ndc.x * depth * _AOTanHalfFov * _AOAspect,
                          ndc.y * depth * _AOTanHalfFov,
                          depth);
        }

        // M37: SSAO по глубине сцены — 8 выборок по окружности с шумом-поворотом;
        // затемняет контактные зоны у стен, колонн, персонажей и камней.
        float ComputeAO(float2 uv)
        {
            float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv);
            float d = LinearEyeDepth(raw);
            if (d > 560.0) return 1.0;

            float3 cpos = ViewPosFromDepth(uv, d);
            float2 rad = float2(_AORadius / max(0.5, d * _AOTanHalfFov * _AOAspect),
                                _AORadius / max(0.5, d * _AOTanHalfFov)) * 0.5;
            float rot = frac(sin(dot(uv * _ScreenParams.xy, float2(12.9898, 78.233))) * 43758.5453) * 6.2831853;
            float occ = 0.0;
            [unroll]
            for (int s = 0; s < 8; s++)
            {
                float ang = (s + 0.5) * 0.785398 + rot;
                float2 suv = uv + float2(cos(ang), sin(ang)) * rad;
                float sd = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, suv));
                float3 spos = ViewPosFromDepth(suv, sd);
                float3 delta = spos - cpos;
                float dist = length(delta);
                float range = _AORadius * 2.0;
                float closer = cpos.z - sd;
                if (closer > 0.03 && dist < range)
                    occ += saturate(1.0 - dist / range) * saturate(closer / (_AORadius * 0.8));
            }
            occ = saturate(occ / 8.0);
            return 1.0 - occ * _AOStrength;
        }
        ENDCG

        // 0 — bloom prefilter
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag(v2f i) : SV_Target
            {
                float2 d = _MainTex_TexelSize.xy * 0.5;
                half3 c = tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb;
                c += tex2D(_MainTex, i.uv + float2(d.x, -d.y)).rgb;
                c += tex2D(_MainTex, i.uv + float2(-d.x, d.y)).rgb;
                c += tex2D(_MainTex, i.uv + float2(d.x, d.y)).rgb;
                c *= 0.25;
                half br = max(c.r, max(c.g, c.b));
                half soft = saturate((br - _Threshold) / 0.45);
                soft *= soft;
                return fixed4(c * soft, 1.0);
            }
            ENDCG
        }

        // 1 — гауссово размытие по направлению _BlurDir.xy
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag(v2f i) : SV_Target
            {
                half3 c = tex2D(_MainTex, i.uv).rgb * 0.227027;
                c += tex2D(_MainTex, i.uv + _BlurDir.xy * 1.384615).rgb * 0.316216;
                c += tex2D(_MainTex, i.uv - _BlurDir.xy * 1.384615).rgb * 0.316216;
                c += tex2D(_MainTex, i.uv + _BlurDir.xy * 3.230769).rgb * 0.070270;
                c += tex2D(_MainTex, i.uv - _BlurDir.xy * 3.230769).rgb * 0.070270;
                return fixed4(c, 1.0);
            }
            ENDCG
        }

        // 2 — финальный композит (bloom, тонмаппинг, SSAO, цветокоррекция, виньетка, дизеринг)
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag(v2f i) : SV_Target
            {
                half3 c = tex2D(_MainTex, i.uv).rgb;
                half3 bloom = tex2D(_BloomTex, i.uv).rgb;
                c += bloom * _BloomIntensity;
                c *= _Exposure;
                c = ACESFilm(c);

                half l = dot(c, half3(0.2126, 0.7152, 0.0722));
                c = lerp(half3(l, l, l), c, _Saturation);
                c = (c - 0.5) * _Contrast + 0.5;
                c *= _Tint.rgb;

                // M37: контактное затемнение (SSAO) — до виньетки, после тональной компрессии
                float ao = ComputeAO(i.uv);
                c *= ao;

                // M38: объёмные солнечные лучи (radial blur яркого неба к солнцу)
                half3 rays = tex2D(_GodRayTex, i.uv).rgb;
                c += rays * _GodRayIntensity * half3(1.0, 0.84, 0.62) * 1.1;

                // M38: экранная вспышка молнии
                c += _KLLightning * half3(0.17, 0.21, 0.30);

                float2 q = i.uv - 0.5;
                c *= saturate(1.0 - dot(q, q) * _Vignette * 4.0);

                // Дизеринг: убирает ступеньки на градиентах неба/тумана
                float dither = frac(sin(dot(i.uv * _ScreenParams.xy, float2(12.9898, 78.233))) * 43758.5453);
                c += (dither - 0.5) * (1.0 / 255.0);
                return fixed4(saturate(c), 1.0);
            }
            ENDCG
        }

        // 3 — FXAA (индекс 3; проходы 4 и 5 добавлены после)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag(v2f i) : SV_Target
            {
                float2 texel = _MainTex_TexelSize.xy;
                half3 luma = half3(0.299, 0.587, 0.114);

                half3 rgbM = tex2D(_MainTex, i.uv).rgb;
                half3 rgbNW = tex2D(_MainTex, i.uv + float2(-1.0, -1.0) * texel).rgb;
                half3 rgbNE = tex2D(_MainTex, i.uv + float2(1.0, -1.0) * texel).rgb;
                half3 rgbSW = tex2D(_MainTex, i.uv + float2(-1.0, 1.0) * texel).rgb;
                half3 rgbSE = tex2D(_MainTex, i.uv + float2(1.0, 1.0) * texel).rgb;

                half lumaM = dot(rgbM, luma);
                half lumaNW = dot(rgbNW, luma);
                half lumaNE = dot(rgbNE, luma);
                half lumaSW = dot(rgbSW, luma);
                half lumaSE = dot(rgbSE, luma);

                half lumaMin = min(lumaM, min(min(lumaNW, lumaNE), min(lumaSW, lumaSE)));
                half lumaMax = max(lumaM, max(max(lumaNW, lumaNE), max(lumaSW, lumaSE)));

                half2 dir;
                dir.x = -((lumaNW + lumaNE) - (lumaSW + lumaSE));
                dir.y = ((lumaNW + lumaSW) - (lumaNE + lumaSE));

                half dirReduce = max((lumaNW + lumaNE + lumaSW + lumaSE) * 0.03125, 0.0078125);
                half rcpDirMin = 1.0 / (min(abs(dir.x), abs(dir.y)) + dirReduce);
                dir = clamp(dir * rcpDirMin, -8.0, 8.0) * texel;

                half3 rgbA = 0.5 * (tex2D(_MainTex, i.uv + dir * (1.0 / 3.0 - 0.5)).rgb +
                                    tex2D(_MainTex, i.uv + dir * (2.0 / 3.0 - 0.5)).rgb);
                half3 rgbB = rgbA * 0.5 + 0.25 * (tex2D(_MainTex, i.uv - dir * 0.5).rgb +
                                                  tex2D(_MainTex, i.uv + dir * 0.5).rgb);
                half lumaB = dot(rgbB, luma);
                half3 rgb = (lumaB < lumaMin || lumaB > lumaMax) ? rgbA : rgbB;
                return fixed4(rgb, 1.0);
            }
            ENDCG
        }

        // 4 — M38: маска яркого неба для объёмных лучей (только дальний план/небо)
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag(v2f i) : SV_Target
            {
                float d = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv));
                float sky = smoothstep(430.0, 580.0, d);
                half3 c = tex2D(_MainTex, i.uv).rgb;
                half luma = max(c.r, max(c.g, c.b));
                half mask = saturate((luma - 0.62) * 2.4) * sky;
                float2 duv = i.uv - _SunScreen.xy;
                duv.x *= _ScreenParams.x / max(1.0, _ScreenParams.y);
                float sunGlow = exp(-dot(duv, duv) * 3.5) * sky * 0.35;
                return fixed4(min(c * (mask + sunGlow), 1.5), 1.0);
            }
            ENDCG
        }

        // 5 — M38: радиальное размытие маски к экранной позиции солнца
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag(v2f i) : SV_Target
            {
                const int SAMPLES = 12;
                float2 delta = (_SunScreen.xy - i.uv) / (float)SAMPLES * 0.9;
                float2 uv = i.uv;
                half3 acc = 0;
                float wsum = 0;
                for (int s = 0; s < SAMPLES; s++)
                {
                    float w = 1.0 - (float)s / (float)SAMPLES;
                    acc += tex2D(_MainTex, clamp(uv, 0.001, 0.999)).rgb * w;
                    wsum += w;
                    uv += delta;
                }
                return fixed4(acc / max(1e-4, wsum), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
