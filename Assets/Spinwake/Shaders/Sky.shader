Shader "Spinwake/Sky"
{
    Properties
    {
        _Top("Top", Color) = (0.2, 0.4, 0.8, 1)
        _Middle("Horizon", Color) = (0.9, 0.93, 0.98, 1)
        _Bottom("Below", Color) = (0.9, 0.93, 0.98, 1)
        _Sun("Sun", Color) = (1, 1, 1, 1)
        _Size("Sun size", Range(0, 0.2)) = 0.04
        _Halo("Sun halo", Range(0, 1)) = 0.3
        _Curve("How fast it darkens", Range(0.2, 2)) = 0.6
        _Stars("Stars", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            half4 _Top, _Middle, _Bottom, _Sun;
            float _Size, _Halo, _Curve, _Stars;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.dir = v.xyz; return o; }

            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }

            half4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half3 c = d.y > 0 ? lerp(_Middle.rgb, _Top.rgb, pow(d.y, _Curve)) : lerp(_Middle.rgb, _Bottom.rgb, saturate(-d.y * 4));
                float s = saturate(dot(d, normalize(_WorldSpaceLightPos0.xyz)));
                float disc = _Size > 0 ? smoothstep(cos(_Size), cos(_Size * 0.85), s) : 0;
                c += _Sun.rgb * (disc * 2 + pow(s, 24) * _Halo);
                if (_Stars > 0)
                {
                    float3 g = d * 90;
                    float3 cell = floor(g);
                    float n = Hash(cell);
                    float r = length(frac(g) - 0.5);
                    c += step(0.985, n) * smoothstep(0.22, 0.02, r) * _Stars * (0.4 + 0.6 * Hash(cell + 7));
                }
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
