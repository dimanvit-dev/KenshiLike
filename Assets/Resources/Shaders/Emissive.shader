// M38: эмиссивный шейдер — днём обычный цвет (стекло/тусклая лампа), ночью HDR-свечение
// (bloom в PostFX): окна домов, фонари, пламя. _AlwaysOn = 1 для огня (горит всегда),
// иначе яркость зависит от глобального _KLNight (0 день .. 1 ночь из DayNightCycle).
Shader "KenshiLike/Emissive"
{
    Properties
    {
        _Color ("Day / off color", Color) = (0.12, 0.11, 0.10, 1)
        _EmissionColor ("Emission (HDR)", Color) = (2.4, 1.55, 0.65, 1)
        _Flicker ("Flicker", Range(0, 1)) = 0
        _AlwaysOn ("Always on", Range(0, 1)) = 0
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
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _EmissionColor;
            float _Flicker;
            float _AlwaysOn;
            float _KLNight;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 vcolor : COLOR;
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.vcolor = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float night = lerp(saturate(_KLNight), 1.0, saturate(_AlwaysOn));
                float fl = 1.0 + _Flicker * (sin(_Time.y * 13.0 + i.vcolor.r * 10.0) * 0.18
                                            + sin(_Time.y * 29.0) * 0.08);
                fixed3 day = _Color.rgb * i.vcolor.rgb;
                fixed3 em = _EmissionColor.rgb * i.vcolor.rgb * fl;
                fixed4 col = fixed4(lerp(day, em, night), 1.0);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }

    Fallback "Unlit/Texture"
}
