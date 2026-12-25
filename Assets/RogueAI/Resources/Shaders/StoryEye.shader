// OVERSEER (1.3): one big red eye on a screen. The lids, the look and the pupil are numbers, so it can act.
Shader "RogueAI/StoryEye"
{
    Properties
    {
        _On ("On", Range(0,1)) = 0
        _Open ("Lids open", Float) = 1
        _Look ("Look (x, y)", Vector) = (0,0,0,0)
        _Iris ("Pupil size", Float) = 1
        _Aspect ("Width / height", Float) = 1.72
        _Clock ("Clock", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            half _On;
            float _Open, _Iris, _Aspect, _Clock;
            float4 _Look;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                const float R = 0.42;
                float2 p = float2((i.uv.x - 0.5) * _Aspect, i.uv.y - 0.5);

                // The room behind the glass.
                half3 c = lerp(half3(0.353, 0.051, 0.047), half3(0.086, 0.012, 0.02), saturate(length(p) / (0.6 * _Aspect)));

                // Two lids that meet at the corners.
                float along = p.x / (R * 1.75);
                float lid = max(0.02, _Open) * R * 1.02 * (1 - along * along);
                float inside = lid - abs(p.y);
                c += half3(1, 0.227, 0.133) * 0.55 * saturate(1 + inside / 0.13) * step(inside, 0) * step(abs(along), 1.15);

                float2 e = p - float2(_Look.x * R * 0.8, -_Look.y * R * 0.45);
                float iris = R * 0.72;
                float d = length(e) / iris;
                half3 eye = half3(1, 0.851, 0.788);
                half3 ring = d < 0.6 ? lerp(half3(1, 0.54, 0.235), half3(1, 0.176, 0.102), saturate((d - 0.2) / 0.4)) : lerp(half3(1, 0.176, 0.102), half3(0.553, 0.043, 0.043), saturate((d - 0.6) / 0.4));
                float spokes = abs(frac((atan2(e.y, e.x) / 6.2832 + _Clock * 0.024) * 18) - 0.5) * 2;
                ring *= 1 - 0.4 * smoothstep(0.86, 0.95, spokes) * step(0.5, d) * step(d, 0.93);
                float aa = 0.012;
                eye = lerp(eye, ring, smoothstep(1 + aa, 1 - aa, d));
                eye = lerp(eye, half3(0.1, 0.008, 0.016), smoothstep(0.42 * _Iris + aa, 0.42 * _Iris - aa, d));
                eye = lerp(eye, half3(1, 0.95, 0.918), smoothstep(0.11 + aa, 0.11 - aa, length(e - float2(-0.2, 0.24) * iris) / iris));
                c = lerp(c, eye, smoothstep(-0.004, 0.004, inside));

                float lines = i.uv.y * 74;
                c *= 1 - 0.22 * step(frac(lines), 0.375) * saturate(1.6 - fwidth(lines) * 3); // scan lines, left out where they would only shimmer
                c = lerp(half3(0.039, 0.016, 0.024), c, _On);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return half4(c * (1 + 0.35 * _On), 1);
            }
            ENDCG
        }
    }
}
