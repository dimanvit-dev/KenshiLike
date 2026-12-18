// M31: вода — выразительная сине-бирюзовая гладь с волнами, рябью, бликом и Fresnel.
// Queue=Transparent+10, ZWrite off — рисуется после непрозрачного мира, видна в тумане/ночью.
Shader "KenshiLike/Water"
{
    Properties
    {
        _Color ("Color", Color) = (0.10, 0.42, 0.58, 0.72)
        _ShallowColor ("Shallow", Color) = (0.20, 0.62, 0.72, 1)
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
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _ShallowColor;
            float _WaveAmp;
            float _WaveSpeed;
            float _Glint;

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
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                // M31: бегущие волны по мировым координатам (видны как живая рябь)
                float t = _Time.y * _WaveSpeed;
                wp.y += sin(wp.x * 0.33 + t) * _WaveAmp
                      + sin(wp.z * 0.29 - t * 0.85) * _WaveAmp * 0.8;
                o.worldPos = wp;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));
                o.vcolor = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                // Fresnel: вода светлее и «стекляннее» при взгляде под углом
                float fres = pow(1.0 - saturate(viewDir.y), 2.2);

                // Две пересекающиеся бегущие ряби + солнечный блик
                float w1 = sin(i.worldPos.x * 0.62 + t * 1.3 + sin(i.worldPos.z * 0.41 + t) * 1.4);
                float w2 = sin(i.worldPos.z * 0.55 - t * 1.1 + sin(i.worldPos.x * 0.37 - t * 0.7) * 1.1);
                float ripple = saturate(0.5 + 0.5 * (w1 * 0.6 + w2 * 0.4));
                float glint = pow(saturate(w1 * 0.5 + 0.5), 18.0) * pow(saturate(w2 * 0.5 + 0.5), 12.0) * _Glint;
                float sparkle = pow(saturate(w2 * 0.5 + 0.5), 30.0) * _Glint * 0.25;

                fixed3 water = lerp(_Color.rgb, _ShallowColor.rgb, saturate(fres * 0.65 + ripple * 0.22));
                water += (glint + sparkle) * fixed3(0.80, 0.96, 1.0) * 0.62;

                fixed4 col = fixed4(water * i.vcolor.rgb, saturate(_Color.a + fres * 0.16));
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}
