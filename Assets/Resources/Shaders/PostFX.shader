// Лёгкая постобработка KenshiLike (Built-in RP, без внешних пакетов):
// 0 — выделение ярких участков (bloom prefilter/downsample)
// 1 — разделительное гауссово размытие
// 2 — композит: bloom + ACES-тонмаппинг + цветокоррекция + виньетка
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

        // 2 — финальный композит
        Pass
        {
            CGPROGRAM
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

                float2 q = i.uv - 0.5;
                c *= saturate(1.0 - dot(q, q) * _Vignette * 4.0);
                return fixed4(saturate(c), 1.0);
            }
            ENDCG
        }

        // 3 — FXAA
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
    }
    Fallback Off
}
