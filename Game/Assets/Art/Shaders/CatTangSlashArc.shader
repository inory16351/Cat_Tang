// 사신 낫 참격 (SlashArc.cs): 속이 꽉 찬 초승달 한 장.
// UV.x = 꼬리(0) → 머리(1), UV.y = 폭 (0 = 바깥 날, 1 = 안쪽 끝, 0 미만 = 날 바깥 번짐)
// 바깥 날만 희고 → 진홍 → 검붉은 안쪽. 식으면 꼬리 · 안쪽부터 붓결대로 찢겨 사라짐
Shader "CatTang/SlashArc"
{
    Properties
    {
        _MainTex ("Flow (R grain)", 2D) = "gray" {}
        _Color ("Body", Color) = (1, 0.05, 0.13, 1)
        _DeepColor ("Inner", Color) = (0.2, 0.01, 0.1, 1)
        _HotColor ("Edge", Color) = (1, 0.95, 0.93, 1)
        _Hot ("Edge power", Float) = 2.2
        _Age ("Age after swing", Range(0, 1)) = 0
        _Seed ("Seed", Float) = 0
        _Line ("Veil line width (0 = off)", Float) = 0   // 4장: 바깥은 선명한 선, 안쪽은 반투명 막
        _Rim ("White edge share", Range(0, 1)) = 0.42   // 흰 날이 차지하는 폭. 보스 · 일반 적은 0.24
        [HideInInspector] _StBit ("Stencil bit", Float) = 64   // 엇갈린 참격끼리 서로를 파먹지 않게 한 장마다 다른 칸
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+6" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Stencil { Ref [_StBit] ReadMask [_StBit] WriteMask [_StBit] Comp NotEqual Pass Replace }   // 칸 경계가 두 번 칠해지지 않게
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color, _DeepColor, _HotColor;
                float _Hot, _Age, _Seed, _Line, _Rim;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; return o; }

            float Brush(float s, float a)
            {
                float v = 0, u = frac(s * 0.28 + _Seed * 1.7), w = saturate(a) * 0.3 + 0.15 + frac(_Seed) * 0.4;
                for (int n = 0; n < 4; n++) v += SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, float2(u, w + (n - 1.5) * 0.007), 0).r * 0.25;
                return v;
            }

            half4 frag(V i) : SV_Target
            {
                float s = saturate(i.uv.x), a = i.uv.y / max(i.uv.z, 1e-4), e = saturate(_Age);
                float cool = 1 - e;
                if (_Line > 0)
                {
                    // 붉은 반투명 초승달 + 바깥 테두리의 선명한 선 + 선 둘레로 번지는 빛
                    float w = max(i.uv.z, 1e-4), y = i.uv.y;
                    float lw = _Line * smoothstep(0, 0.6, s) * smoothstep(0, 0.05, 1 - s);   // 머리가 굵고 꼬리는 바늘
                    float px = max(fwidth(y), 1e-5);
                    float band = smoothstep(-px, px, y) * (1 - smoothstep(lw - px, lw + px, y));
                    float core = 1 - smoothstep(lw * 0.5 - px, lw * 0.5 + px, abs(y - lw * 0.5) * 2);
                    float d = max(max(-y, y - lw), 0) / (_Line * 2.6);
                    float halo = saturate(1 - d); halo *= halo * smoothstep(0.05, 0.6, s) * smoothstep(0, 0.06, 1 - s);
                    float grain = Brush(s, a);
                    float veil = y < 0 ? 0 : lerp(0.3, 0.62, grain) * (1 - smoothstep(0.3, 1, a)) * smoothstep(0, 0.3, s);
                    float soft = saturate(1 - e * 1.6);                      // 막이 먼저 옅어지고 선이 남음
                    float stay = 1 - smoothstep(0.75, 1, e);
                    float al = max(band * stay, max(halo * 0.5 * stay, veil * soft));
                    float3 k = lerp(_Color.rgb, _HotColor.rgb * _Hot, core * band);
                    return half4(k * al + _Color.rgb * halo * 0.55 * stay, al);
                }
                // 날 바깥으로 번지는 빛
                float g = saturate(1 + a / 0.5);
                float glow = (a < 0 ? g * g * g : 1) * smoothstep(0.1, 0.8, s) * (1 - smoothstep(0.93, 1, s)) * cool * cool * 0.85;
                float4 o = float4(_Color.rgb * glow * step(a, 0.0), 0);
                if (a < 0) return o;

                float b = Brush(s, a);
                float inner = smoothstep(0.0, 0.1, 1 - a - 0.3 * Brush(s * 2.3, 0.5));   // 안쪽 끝은 붓끝처럼 들쭉날쭉 (띠가 따로 떨어지지 않게 길이 방향으로만)
                float field = b * 0.4 + (1 - a) * 0.12 + s * 0.6;   // 꼬리부터, 바깥 날만 선으로 남지 않게
                float cut = e * 1.35 - 0.1;
                float alive = smoothstep(cut - 0.035, cut + 0.035, field);
                float body = inner * alive * smoothstep(0, 0.03, a);

                float rim = lerp(_Rim, 0.0, smoothstep(0, 0.65, e)) * smoothstep(0.02, 0.55, s);
                float white = 1 - smoothstep(rim - 0.05, rim + 0.05, a + (b - 0.5) * 0.16);
                float deep = smoothstep(0.5, 0.74, a + (b - 0.5) * 0.4 + e * 0.1);
                float3 c = lerp(_Color.rgb * (0.85 + 0.35 * b), _DeepColor.rgb, deep);
                c = lerp(c, _HotColor.rgb * lerp(_Hot, 1.0, e), white);
                return half4(c * body, body * 0.96);
            }
            ENDHLSL
        }
    }
}
