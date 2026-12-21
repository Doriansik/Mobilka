// Kula ognia: sfera znieksztalcona szumem, kolor zaru z szumu, z czasem "wypala sie" od srodka
// klebow (rosnacy prog na szumie). Additive - swieci na czarnym tle kosmosu, bez sortowania.
Shader "Mobilka/SpaceFireball"
{
    Properties
    {
        _Progress ("Progress 0..1", Range(0, 1)) = 0
        _Seed ("Seed", Float) = 0
        _Displace ("Displace", Float) = 0.35
        _Intensity ("Intensity", Float) = 1.6
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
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
            #include "SpaceNoise.cginc"

            float _Progress;
            float _Seed;
            float _Displace;
            float _Intensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos         : SV_POSITION;
                float3 dir         : TEXCOORD0; // kierunek od srodka kuli (object space)
                float3 worldNormal : TEXCOORD1;
                float3 viewDir     : TEXCOORD2;
                float  bigNoise    : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 dir = normalize(v.vertex.xyz);
                float n = SpaceFbm(dir * 3.0 + _Seed + _Progress * 1.5);
                // sfera Unity ma promien 0.5 - wypychamy wierzcholki wg szumu, kule "klebia sie"
                float3 p = dir * (0.5 + (n - 0.45) * _Displace);

                o.pos = UnityObjectToClipPos(float4(p, 1.0));
                o.dir = dir;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = WorldSpaceViewDir(float4(p, 1.0));
                o.bigNoise = n;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float p = _Progress;
                float detail = SpaceFbm(i.dir * 6.0 + _Seed * 1.7 - p * 2.0);
                float n = i.bigNoise * 0.6 + detail * 0.6;

                // srodek kuli (powierzchnia na wprost kamery) jasniejszy, brzegi ciemniejsze
                float facing = abs(dot(normalize(i.viewDir), normalize(i.worldNormal)));

                // wypalanie: prog na szumie rosnie z czasem, slabe kleby znikaja pierwsze
                float threshold = p * 1.1;
                float erode = smoothstep(threshold - 0.15, threshold + 0.05, n);

                // temperatura: na starcie bialy blysk, potem stygnie do czerwieni
                float temp = saturate(n * 1.2 * (1.0 - p) * 1.3 + facing * 0.3 * (1.0 - p) + saturate(1.0 - p * 8.0));

                float3 col = SpaceHeatRamp(temp) * _Intensity * erode * (facing * 0.7 + 0.3);
                return fixed4(col, 0.0);
            }
            ENDCG
        }
    }
}
