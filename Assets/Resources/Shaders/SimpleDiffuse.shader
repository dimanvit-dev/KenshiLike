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
                col.rgb = _Color.rgb * i.vcolor.rgb * lighting;
                col.a = _Color.a;

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}