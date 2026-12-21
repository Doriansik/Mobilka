// Fala uderzeniowa + blysk jako JEDNA czastka (ParticleSystem), wyglad jak Mobilka/SpaceShockwave.
// Postep 0..1 = wiek czastki (custom vertex stream AgePercent -> TEXCOORD0.z),
// seed szumu = StableRandom.x (TEXCOORD0.w), kolor pierscienia = kolor czastki. Additive.
Shader "Mobilka/ShockwaveParticle"
{
    Properties
    {
        _FlashColor ("Flash Color", Color) = (1, 0.95, 0.85, 1)
        _FlashDecay ("Flash Decay (na cale zycie)", Float) = 9.6
        _Intensity ("Intensity", Float) = 1.5
        _RingFill ("Max promien pierscienia / pol boku quada", Range(0.3, 1)) = 0.75
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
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

            fixed4 _FlashColor;
            float _FlashDecay;
            float _Intensity;
            float _RingFill;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float4 uv     : TEXCOORD0; // xy = UV, z = AgePercent, w = StableRandom.x
            };

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float4 color : COLOR;
                float4 uv    : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 d = i.uv.xy - 0.5;
                // r = 1 przy koncowym promieniu pierscienia; brzeg quada dalej (1/_RingFill), zeby krawedz sie miescila
                float r = length(d) * 2.0 / _RingFill;
                float p = saturate(i.uv.z);
                float seed = i.uv.w * 100.0;

                float ringR = 1.0 - pow(1.0 - p, 3.0);
                float w = 0.04 + 0.08 * p;
                float2 c = d / max(length(d), 1e-4);
                float nz = SpaceNoise(float3(c * 4.0, p * 3.0 + seed));
                float x = (r - ringR) / w;
                float ring = exp(-x * x) * (1.0 - p) * (1.0 - p) * (0.6 + 0.8 * nz);

                float flash = (exp(-r * r * 18.0) + exp(-r * r * 4.0) * 0.4) * exp(-p * _FlashDecay);

                float3 col = i.color.rgb * ring * _Intensity + _FlashColor.rgb * flash;
                return fixed4(col * i.color.a, 0.0);
            }
            ENDCG
        }
    }
}
