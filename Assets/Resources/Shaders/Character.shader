// Шейдер персонажа: Lambert + растровая текстура (bitmap из Resources), тонируемая цветом.
// Текстуры cloth/leather/skin/metal/wood — настоящие PNG-ассеты, сгенерированные
// инструментом Tools\gen_character_textures.ps1; шейдер больше не рисует узор кодом.
Shader "KenshiLike/Character"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0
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
            float _Spec;
            float _Rim;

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
                float3 n = normalize(i.worldNormal);
                // Двустороннее освещение: нормаль разворачивается к камере
                float3 viewDir = _WorldSpaceCameraPos - i.worldPos;
                if (dot(n, viewDir) < 0.0) n = -n;

                // Карта нормалей в тангенциальном пространстве (если у меша есть тангенты)
                float3 tRaw = i.tangent.xyz;
                if (dot(tRaw, tRaw) > 0.0001)
                {
                    float3 bump = UnpackNormalScale(tex2D(_BumpMap, i.uv), _BumpScale);
                    float3 t = normalize(tRaw - n * dot(n, tRaw));
                    float3 b = cross(n, t) * i.tangent.w;
                    n = normalize(t * bump.x + b * bump.y + n * bump.z);
                }

                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = saturate(dot(n, lightDir));

                float3 ambient = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, n.y * 0.5 + 0.5);
                fixed3 lighting = _LightColor0.rgb * ndl + ambient;

                // Растровая текстура: альбедо тонируется цветом материала и вершинным цветом
                fixed3 albedo = tex2D(_MainTex, i.uv).rgb;

                fixed4 col;
                col.rgb = _Color.rgb * i.vcolor.rgb * albedo * lighting;

                // Блик: сила задаётся материалом (металл блестит, ткань почти нет)
                float3 halfDir = normalize(lightDir + normalize(viewDir));
                float spec = pow(saturate(dot(n, halfDir)), 24.0) * _Spec;
                col.rgb += _LightColor0.rgb * spec;

                // M32: мягкий контровой свет по краю силуэта — объём на фоне пустоши
                float rim = pow(1.0 - saturate(dot(n, normalize(viewDir))), 3.0) * _Rim;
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
