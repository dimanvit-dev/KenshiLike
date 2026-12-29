// M38: процедурная декаль крови на земле. Один меш на все пятна (BloodDecals.cs),
// uv = локальные координаты пятна (-1..1), uv2 = (время спавна, seed).
// Форма: рваное основное пятно с лепестками + капли-брызги вокруг, плавное
// растворение за _FadeTime секунд. Туман сцены применяется.
Shader "KenshiLike/BloodDecal"
{
    Properties
    {
        _FadeTime ("Fade time (s)", Float) = 70
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+5"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            float _FadeTime;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                o.uv2 = v.uv2;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv;
                float seed = i.uv2.y;
                float age = max(0.0, _Time.y - i.uv2.x);
                float fade = saturate(1.0 - age / max(1.0, _FadeTime));
                fade = fade * fade * (3.0 - 2.0 * fade);

                float r = length(p);
                float a = atan2(p.y, p.x);

                // Основное пятно: неровные лепестки от направления и seed
                float edge = 0.42 + 0.16 * sin(a * 3.0 + seed * 17.0)
                           + 0.10 * sin(a * 7.0 + seed * 29.0)
                           + 0.06 * sin(a * 11.0 + seed * 7.0);
                float blob = smoothstep(0.05, -0.03, r - edge);

                // Брызги-капли вокруг пятна
                float drops = 0.0;
                for (int k = 0; k < 9; k++)
                {
                    float fk = (float)k;
                    float ang = fk * 2.39996 + seed * 6.2831853;
                    float rad = 0.48 + 0.42 * frac(sin((fk + seed * 17.0) * 12.9898) * 43758.5453);
                    float2 dc = float2(cos(ang), sin(ang)) * rad;
                    float dr = 0.028 + 0.05 * frac(sin((fk * 1.7 + seed * 31.0) * 4.1414) * 43758.54);
                    drops = max(drops, smoothstep(dr, dr * 0.35, length(p - dc)));
                }

                // Мелкая неоднородность внутри пятна
                float grain = 0.85 + 0.15 * sin(p.x * 21.0 + seed * 13.0) * sin(p.y * 19.0 + seed * 23.0);
                float alpha = max(blob, drops * 0.8) * grain * fade * i.color.a;

                // Темнее в центре, светлее по краям (сгусток крови)
                fixed3 col = i.color.rgb * lerp(0.72, 1.05, saturate(1.0 - r * 0.8));
                fixed4 c = fixed4(col, saturate(alpha));
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
