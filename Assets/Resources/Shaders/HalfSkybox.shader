// Skybox "pol-HDRI": panorama rozpieta tylko na wycinku sfery wokol kierunku _Forward
// (domyslnie w dol, tam patrzy kamera). Mapowanie katowe jak equirectangular, wiec perspektywa
// jest prawdziwa (kolor zalezy od kierunku patrzenia). Poza wycinkiem - _BackColor.
// Przy _HFov:_VFov = 2:1 obraz 2:1 nie jest rozciagniety.
Shader "Mobilka/HalfSkybox"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Panorama", 2D) = "black" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Exposure ("Exposure", Range(0, 8)) = 1
        _HFov ("Horizontal coverage [deg]", Range(10, 360)) = 180
        _VFov ("Vertical coverage [deg]", Range(10, 180)) = 90
        _Forward ("Image center direction", Vector) = (0, -1, 0, 0)
        _Up ("Image up direction", Vector) = (0, 0, 1, 0)
        _BackColor ("Color outside image", Color) = (0, 0, 0, 1)
        _EdgeFade ("Edge fade (uv)", Range(0, 0.5)) = 0.05
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Tint;
            float _Exposure;
            float _HFov;
            float _VFov;
            float4 _Forward;
            float4 _Up;
            fixed4 _BackColor;
            float _EdgeFade;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz; // mesh skyboxa: pozycja wierzcholka = kierunek patrzenia
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);

                // baza: F = srodek obrazu, U = gora obrazu, R = prawo obrazu
                float3 F = normalize(_Forward.xyz);
                float3 U = normalize(_Up.xyz - F * dot(_Up.xyz, F));
                float3 R = cross(U, F);

                // katy kierunku wzgledem srodka obrazu: poziomo -180..180, pionowo -90..90
                float yaw = atan2(dot(d, R), dot(d, F));
                float pitch = asin(clamp(dot(d, U), -1.0, 1.0));
                float2 uv = float2(0.5 + yaw / radians(_HFov), 0.5 + pitch / radians(_VFov));

                // maska: 1 w srodku obrazu, miekko do 0 na krawedziach, 0 poza obrazem
                float2 m = smoothstep(0.0, max(_EdgeFade, 1e-4), uv) * smoothstep(0.0, max(_EdgeFade, 1e-4), 1.0 - uv);
                float mask = m.x * m.y;

                float3 img = tex2D(_MainTex, saturate(uv)).rgb * _Tint.rgb * _Exposure;
                return fixed4(lerp(_BackColor.rgb, img, mask), 1.0);
            }
            ENDCG
        }
    }
}
