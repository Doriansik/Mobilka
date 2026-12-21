// Blysk + fala uderzeniowa na kwadracie zwroconym do kamery (billboard).
// Pierscien rozszerza sie (ease-out) i gasnie, srodek daje krotki bialy blysk. Additive.
Shader "Mobilka/SpaceShockwave"
{
    Properties
    {
        _Progress ("Progress 0..1", Range(0, 1)) = 0
        _Flash ("Flash 0..1", Range(0, 1)) = 1
        _Seed ("Seed", Float) = 0
        _RingColor ("Ring Color", Color) = (0.6, 0.8, 1, 1)
        _FlashColor ("Flash Color", Color) = (1, 0.95, 0.85, 1)
        _Intensity ("Intensity", Float) = 1.5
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
            float _Flash;
            float _Seed;
            fixed4 _RingColor;
            fixed4 _FlashColor;
            float _Intensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 d = i.uv - 0.5;
                float r = length(d) * 2.0; // 0 = srodek, 1 = srodek boku kwadratu
                float p = _Progress;

                // pierscien: promien rosnie z ease-out, robi sie szerszy i gasnie
                float ringR = 1.0 - pow(1.0 - p, 3.0);
                float w = 0.04 + 0.08 * p;
                // szum po kacie (przez cos/sin, zeby nie bylo szwu), pierscien jest "postrzepiony"
                float2 c = d / max(length(d), 1e-4);
                float nz = SpaceNoise(float3(c * 4.0, p * 3.0 + _Seed));
                float x = (r - ringR) / w;
                float ring = exp(-x * x) * (1.0 - p) * (1.0 - p) * (0.6 + 0.8 * nz);

                // blysk: ostry srodek + miekka poswiata
                float flash = (exp(-r * r * 18.0) + exp(-r * r * 4.0) * 0.4) * _Flash;

                float3 col = _RingColor.rgb * ring * _Intensity + _FlashColor.rgb * flash;
                return fixed4(col, 0.0);
            }
            ENDCG
        }
    }
}
