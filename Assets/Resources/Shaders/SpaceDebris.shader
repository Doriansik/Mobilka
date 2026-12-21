// Odlamki wybuchu. Kazdy trojkat meshu ma wlasne wierzcholki i w UV1..UV3 swoje dane
// (srodek, predkosc, os obrotu, czas zycia) - caly ruch liczy vertex shader z _ExplodeTime.
// Kosmos: brak grawitacji i oporu, odlamki leca ze stala predkoscia i stygna z zaru.
Shader "Mobilka/SpaceDebris"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("Color", Color) = (0.7, 0.7, 0.75, 1)
        _HeatIntensity ("Heat Intensity", Float) = 2
        _CoolTime ("Cool Time [s]", Float) = 1.2
        _ExplodeTime ("Explode Time [s]", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off // odlamki sie obracaja, widac obie strony

        Pass
        {
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            #include "SpaceNoise.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _HeatIntensity;
            float _CoolTime;
            float _ExplodeTime;

            struct appdata
            {
                float4 vertex   : POSITION;
                float3 normal   : NORMAL;
                float2 uv       : TEXCOORD0;
                float4 triCenter : TEXCOORD1; // xyz = srodek trojkata, w = losowa 0..1 ("centroid" to slowo kluczowe HLSL)
                float4 velocity : TEXCOORD2; // xyz = predkosc [j/s], w = predkosc obrotu [rad/s]
                float4 axis     : TEXCOORD3; // xyz = os obrotu, w = czas zycia [s]
            };

            struct v2f
            {
                float4 pos         : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float  heat        : TEXCOORD2;
            };

            // obrot wektora v wokol osi k o kat a (wzor Rodriguesa)
            float3 RotateAxis(float3 v, float3 k, float a)
            {
                float s, c;
                sincos(a, s, c);
                return v * c + cross(k, v) * s + k * dot(k, v) * (1.0 - c);
            }

            v2f vert(appdata v)
            {
                v2f o;
                float t = _ExplodeTime;
                float3 center = v.triCenter.xyz;
                float3 k = normalize(v.axis.xyz);
                float angle = v.velocity.w * t;
                float life = v.axis.w;

                // pod koniec zycia odlamek kurczy sie do zera
                float shrink = 1.0 - smoothstep(life * 0.7, life, t);

                float3 p = center + RotateAxis(v.vertex.xyz - center, k, angle) * shrink + v.velocity.xyz * t;
                float3 n = RotateAxis(v.normal, k, angle);

                o.pos = UnityObjectToClipPos(float4(p, 1.0));
                o.worldNormal = UnityObjectToWorldNormal(n);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                // zar gasnie wykladniczo, kazdy odlamek troche w innym tempie
                o.heat = exp(-t / (_CoolTime * (0.5 + v.triCenter.w)));
                return o;
            }

            fixed4 frag(v2f i, float facing : VFACE) : SV_Target
            {
                float3 n = normalize(i.worldNormal) * (facing > 0 ? 1.0 : -1.0);
                float ndl = saturate(dot(n, _WorldSpaceLightPos0.xyz));
                float3 albedo = tex2D(_MainTex, i.uv).rgb * _Color.rgb;
                float3 lit = albedo * (_LightColor0.rgb * ndl + ShadeSH9(float4(n, 1.0)));

                // rozgrzany odlamek: zar przykrywa kolor powierzchni, potem stygnie do zwyklego oswietlenia
                float h = i.heat;
                float3 col = lit * (1.0 - saturate(h * 1.5) * 0.6) + SpaceHeatRamp(h) * h * _HeatIntensity;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
