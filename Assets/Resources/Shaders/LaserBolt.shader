// Pocisk laserowy: kwadrat (Quad) rozciagniety wzdluz lokalnej osi Y obiektu i zawsze obrocony
// szeroka strona do kamery (billboard wokol osi lotu). Biały rdzen + kolorowa poswiata,
// zaokraglone konce, lekkie migotanie. Additive - swieci na tle kosmosu.
// Dlugosc = localScale.y, szerokosc = localScale.x.
Shader "Mobilka/LaserBolt"
{
    Properties
    {
        _Color ("Glow Color", Color) = (1, 0.15, 0.1, 1)
        _CoreColor ("Core Color", Color) = (1, 0.92, 0.88, 1)
        _Intensity ("Intensity", Float) = 1.5
        _CoreWidth ("Core Width", Range(0.01, 1)) = 0.2
        _GlowWidth ("Glow Width", Range(0.05, 1)) = 0.55
        _Flicker ("Flicker", Range(0, 1)) = 0.15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _CoreColor;
            float _Intensity;
            float _CoreWidth;
            float _GlowWidth;
            float _Flicker;

            struct appdata
            {
                float4 vertex : POSITION; // Quad Unity: x,y w -0.5..0.5
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos    : SV_POSITION;
                float2 uv     : TEXCOORD0;
                float  aspect : TEXCOORD1; // dlugosc / szerokosc
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 center = unity_ObjectToWorld._m03_m13_m23;
                float3 axisFull = unity_ObjectToWorld._m01_m11_m21;          // lokalne Y w swiecie (z dlugoscia)
                float width = length(unity_ObjectToWorld._m00_m10_m20);      // lokalne X (szerokosc)
                float3 axis = normalize(axisFull);

                // bok pocisku prostopadly do osi lotu i do kierunku na kamere
                float3 toCam = normalize(_WorldSpaceCameraPos - center);
                float3 side = cross(axis, toCam);
                float sl = length(side);
                if (sl < 1e-4)
                {
                    // leci prosto w kamere / od kamery - dowolny bok
                    float3 helper = abs(axis.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0);
                    side = normalize(cross(axis, helper));
                }
                else
                {
                    side /= sl;
                }

                float3 world = center + axisFull * v.vertex.y + side * (width * v.vertex.x);
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1.0));
                o.uv = v.uv;
                o.aspect = length(axisFull) / max(width, 1e-4);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // x: w poprzek -1..1, y: wzdluz -1..1
                float x = (i.uv.x - 0.5) * 2.0;
                float y = (i.uv.y - 0.5) * 2.0;

                // odleglosc od odcinka srodkowego w jednostkach pol-szerokosci -> zaokraglone konce
                float along = max(abs(y) * i.aspect - (i.aspect - 1.0), 0.0);
                float d = length(float2(x, along)); // 0 = os pocisku, 1 = brzeg

                float core = exp(-(d * d) / (_CoreWidth * _CoreWidth));
                float glow = exp(-(d * d) / (_GlowWidth * _GlowWidth)) * saturate(1.0 - d);

                float flicker = 1.0 - _Flicker * (0.5 + 0.5 * sin(_Time.y * 60.0 + i.uv.y * 20.0));
                float3 col = (_CoreColor.rgb * core + _Color.rgb * glow) * _Intensity * flicker;
                return fixed4(col, 0.0);
            }
            ENDCG
        }
    }
}
