// Шейдер персонажа (M35): Lambert + растровая текстура (PNG из Resources),
// PBR-подобные каналы (AO / roughness / metallic из упакованной маски *_p.png),
// вариант _v2 (альбедо/нормаль/маска) по зоне мира, detail-нормаль и износ/грязь.
// Текстуры генерируются Tools\gen_character_textures.ps1; при отсутствии новых
// файлов GameShaders подставляет базовые/нейтральные текстуры.
Shader "KenshiLike/Character"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0
        _MainP ("Packed PBR (AO,Rough,Metal,Height)", 2D) = "gray" {}
        _MainTex2 ("Albedo v2", 2D) = "white" {}
        _BumpMap2 ("Normal v2", 2D) = "bump" {}
        _MainP2 ("Packed PBR v2", 2D) = "gray" {}
        _DetailNormal ("Detail normal", 2D) = "bump" {}
        _DetailStrength ("Detail strength", Range(0, 2)) = 0.5
        _WearNoise ("Wear (R dirt, G scratch, B rust, A cavity)", 2D) = "black" {}
        _WearStrength ("Wear strength", Range(0, 2)) = 0.55
        _ZoneScale ("Variant zone scale", Float) = 0.045
        _Spec ("Specular", Range(0.0, 1.0)) = 0.05
        _Rim ("Rim light", Range(0.0, 1.0)) = 0.16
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
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color;
            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _BumpMap;
            float _BumpScale;
            sampler2D _MainP;
            sampler2D _MainTex2;
            sampler2D _BumpMap2;
            sampler2D _MainP2;
            sampler2D _DetailNormal;
            float _DetailStrength;
            sampler2D _WearNoise;
            float _WearStrength;
            float _ZoneScale;
            float _Spec;
            float _Rim;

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

            float4 Triplanar4(sampler2D tex, float3 wp, float3 n, float scale, float3 off)
            {
                float3 w = abs(n);
                w = w * w * w * w;
                w /= max(0.0001, w.x + w.y + w.z);
                float4 x = tex2D(tex, wp.zy * scale + off.xy);
                float4 y = tex2D(tex, wp.xz * scale + off.yz);
                float4 z = tex2D(tex, wp.xy * scale + off.zx);
                return x * w.x + y * w.y + z * w.z;
            }

            // UnpackNormalScale из Standard-пакета недоступен в базовом UnityCG.cginc
            float3 UnpackNormalScaled(sampler2D tex, float2 uv, float scale)
            {
                float3 n = UnpackNormal(tex2D(tex, uv));
                n.xy *= scale;
                return normalize(n);
            }

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 tangent : TANGENT;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 tangent : TEXCOORD4;
                fixed4 vcolor : COLOR;
                UNITY_FOG_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.tangent = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w);
                o.vcolor = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 geomN = normalize(i.worldNormal);
                // Двустороннее освещение: нормаль разворачивается к камере
                if (dot(geomN, viewDir) < 0.0) geomN = -geomN;
                float3 n = geomN;

                // Выбор/смешение варианта _v2 по крупной зоне мира, чтобы
                // соседние персонажи/части не выглядели одинаково.
                float zone = smoothstep(0.35, 0.65,
                    VNoise(i.worldPos.xz * _ZoneScale + i.worldPos.yy * (_ZoneScale * 0.6) + 5.1));
                float v2 = zone * 0.55;

                // Альбедо: базовый и _v2 комплект
                fixed3 albedo = lerp(tex2D(_MainTex, i.uv).rgb, tex2D(_MainTex2, i.uv * 0.93 + 0.07).rgb, v2);

                // Упакованная PBR-маска: R — AO, G — roughness, B — metallic
                float4 pm = lerp(tex2D(_MainP, i.uv), tex2D(_MainP2, i.uv * 0.93 + 0.07), v2);
                float ao = saturate(pm.r);
                float rough = saturate(pm.g);
                float metal = saturate(pm.b);

                // Износ/грязь/ржавчина (wear_noise.png; при отсутствии — чёрная = без эффекта)
                float4 wear = Triplanar4(_WearNoise, i.worldPos, geomN, 1.6, float3(0.21, 0.43, 0.17));
                float dust = saturate(wear.r * 1.2 - 0.25) * _WearStrength * 0.45;
                albedo = lerp(albedo, albedo * 0.80 + float3(0.10, 0.09, 0.07), dust * (1.0 - metal * 0.4));
                float rust = saturate(wear.b * 1.5 - 0.45) * metal * _WearStrength;
                albedo = lerp(albedo, float3(0.42, 0.21, 0.09), rust * 0.4);
                rough = saturate(rough + dust * 0.12 - rust * 0.08);
                ao *= lerp(1.0, 0.82, saturate(wear.a) * _WearStrength * 0.5);

                // Карта нормалей в тангенциальном пространстве (если у меша есть тангенты):
                // базовый + _v2 + микро-нормаль из Shared/detail_normal.
                float3 tRaw = i.tangent.xyz;
                if (dot(tRaw, tRaw) > 0.0001)
                {
                    float3 b0 = UnpackNormalScaled(_BumpMap, i.uv, _BumpScale);
                    float3 b1 = UnpackNormalScaled(_BumpMap2, i.uv * 0.93 + 0.07, _BumpScale);
                    float3 bump = normalize(lerp(b0, b1, v2));
                    float3 dn = UnpackNormal(tex2D(_DetailNormal, i.uv * 4.0 + 0.17));
                    bump = normalize(bump + float3(dn.x, dn.y, 0.0) * (_DetailStrength * 0.45));
                    float3 t = normalize(tRaw - geomN * dot(geomN, tRaw));
                    float3 b = cross(geomN, t) * i.tangent.w;
                    n = normalize(t * bump.x + b * bump.y + geomN * bump.z);
                }

                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = saturate(dot(n, lightDir));

                float3 ambient = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, n.y * 0.5 + 0.5) * ao;
                fixed3 albedoFinal = albedo * lerp(1.0, 0.65, metal);

                fixed4 col;
                col.rgb = _Color.rgb * i.vcolor.rgb * albedoFinal * (_LightColor0.rgb * ndl + ambient);

                // Блик: roughness задаёт ширину, metallic — цвет и силу; _Spec — множитель для диэлектриков
                float3 halfDir = normalize(lightDir + viewDir);
                float nh = saturate(dot(n, halfDir));
                float shininess = lerp(10.0, 150.0, 1.0 - rough);
                float specNorm = (shininess + 8.0) * 0.013926; // (n+8)/(8*pi) * 0.35
                float specMask = lerp(_Spec, 1.0, metal);
                float3 f0 = lerp(float3(0.04, 0.04, 0.04), albedoFinal * _Color.rgb, metal);
                float3 spec = _LightColor0.rgb * f0 * (pow(nh, shininess) * specNorm * ndl * specMask * (1.0 + metal * 0.8));
                float fres = pow(1.0 - saturate(dot(n, viewDir)), 5.0);
                spec += (_LightColor0.rgb * 0.4 + unity_AmbientSky.rgb) * f0 * fres * (0.25 + metal * 1.1) * (1.0 - rough * 0.7);
                col.rgb += min(spec, 3.0);

                // M32: мягкий контровой свет по краю силуэта — объём на фоне пустоши
                float rim = pow(1.0 - saturate(dot(n, viewDir)), 3.0) * _Rim;
                col.rgb += (_LightColor0.rgb * 0.5 + unity_AmbientSky.rgb) * rim;
                col.a = _Color.a;

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
