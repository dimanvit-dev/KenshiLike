// M37: шейдер травы — ветер в вершинном шейдере (покачивание по uv.y,
// глобальная сила ветра _KLWind растёт в пыльную бурю), мягкое освещение
// с пропусканием света на кончики, туман. Меш травы — двусторонние квады
// с нормалями вверх (GrassScatter.cs).
Shader "KenshiLike/Grass"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _WindStrength ("Wind Strength", Float) = 0.16
        _WindSpeed ("Wind Speed", Float) = 1.8
        _Translucency ("Translucency", Range(0, 1)) = 0.35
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
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color;
            float _WindStrength;
            float _WindSpeed;
            float _Translucency;
            float _KLWind;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0; // x — фаза травинки 0..1, y — 0 у корня, 1 у кончика
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 worldNormal : TEXCOORD0;
                fixed4 vcolor : COLOR;
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float sway = v.uv.y * v.uv.y;
                float phase = v.uv.x * 6.2831853;
                float t = _Time.y * _WindSpeed;
                float wind = _KLWind > 0.001 ? _KLWind : 1.0;
                float gust = sin(t + phase + wp.x * 0.15 + wp.z * 0.11);
                float flutter = sin(t * 2.7 + phase * 2.0 + wp.z * 0.35);
                float amp = _WindStrength * sway * wind;
                wp.x += (gust * 0.85 + flutter * 0.20) * amp;
                wp.z += (gust * 0.50 - flutter * 0.15) * amp;
                wp.y -= abs(gust) * amp * 0.22;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));
                o.worldNormal = fixed4(normalize(UnityObjectToWorldNormal(v.normal)), 0.0);
                o.vcolor = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.worldNormal.xyz);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = saturate(dot(n, lightDir));
                float3 ambient = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, n.y * 0.5 + 0.5);
                // Трава пропускает часть света: кончики не проваливаются в чёрное
                float3 lighting = _LightColor0.rgb * (ndl * 0.82 + 0.18 + _Translucency * 0.12) + ambient;
                fixed3 albedo = _Color.rgb * i.vcolor.rgb;
                fixed4 col = fixed4(albedo * lighting, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
