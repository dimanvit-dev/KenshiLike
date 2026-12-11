// Прототип воды: полупрозрачный плоский цвет без освещения + туман.
// Queue=Transparent, ZWrite off — рисуется после непрозрачного, скрывается
// рельефом через depth test.
Shader "KenshiLike/Water"
{
    Properties
    {
        _Color ("Color", Color) = (0.30, 0.33, 0.26, 0.78)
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

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 vcolor : COLOR;
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata v)
            {
                // Лёгкая волна: две синусоиды по миру во времени
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                wp.y += sin(wp.x * 0.21 + _Time.y * 1.1) * 0.05
                      + sin(wp.z * 0.17 - _Time.y * 0.8) * 0.06;

                v2f o;
                o.pos = UnityObjectToClipPos(float4(wp, 1.0));
                o.vcolor = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = _Color * i.vcolor;
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}