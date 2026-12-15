Shader "CatTang/ClosingEyes"
{
    Properties
    {
        [PerRendererData] _MainTex ("Last frame", 2D) = "black" {}
        _Close ("Closure", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Close;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float4 pos : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(pos);
                o.uv = uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 q = i.uv * 2 - 1;
                float t = _Close;
                // 윗눈꺼풀이 조금 더 깊이 내려오며 양 끝부터 닫힌다.
                float aperture = lerp(1.18, -.17, t) - q.x*q.x * (.06 + .31*t);
                float edge = abs(q.y + .135*t + .025*t*q.x);
                float light = 1 - smoothstep(aperture - .09, aperture + .09, edge);
                float lod = t * (4.6 + .75 * dot(q,q));
                float2 d = _MainTex_TexelSize.xy * (exp2(lod) - 1) * .52;
                half3 col = tex2Dlod(_MainTex, float4(i.uv + d, 0, lod)).rgb;
                col += tex2Dlod(_MainTex, float4(i.uv - d, 0, lod)).rgb;
                col += tex2Dlod(_MainTex, float4(i.uv + float2(d.x,-d.y), 0, lod)).rgb;
                col += tex2Dlod(_MainTex, float4(i.uv + float2(-d.x,d.y), 0, lod)).rgb;
                col *= .25;
                col = lerp(col, dot(col, half3(.299,.587,.114)) * half3(.88,.85,1), t*.72);
                return half4(col * light * (1 - t*t), 1);
            }
            ENDHLSL
        }
    }
}
