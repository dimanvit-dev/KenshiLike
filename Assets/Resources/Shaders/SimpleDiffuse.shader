// Основной шейдер мира KenshiLike (M35: PBR-каналы, 512-текстуры, anti-tiling,
// варианты _v2, detail/wear-текстуры).
//
// WHY: в билдах Unity вырезает неиспользуемые шейдеры (shader stripping),
// поэтому Shader.Find("Standard") в собранной игре возвращает null.
// Этот шейдер лежит в папке Resources — ассеты оттуда не вырезаются никогда.
//
// M35: текстуры биомов/построек упакованы в Texture2DArray (GameShaders собирает
// их из PNG): 5 базовых + 5 _v2 слоёв земли, 4+4 слоя построек. Это укладывается
// в лимит 16 сэмплеров D3D11 (6 массивов + 4 общие текстуры = 10).
//
// Что умеет:
//  - земля: 5 биомов, базовый и второй (_v2) комплект (альбедо/нормаль/маска),
//    смешение вариантов по крупной зоне мира, 3 масштаба выборки с поворотом
//    (anti-tiling), макро-вариация цвета, detail-текстура + микро-нормаль,
//    блендинг камня на крутых склонах, маска износа/пыли;
//  - постройки/пропы: трипланарная проекция базового и _v2 комплекта,
//    detail-фактура, макро-вариация, износ/ржавчина;
//  - PBR-подобное освещение: AO в ambient, roughness -> Blinn-Phong блик,
//    metallic -> окраска блика и приглушение диффуза;
//  - туман сцены, двусторонние грани, вершинные цвета.
Shader "KenshiLike/SimpleDiffuse"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)

        // --- земля: массивы текстур (срезы 0..4 базовые, 5..9 — _v2) ---
        _TerrainAlbedoArr ("Terrain albedo array", 2DArray) = "" {}
        _TerrainNormalArr ("Terrain normal array", 2DArray) = "" {}
        _TerrainPackedArr ("Terrain PBR array (AO,Rough,Metal,Height)", 2DArray) = "" {}

        // --- постройки/пропы (срезы 0..3 базовые: wood/stone/roof/plaster, 4..7 — _v2) ---
        _PropAlbedoArr ("Prop albedo array", 2DArray) = "" {}
        _PropNormalArr ("Prop normal array", 2DArray) = "" {}
        _PropPackedArr ("Prop PBR array", 2DArray) = "" {}

        _TerrainBump ("Terrain bump", Float) = 0.95
        _TexScale ("Terrain texture scale", Float) = 0.08
        _PropScale ("Prop texture scale", Float) = 0.45
        _PropBump ("Prop bump", Float) = 1.0

        // --- общие текстуры (Textures/Shared) ---
        _DetailTerrain ("Detail terrain (0.5 = neutral)", 2D) = "gray" {}
        _DetailProps ("Detail props (0.5 = neutral)", 2D) = "gray" {}
        _DetailNormal ("Detail normal", 2D) = "bump" {}
        _WearNoise ("Wear (R dirt, G scratch, B rust, A cavity)", 2D) = "black" {}
        _DetailStrength ("Detail strength", Range(0, 2)) = 0.6
        _MacroStrength ("Macro variation", Range(0, 1)) = 0.4
        _WearStrength ("Wear strength", Range(0, 2)) = 0.6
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
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color;
            float _TexScale;
            float _TerrainBump;
            float _PropScale;
            float _PropBump;
            float _DetailStrength;
            float _MacroStrength;
            float _WearStrength;
            float _KLWetness; // M38: 0..1 влажность от дождя (WeatherVisuals)

            UNITY_DECLARE_TEX2DARRAY(_TerrainAlbedoArr);
            UNITY_DECLARE_TEX2DARRAY(_TerrainNormalArr);
            UNITY_DECLARE_TEX2DARRAY(_TerrainPackedArr);
            UNITY_DECLARE_TEX2DARRAY(_PropAlbedoArr);
            UNITY_DECLARE_TEX2DARRAY(_PropNormalArr);
            UNITY_DECLARE_TEX2DARRAY(_PropPackedArr);

            sampler2D _DetailTerrain, _DetailProps, _DetailNormal, _WearNoise;

            // ----- процедурный шум для макро-вариации и выбора зоны варианта -----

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

            float Fbm2(float2 p)
            {
                return VNoise(p) * 0.65 + VNoise(p * 2.17 + 13.1) * 0.35;
            }

            float2 Rot2(float2 p, float a)
            {
                float s = sin(a), c = cos(a);
                return float2(p.x * c - p.y * s, p.x * s + p.y * c);
            }

            // ----- выборка массивов текстур биомов -----

            fixed3 SampleBiome(int idx, float2 uv)
            {
                return UNITY_SAMPLE_TEX2DARRAY(_TerrainAlbedoArr, float3(uv, (float)idx)).rgb;
            }

            fixed3 SampleBiome2(int idx, float2 uv)
            {
                return UNITY_SAMPLE_TEX2DARRAY(_TerrainAlbedoArr, float3(uv, (float)(idx + 5))).rgb;
            }

            float4 SampleBiomeP(int idx, float2 uv)
            {
                return UNITY_SAMPLE_TEX2DARRAY(_TerrainPackedArr, float3(uv, (float)idx));
            }

            float4 SampleBiomeP2(int idx, float2 uv)
            {
                return UNITY_SAMPLE_TEX2DARRAY(_TerrainPackedArr, float3(uv, (float)(idx + 5)));
            }

            fixed3 SampleBiomeNormal(int idx, float2 uv)
            {
                return UnpackNormal(UNITY_SAMPLE_TEX2DARRAY(_TerrainNormalArr, float3(uv, (float)idx)));
            }

            fixed3 SampleBiomeNormal2(int idx, float2 uv)
            {
                return UnpackNormal(UNITY_SAMPLE_TEX2DARRAY(_TerrainNormalArr, float3(uv, (float)(idx + 5))));
            }

            // Слой биома: 3 масштаба/поворота (anti-tiling), смешение базового
            // и _v2 комплекта по крупной зоне мира.
            void TerrainLayer(int idx, float2 uvA, float2 uvB, float2 uvC, float zone,
                out fixed3 albedo, out float4 pbr, out float3 nrm)
            {
                fixed3 aBase = SampleBiome(idx, uvA) * 0.58 + SampleBiome(idx, uvB) * 0.42;
                fixed3 aVar = SampleBiome2(idx, uvC);
                albedo = lerp(aBase, aBase * 0.45 + aVar * 0.55, zone);

                float3 nBase = normalize(SampleBiomeNormal(idx, uvA) * 0.58 + SampleBiomeNormal(idx, uvB) * 0.42);
                float3 nVar = SampleBiomeNormal2(idx, uvC);
                nrm = normalize(lerp(nBase, (nBase + nVar) * 0.5, zone));

                float4 pBase = SampleBiomeP(idx, uvA);
                float4 pVar = SampleBiomeP2(idx, uvC);
                pbr = lerp(pBase, pVar, zone);
            }

            // ----- трипланар для пропов/построек (массивы текстур) -----

            fixed3 TriplanarPropAlbedo(float3 wp, float3 n, float scale, float3 off, float slice)
            {
                float3 w = abs(n);
                w = w * w * w * w;
                w /= max(0.0001, w.x + w.y + w.z);
                fixed3 x = UNITY_SAMPLE_TEX2DARRAY(_PropAlbedoArr, float3(wp.zy * scale + off.xy, slice)).rgb;
                fixed3 y = UNITY_SAMPLE_TEX2DARRAY(_PropAlbedoArr, float3(wp.xz * scale + off.yz, slice)).rgb;
                fixed3 z = UNITY_SAMPLE_TEX2DARRAY(_PropAlbedoArr, float3(wp.xy * scale + off.zx, slice)).rgb;
                return x * w.x + y * w.y + z * w.z;
            }

            float4 TriplanarPropPacked(float3 wp, float3 n, float scale, float3 off, float slice)
            {
                float3 w = abs(n);
                w = w * w * w * w;
                w /= max(0.0001, w.x + w.y + w.z);
                float4 x = UNITY_SAMPLE_TEX2DARRAY(_PropPackedArr, float3(wp.zy * scale + off.xy, slice));
                float4 y = UNITY_SAMPLE_TEX2DARRAY(_PropPackedArr, float3(wp.xz * scale + off.yz, slice));
                float4 z = UNITY_SAMPLE_TEX2DARRAY(_PropPackedArr, float3(wp.xy * scale + off.zx, slice));
                return x * w.x + y * w.y + z * w.z;
            }

            // Приближённая трипланарная карта нормалей: тангенциальные xy
            // проецируются в мировое возмущение по каждой оси.
            float3 TriplanarPropNormal(float3 wp, float3 n, float scale, float3 off, float slice)
            {
                float3 w = abs(n);
                w = w * w * w * w;
                w /= max(0.0001, w.x + w.y + w.z);
                float3 tx = UnpackNormal(UNITY_SAMPLE_TEX2DARRAY(_PropNormalArr, float3(wp.zy * scale + off.xy, slice)));
                float3 ty = UnpackNormal(UNITY_SAMPLE_TEX2DARRAY(_PropNormalArr, float3(wp.xz * scale + off.yz, slice)));
                float3 tz = UnpackNormal(UNITY_SAMPLE_TEX2DARRAY(_PropNormalArr, float3(wp.xy * scale + off.zx, slice)));
                float3 px = float3(0.0, tx.y, tx.x);
                float3 py = float3(ty.x, 0.0, ty.y);
                float3 pz = float3(tz.x, tz.y, 0.0);
                return px * w.x + py * w.y + pz * w.z;
            }

            void PropLayer(float slice, float3 wp, float3 n, float zone,
                out fixed3 albedo, out float4 pbr, out float3 perturb)
            {
                float3 off1 = float3(0.0, 0.0, 0.0);
                float3 off2 = float3(0.37, 0.61, 0.23);
                fixed3 aBase = TriplanarPropAlbedo(wp, n, _PropScale, off1, slice);
                fixed3 aVar = TriplanarPropAlbedo(wp, n, _PropScale * 1.27, off2, slice + 4.0);
                albedo = lerp(aBase, aBase * 0.5 + aVar * 0.5, zone);
                float3 pb = TriplanarPropNormal(wp, n, _PropScale, off1, slice);
                float3 pv = TriplanarPropNormal(wp, n, _PropScale * 1.27, off2, slice + 4.0);
                perturb = lerp(pb, (pb + pv) * 0.5, zone);
                float4 pBase = TriplanarPropPacked(wp, n, _PropScale, off1, slice);
                float4 pVar = TriplanarPropPacked(wp, n, _PropScale * 1.27, off2, slice + 4.0);
                pbr = lerp(pBase, pVar, zone);
            }

            // Detail-фактура пропов (трипланарно, из одной текстуры)
            fixed3 TriplanarDetail(float3 wp, float3 n, float scale)
            {
                float3 w = abs(n);
                w = w * w * w * w;
                w /= max(0.0001, w.x + w.y + w.z);
                fixed3 x = tex2D(_DetailProps, wp.zy * scale).rgb;
                fixed3 y = tex2D(_DetailProps, wp.xz * scale + 0.37).rgb;
                fixed3 z = tex2D(_DetailProps, wp.xy * scale + 0.71).rgb;
                return x * w.x + y * w.y + z * w.z;
            }

            float4 TriplanarWear(float3 wp, float3 n, float scale)
            {
                float3 w = abs(n);
                w = w * w * w * w;
                w /= max(0.0001, w.x + w.y + w.z);
                float4 x = tex2D(_WearNoise, wp.zy * scale);
                float4 y = tex2D(_WearNoise, wp.xz * scale + 0.37);
                float4 z = tex2D(_WearNoise, wp.xy * scale + 0.71);
                return x * w.x + y * w.y + z * w.z;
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
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 geomN = normalize(i.worldNormal);
                // Двустороннее освещение: нормаль разворачивается к камере
                if (dot(geomN, viewDir) < 0.0) geomN = -geomN;

                float3 n = geomN;
                float3 wp = i.worldPos;
                float2 pxz = wp.xz;

                // Код поверхности: у земли 0..4, у пропов/построек 4.6..4.9, 5 — плоский цвет
                float code = i.vcolor.a * 5.0;

                fixed3 albedo = 1.0;
                float4 pbr = float4(1.0, 0.8, 0.0, 0.5); // AO, roughness, metallic, height
                float wet = saturate(_KLWetness);
                float puddleMask = 0.0;

                if (code < 4.5)
                {
                    // --- земля ---
                    float2 uvA = pxz * _TexScale;
                    float2 uvB = Rot2(pxz * (_TexScale * 0.41), 0.63) + 0.37;
                    float2 uvC = Rot2(pxz * (_TexScale * 1.17), -0.41) + 0.71;
                    float zone = smoothstep(0.38, 0.62, Fbm2(pxz * 0.011 + 7.3));

                    int base = (int)floor(code);
                    float f = code - floor(code);
                    float3 tn;
                    TerrainLayer(min(base, 4), uvA, uvB, uvC, zone, albedo, pbr, tn);
                    if (f > 0.01)
                    {
                        fixed3 a2;
                        float4 p2;
                        float3 n2;
                        TerrainLayer(min(base + 1, 4), uvA, uvB, uvC, zone, a2, p2, n2);
                        albedo = lerp(albedo, a2, f);
                        pbr = lerp(pbr, p2, f);
                        tn = normalize(lerp(tn, n2, f));
                    }

                    // Камень на крутых склонах/обрывах (height/slope-блендинг)
                    float slopeW = saturate((0.78 - geomN.y) * 3.2) * 0.68;
                    if (slopeW > 0.01 && base != 1)
                    {
                        fixed3 aR;
                        float4 pR;
                        float3 nR;
                        TerrainLayer(1, uvA, uvB, uvC, zone, aR, pR, nR);
                        albedo = lerp(albedo, aR, slopeW);
                        pbr = lerp(pbr, pR, slopeW);
                        tn = normalize(lerp(tn, nR, slopeW));
                    }

                    // Detail-текстура (мелкая крошка) и микро-нормаль
                    float2 duv = Rot2(pxz * (_TexScale * 5.5), 0.37);
                    float3 dt = tex2D(_DetailTerrain, duv).rgb;
                    albedo *= lerp(float3(1.0, 1.0, 1.0), dt * 2.0, saturate(_DetailStrength * 0.6));
                    float3 dn = UnpackNormal(tex2D(_DetailNormal, Rot2(pxz * (_TexScale * 7.0), -0.29)));
                    tn = normalize(tn + float3(dn.x, dn.y, 0.0) * (_DetailStrength * 0.55));

                    // Макро-вариация цвета (крупные пятна, тёплое/холодное)
                    float macro = Fbm2(pxz * 0.021 + 3.7);
                    float cool = VNoise(pxz * 0.011 + 19.3);
                    float3 macroTint = lerp(float3(0.84, 0.82, 0.78), float3(1.08, 1.06, 1.02), macro);
                    macroTint *= lerp(float3(0.97, 0.99, 1.04), float3(1.04, 1.00, 0.95), cool);
                    albedo *= lerp(float3(1.0, 1.0, 1.0), macroTint, _MacroStrength);

                    // Износ/пыль (wear_noise.png)
                    float4 wear = tex2D(_WearNoise, Rot2(pxz * 0.035, 0.21)) * 0.6
                                + tex2D(_WearNoise, Rot2(pxz * 0.012, -0.33) + 0.23) * 0.4;
                    float dust = saturate(wear.r * 1.25 - 0.25) * _WearStrength * 0.5;
                    albedo = lerp(albedo, albedo * 0.80 + float3(0.11, 0.095, 0.07), dust);
                    pbr.r = saturate(pbr.r * lerp(1.0, 0.84, saturate(wear.a) * _WearStrength * 0.5));

                    // M38: дождь — мокрая земля темнеет, на ровных местах блестят лужи
                    if (wet > 0.001)
                    {
                        albedo *= lerp(1.0, 0.72, wet * 0.85);
                        pbr.g = lerp(pbr.g, 0.16, wet * 0.55);
                        float flatness = smoothstep(0.90, 0.985, geomN.y);
                        float pn = Fbm2(pxz * 0.11 + 41.3) * 0.72 + VNoise(pxz * 0.37 + 9.1) * 0.28;
                        puddleMask = smoothstep(0.64, 0.76, pn) * wet * flatness;
                        albedo = lerp(albedo, float3(0.045, 0.06, 0.08), puddleMask * 0.88);
                        pbr.g = lerp(pbr.g, 0.03, puddleMask);
                        pbr.r = lerp(pbr.r, 1.0, puddleMask * 0.7);
                    }

                    n = normalize(geomN + float3(tn.x, 0.0, tn.y) * _TerrainBump);
                }
                else if (code < 4.95)
                {
                    // --- постройки/пропы: wood(0) / stone(1) / roof(2) / plaster(3) ---
                    float zone = smoothstep(0.38, 0.62, Fbm2(pxz * 0.07 + wp.y * 0.05 + 11.0));
                    float3 perturb;
                    if (code < 4.65)
                        PropLayer(0.0, wp, geomN, zone, albedo, pbr, perturb);
                    else if (code < 4.75)
                        PropLayer(1.0, wp, geomN, zone, albedo, pbr, perturb);
                    else if (code < 4.85)
                        PropLayer(2.0, wp, geomN, zone, albedo, pbr, perturb);
                    else
                        PropLayer(3.0, wp, geomN, zone, albedo, pbr, perturb);

                    // Detail-фактура пропов
                    fixed3 dProp = TriplanarDetail(wp, geomN, _PropScale * 3.7);
                    albedo *= lerp(float3(1.0, 1.0, 1.0), dProp * 2.0, saturate(_DetailStrength * 0.55));

                    // Макро-вариация
                    float macro = Fbm2(pxz * 0.18 + wp.y * 0.07 + 11.0);
                    float3 macroTint = lerp(float3(0.86, 0.84, 0.80), float3(1.08, 1.06, 1.02), macro);
                    albedo *= lerp(float3(1.0, 1.0, 1.0), macroTint, _MacroStrength);

                    // Износ/пыль/ржавчина
                    float4 wear = TriplanarWear(wp, geomN, _PropScale * 0.75);
                    float metal = saturate(pbr.b);
                    float dust = saturate(wear.r * 1.2 - 0.25) * _WearStrength * 0.45;
                    albedo = lerp(albedo, albedo * 0.80 + float3(0.10, 0.09, 0.07), dust);
                    float rust = saturate(wear.b * 1.5 - 0.45) * metal * _WearStrength;
                    albedo = lerp(albedo, float3(0.42, 0.21, 0.09), rust * 0.45);
                    pbr.r = saturate(pbr.r * lerp(1.0, 0.82, saturate(wear.a) * _WearStrength * 0.5));
                    pbr.g = saturate(pbr.g + dust * 0.12 - rust * 0.08);

                    // M38: мокрые стены/крыши в дождь — темнее и глянцевее
                    if (wet > 0.001)
                    {
                        albedo *= lerp(1.0, 0.80, wet * 0.6);
                        pbr.g = lerp(pbr.g, 0.22, wet * 0.45);
                    }

                    n = normalize(geomN + perturb * _PropBump);
                }

                // --- PBR-подобное освещение ---
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = saturate(dot(n, lightDir));
                float3 halfDir = normalize(lightDir + viewDir);
                float nh = saturate(dot(n, halfDir));

                float ao = saturate(pbr.r);
                float rough = saturate(pbr.g);
                float metal = saturate(pbr.b);

                float3 ambient = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, n.y * 0.5 + 0.5) * ao;
                float3 colBase = _Color.rgb * i.vcolor.rgb;
                float3 albedoFinal = albedo * lerp(1.0, 0.62, metal);
                float3 diffuse = colBase * albedoFinal * (_LightColor0.rgb * ndl + ambient);

                // Blinn-Phong: roughness задаёт ширину блика, metallic — его цвет
                float shininess = lerp(8.0, 160.0, 1.0 - rough);
                float specNorm = (shininess + 8.0) * 0.013926; // (n+8)/(8*pi) * 0.35
                float3 f0 = lerp(float3(0.04, 0.04, 0.04), albedoFinal * colBase, metal);
                float3 spec = _LightColor0.rgb * f0 * (pow(nh, shininess) * specNorm * ndl);
                float fres = pow(1.0 - saturate(dot(n, viewDir)), 5.0);
                spec += (_LightColor0.rgb * 0.4 + unity_AmbientSky.rgb) * f0 * fres * (0.25 + metal * 1.1) * (1.0 - rough * 0.7);

                fixed4 col;
                col.rgb = diffuse + min(spec, 3.0);

                // M38: отражение неба в лужах по Fresnel
                if (puddleMask > 0.001)
                {
                    float fresW = pow(1.0 - saturate(dot(n, viewDir)), 3.5);
                    float3 skyRef = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, 0.85) * 1.05 + _LightColor0.rgb * 0.18;
                    col.rgb = lerp(col.rgb, skyRef, saturate(puddleMask * (0.25 + 0.42 * fresW)));
                }

                col.a = _Color.a;

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
