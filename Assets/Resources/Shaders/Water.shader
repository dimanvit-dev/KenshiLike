// B-84: выразительная вода — сине-бирюзовая палитра, бегущая рябь, блик/Fresnel.
//Queue=Transparent, ZWrite off — рисуется после непрозрачного, скрывается
//рельефом через depth test. Шейдер неосвещаемый: colour постоянен, ночью не
//становится чёрным (туман лишь затемняет дальнюю воду).
Shader "KenshiLike/Water"
{
    Properties
    {
        _Color ("Color", Color) = (0.10, 0.42, 0.56, 0.68)
        _GlossColor ("Gloss Color", Color) = (0.72, 0.94, 1.00, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _GlossColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wpos : TEXCOORD0;
                fixed4 vcolor : COLOR;
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata v)
            {
                // Лёгкая волна: две синусоиды по миру во времени (B-84: рябь)
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                wp.y += sin(wp.x * 0.21 + _Time.y * 1.1) * 0.05
                      + sin(wp.z * 0.17 - _Time.y * 0.8) * 0.06;

                v2f o;
                o.pos = UnityObjectToClipPos(float4(wp, 1.0));
                o.wpos = wp;
                o.vcolor = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // B-84: бегущая рябь — две перекрещенные синусоиды по мировым координатам
                float ripple = sin(i.wpos.x * 0.33 + i.wpos.z * 0.21 + _Time.y * 0.9) * 0.5 + 0.5;
                float ripple2 = sin(i.wpos.x * 0.11 - i.wpos.z * 0.29 - _Time.y * 0.6) * 0.5 + 0.5;

                fixed4 col = _Color * i.vcolor;
                col.rgb *= 0.88 + 0.24 * ripple;                       // лёгкая рябь яркости
                col.rgb += _GlossColor.rgb * (ripple * ripple2) * 0.10; // блики на гребнях волн

                // B-84: Fresnel — взгляд под углом к плоскости даёт бирюзово-белую полосу
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.wpos);
                float fresnel = pow(1.0 - saturate(abs(viewDir.y)), 3.0);
                col.rgb += _GlossColor.rgb * fresnel * 0.35;

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}