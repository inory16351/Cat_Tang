Shader "CatTang/RewindDrum"
{
    Properties
    {
        [PerRendererData] _MainTex ("Rewind type atlas", 2D) = "white" {}
        _Digit ("Digit", Float) = 0
        _Old ("Previous", Float) = 0
        _Phase ("Phase", Float) = 1
        _Click ("Stop", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Digit, _Old, _Phase, _Click;
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            V vert(float4 pos:POSITION, float2 uv:TEXCOORD0, half4 c:COLOR)
            {
                V o;
                o.pos = UnityObjectToClipPos(pos);
                o.uv = uv;
                o.c = c;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                // One vertical strip. The old tile exits above, its successor enters below.
                float phase = smoothstep(0, 1, _Phase);
                float2 p = (i.uv - .5) / (1 + .045 * _Click) + .5;
                float y = p.y - phase;
                float index = y < 0 ? _Digit : _Old;
                float row = floor(index / 5);
                float2 cell = float2(index - 5 * row, 2 - row);
                float2 uv = (cell + float2(p.x, frac(y))) / float2(5, 3);
                half4 ink = tex2D(_MainTex, uv) * i.c;
                float edge = min(i.uv.y, 1 - i.uv.y);
                ink.a *= lerp(smoothstep(0, .16, edge), 1, abs(phase * 2 - 1));
                ink.rgb = lerp(ink.rgb, half3(1,.87,.55), .26 * _Click * ink.r);
                return ink;
            }
            ENDHLSL
        }
    }
}
