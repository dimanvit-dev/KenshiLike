// Тени от облаков: мягкие облачные пятна на рельефе.
// Рисуется поверх terrain-меша (тот же меш, смещение по нормали +0.06),
// прозрачный блендинг, fbm-шум со скроллом по времени — пятна плывут как облака.
Shader "KenshiLike/CloudShadow"
{
    Properties
    {
        _Strength ("Strength", Range(0.0, 1.0)) = 0.18
        _Scale ("Scale", Float) = 0.018
        _Speed ("Speed", Float) = 0.55
        _ShadowColor ("Shadow Color", Color) = (0.05, 0.08, 0.14, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Geometry+1"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            float _Strength;
            float _Scale;
            float _Speed;
            fixed4 _ShadowColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata v)
            {
                // Смещение вдоль нормали, чтобы не мерцало от z-fight с рельефом
                float3 p = v.vertex.xyz + v.normal * 0.06;
                v2f o;
                o.pos = UnityObjectToClipPos(float4(p, 1.0));
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1.0, 0.0)), u.x),
                            lerp(hash(i + float2(0.0, 1.0)), hash(i + float2(1.0, 1.0)), u.x), u.y);
            }

            // fbm: 3 октавы — пятнистая структура, похожая на облака
            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.55;
                for (int i = 0; i < 3; i++)
                {
                    v += a * valueNoise(p);
                    p = p * 2.07 + float2(13.7, 7.3);
                    a *= 0.5;
                }
                return v;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.worldPos.xz * _Scale + float2(_Time.y * _Speed, _Time.y * _Speed * 0.4);
                float n = fbm(p);

                // мягкие облачные пятна: плавные края, лёгкая прозрачность
                float alpha = smoothstep(0.62, 0.82, n) * _Strength; // реже и мягче: облачных пятен меньше
                fixed4 col = fixed4(_ShadowColor.rgb, alpha);

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}