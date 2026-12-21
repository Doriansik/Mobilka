// Czastka plomienia silnika rakietowego: miekki krazek liczony z UV (bez tekstury),
// kolor z ParticleSystem (vertex color), mieszanie addytywne.
Shader "Mobilka/RocketExhaust"
{
    Properties
    {
        _Intensity ("Intensity", Float) = 3.5
        _Softness ("Softness", Range(0.5, 4)) = 1.5
        _HaloScale ("Halo Scale", Float) = 3
        _HaloColor ("Halo Color", Color) = (0.25, 0.45, 1, 1)
        _HaloStrength ("Halo Strength", Float) = 0.05
        _HaloFalloff ("Halo Falloff", Float) = 2
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend One One
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Intensity;
            float _Softness;
            float _HaloScale;
            float4 _HaloColor;
            float _HaloStrength;
            float _HaloFalloff;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float4 color : COLOR;
                float2 uv    : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv * 2.0 - 1.0);              // 0 srodek, 1 krawedz quada
                float core = pow(saturate(1.0 - r * _HaloScale), _Softness); // plomien w srodkowej 1/_HaloScale
                float halo = pow(saturate(1.0 - r), _HaloFalloff);           // otoczka na calym quadzie
                float3 c = i.color.rgb * core * _Intensity + _HaloColor.rgb * halo * _HaloStrength;
                return fixed4(c * i.color.a, 1);
            }
            ENDCG
        }
    }
}
