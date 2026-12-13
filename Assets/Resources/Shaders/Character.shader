// Шейдер персонажа: Lambert + процедурная «текстура» одежды и металла.
// Рисунок считается в объектных координатах, поэтому не «плывёт» при движении.
// _Detail: 0 — ткань (плетение, грязь по низу), 1 — металл (шлифовка, потёртости, блик),
// промежуточные значения — кожа/смешанные поверхности.
Shader "KenshiLike/Character"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Detail ("Detail (0 cloth .. 1 metal)", Range(0.0, 1.0)) = 0.5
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
            float _Detail;

            float hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123); }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1.0, 0.0)), u.x),
                            lerp(hash21(i + float2(0.0, 1.0)), hash21(i + float2(1.0, 1.0)), u.x), u.y);
            }

            float fbm2(float2 p)
            {
                float v = 0.0;
                float a = 0.55;
                for (int k = 0; k < 3; k++)
                {
                    v += a * vnoise(p);
                    p = p * 2.07 + float2(13.7, 7.3);
                    a *= 0.5;
                }
                return v;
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
                float3 objPos : TEXCOORD2;
                fixed4 vcolor : COLOR;
                UNITY_FOG_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.objPos = v.vertex.xyz;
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

                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = saturate(dot(n, lightDir));

                float3 ambient = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, n.y * 0.5 + 0.5);
                fixed3 lighting = _LightColor0.rgb * ndl + ambient;

                float3 op = i.objPos;

                // --- ткань: плетение + зерно + грязь у подола ---
                float weave = sin(op.x * 120.0) * sin(op.y * 120.0) * 0.5 + 0.5;
                float grain = vnoise(op.xz * 26.0 + op.y * 17.0) - 0.5;
                float dirt = lerp(0.80, 1.0, saturate(op.y + 0.30));
                float cloth = (0.94 + 0.09 * weave + 0.06 * grain) * dirt;

                // --- металл: шлифовка, потёртости, мягкий блик ---
                float brushed = sin(op.y * 260.0 + vnoise(op.xz * 9.0) * 4.0) * 0.5 + 0.5;
                float wear = smoothstep(0.58, 0.82, fbm2(op.xz * 9.0 + op.y * 6.0));
                float metal = 0.94 + 0.05 * brushed - 0.08 * wear;

                // --- кожа/смешанные поверхности: мелкое зерно ---
                float skin = 0.97 + 0.04 * (vnoise(op.xz * 40.0 + op.y * 30.0) - 0.5);

                // 0 — ткань, 0.5 — кожа, 1 — металл
                float detail = _Detail < 0.5
                    ? lerp(cloth, skin, saturate(_Detail * 2.0))
                    : lerp(skin, metal, saturate((_Detail - 0.5) * 2.0));

                fixed4 col;
                col.rgb = _Color.rgb * i.vcolor.rgb * lighting * detail;

                // Блик на металле: чем «металличнее» деталь, тем заметнее
                float3 halfDir = normalize(lightDir + normalize(viewDir));
                float spec = pow(saturate(dot(n, halfDir)), 24.0) * 0.35 * saturate(_Detail * 2.0 - 0.4);
                col.rgb += _LightColor0.rgb * spec;
                col.a = _Color.a;

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
