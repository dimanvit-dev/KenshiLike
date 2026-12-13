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
        _SandTex ("Sand", 2D) = "white" {}
        _RockTex ("Rock", 2D) = "white" {}
        _GrassTex ("Grass", 2D) = "white" {}
        _MudTex ("Mud", 2D) = "white" {}
        _RuinsTex ("Ruins stone", 2D) = "white" {}
        _TexScale ("Terrain texture scale", Float) = 0.08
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
            sampler2D _SandTex, _RockTex, _GrassTex, _MudTex, _RuinsTex;
            float _TexScale;

            // Растровые текстуры биомов: 0 — пустошь, 1 — скалы, 2 — джунгли,
            // 3 — болото, 4 — руины. У пропсов и построек альфа 1 => код 5, текстура не берётся.
            fixed3 SampleBiome(int idx, float2 uv)
            {
                if (idx <= 0) return tex2D(_SandTex, uv).rgb;
                if (idx == 1) return tex2D(_RockTex, uv).rgb;
                if (idx == 2) return tex2D(_GrassTex, uv).rgb;
                if (idx == 3) return tex2D(_MudTex, uv).rgb;
                return tex2D(_RuinsTex, uv).rgb;
            }

            fixed3 TerrainAlbedo(float code, float2 wp)
            {
                // Два масштаба, чтобы рисунок не «строчил» одинаковыми плитками
                float2 uv1 = wp * _TexScale;
                float2 uv2 = wp * (_TexScale * 0.37) + 0.37;
                int base = (int)floor(code);
                float f = code - floor(code);
                fixed3 a = SampleBiome(base, uv1) * 0.65 + SampleBiome(base, uv2) * 0.35;
                if (f < 0.01) return a;
                fixed3 b = SampleBiome(base + 1, uv1) * 0.65 + SampleBiome(base + 1, uv2) * 0.35;
                return lerp(a, b, f);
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
                // Растровая текстура биома; у пропсов/построек (альфа 1 => код 5) — плоский цвет
                float code = i.vcolor.a * 5.0;
                fixed3 albedo = 1.0;
                if (code < 4.5) albedo = TerrainAlbedo(code, i.worldPos.xz);
                col.rgb = _Color.rgb * i.vcolor.rgb * lighting * albedo;
                col.a = _Color.a;

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}