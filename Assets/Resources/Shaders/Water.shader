// M37: вода 2.0 — глубина по _CameraDepthTexture (прозрачность у берега, тёмная
// глубина), пенная кромка у берега, отражение неба по Fresnel, волновая нормаль
// и солнечный блик от направленного света, бегущие ряби, туман.
// Queue=Transparent+10, ZWrite off — рисуется после непрозрачного мира.
Shader "KenshiLike/Water"
{
    Properties
    {
        _Color ("Deep Water Color", Color) = (0.10, 0.42, 0.58, 0.74)
        _ShallowColor ("Shallow", Color) = (0.22, 0.66, 0.76, 1)
        _SkyColor ("Sky Reflection", Color) = (0.64, 0.76, 0.88, 1)
        _FoamColor ("Foam", Color) = (0.92, 0.96, 0.98, 1)
        _FoamWidth ("Foam width (m)", Float) = 0.55
        _FoamStrength ("Foam strength", Range(0, 1)) = 0.85
        _DepthFade ("Depth fade (m)", Float) = 2.2
        _Reflectivity ("Sky reflectivity", Range(0, 1)) = 0.55
        _WaveAmp ("Wave Amp", Float) = 0.05
        _WaveSpeed ("Wave Speed", Float) = 1.6
        _Glint ("Glint", Range(0, 1)) = 0.75
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
        }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color;
            fixed4 _ShallowColor;
            fixed4 _SkyColor;
            fixed4 _FoamColor;
            float _FoamWidth;
            float _FoamStrength;
            float _DepthFade;
            float _Reflectivity;
            float _WaveAmp;
            float _WaveSpeed;
            float _Glint;
            sampler2D _CameraDepthTexture;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 vcolor : COLOR;
                float3 worldPos : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                // Бегущие волны по мировым координатам
                float t = _Time.y * _WaveSpeed;
                wp.y += sin(wp.x * 0.33 + t) * _WaveAmp
                      + sin(wp.z * 0.29 - t * 0.85) * _WaveAmp * 0.8;
                o.worldPos = wp;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));
                o.screenPos = ComputeScreenPos(o.pos);
                o.vcolor = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = i.worldPos.xz;
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);

                // --- глубина под водой: сцена минус плоскость воды ---
                float2 suv = i.screenPos.xy / max(1e-5, i.screenPos.w);
                float sceneZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, suv));
                float thickness = max(0.0, sceneZ - i.screenPos.w);
                float depthT = saturate(thickness / max(0.05, _DepthFade));

                // --- волновая нормаль (аналитические производные суммы рябей) ---
                float2 k1 = float2(0.62, 0.23);
                float2 k2 = float2(-0.31, 0.55);
                float2 k3 = float2(0.18, -0.84);
                float ph1 = dot(k1, p) + t * 1.3 + sin(dot(k2, p) + t * 0.7) * 1.1;
                float ph2 = dot(k2, p) - t * 1.1;
                float ph3 = dot(k3, p) + t * 2.1;
                float dhdx = k1.x * cos(ph1) * 0.55 + k2.x * cos(ph2) * 0.35 + k3.x * cos(ph3) * 0.20;
                float dhdz = k1.y * cos(ph1) * 0.55 + k2.y * cos(ph2) * 0.35 + k3.y * cos(ph3) * 0.20;
                float3 n = normalize(float3(-dhdx * 1.7, 1.0, -dhdz * 1.7));

                // --- Fresnel и отражение неба ---
                float ndv = saturate(dot(n, viewDir));
                float fres = pow(1.0 - ndv, 3.0);
                float fresBase = pow(1.0 - saturate(viewDir.y), 2.0);
                float refl = saturate(fresBase * 0.7 + fres * 0.45) * _Reflectivity;

                fixed3 body = lerp(_ShallowColor.rgb, _Color.rgb, smoothstep(0.0, 1.0, depthT));
                fixed3 skyRef = lerp(_SkyColor.rgb * 0.82, _SkyColor.rgb * 1.05, saturate(viewDir.y * 1.4));
                fixed3 water = lerp(body, skyRef, refl);

                // --- солнечный блик от направленного света ---
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float3 halfDir = normalize(lightDir + viewDir);
                float nh = saturate(dot(n, halfDir));
                float specTight = pow(nh, 140.0) * 2.2;
                float specWide = pow(nh, 22.0) * 0.18;
                fixed3 sunCol = _LightColor0.rgb * _Glint;
                water += (specTight + specWide) * sunCol;

                // Лёгкие бегущие искры даже вне прямого блика
                float w1 = sin(ph1);
                float w2 = sin(ph2);
                float sparkle = pow(saturate(w2 * 0.5 + 0.5), 26.0) * pow(saturate(w1 * 0.5 + 0.5), 10.0);
                water += sparkle * _Glint * 0.22 * fixed3(0.80, 0.96, 1.0) * (0.4 + _LightColor0.rgb);

                // --- пенная кромка у берега ---
                float shore = 1.0 - saturate(thickness / max(0.05, _FoamWidth));
                float foamNoise = 0.5 + 0.5 * sin(p.x * 2.7 + t * 1.9) * sin(p.y * 2.3 - t * 1.4);
                float foam = smoothstep(0.45, 0.95, shore * (0.72 + 0.42 * foamNoise));
                foam = saturate(foam + smoothstep(0.88, 1.0, shore) * 0.45);
                water = lerp(water, _FoamColor.rgb, foam * _FoamStrength);

                // --- прозрачность: у берега видно дно, на глубине плотная вода ---
                float alpha = lerp(0.30, _Color.a, depthT);
                alpha = saturate(max(alpha, refl * 0.85));
                alpha = saturate(max(alpha, foam * _FoamStrength * 0.92));

                fixed4 col = fixed4(water * i.vcolor.rgb, alpha);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}
