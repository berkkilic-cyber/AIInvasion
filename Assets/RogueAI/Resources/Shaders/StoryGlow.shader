// Unlit pieces of the story scenes (1.3): glows, light beams, letters and plain bright planes.
// One pass without a LightMode tag, so it draws in URP with no variants to strip from a build.
Shader "RogueAI/StoryGlow"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Colour", Color) = (1,1,1,1)
        // 0 plain, 1 round glow, 2 beam (brightest at the top, soft at the edges), 3 letters (font texture), 4 soft patch
        _Shape ("Shape", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination", Float) = 10
        _ZWrite ("Depth write", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite [_ZWrite]
        Blend [_Src] [_Dst]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _Color;
            half _Shape;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; fixed4 color : COLOR; };

            v2f vert(appdata i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.uv = i.uv;
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.vertex).xyz;
                o.color = i.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 c = _Color;
                if (_Shape > 3.5) c.a *= smoothstep(1, 0.35, length(i.uv - 0.5) * 2);
                else if (_Shape > 2.5) c.a *= tex2D(_MainTex, i.uv).a;
                else if (_Shape > 1.5)
                {
                    half side = abs(dot(normalize(i.n), normalize(i.v)));
                    c.a *= side * side * i.uv.y * i.uv.y;
                }
                else if (_Shape > 0.5)
                {
                    half d = saturate(1 - length(i.uv - 0.5) * 2);
                    c.a *= d < 0.75 ? d / 0.75 * d / 0.75 * 0.35 : lerp(0.35, 1, (d - 0.75) / 0.25);
                }
                return c;
            }
            ENDCG
        }
    }
}
