// 시간의 주인 '모래폭풍' — 도는 모래벽 · 바닥 모래 소용돌이 (2026-12-24 사용자: "모래폭풍도 잘 안 보임")
//   uv.x = 둘레(0~1, 이음매 없음), uv.y = 벽 높이 또는 바닥 안→밖.  _Kind 0 = 벽, 1 = 바닥.  _Fade 나타남 · 사라짐
Shader "CatTang/Sandstorm"
{
    Properties
    {
        _Light ("Light Sand", Color) = (1, 0.83, 0.5, 1)
        _Sand ("Sand", Color) = (0.86, 0.55, 0.26, 1)
        _Dark ("Dark Sand", Color) = (0.42, 0.2, 0.2, 1)
        _Kind ("Kind", Float) = 0
        _Speed ("Speed", Float) = 0.5
        _Shear ("Shear", Float) = 0.35
        _Dense ("Density", Range(0, 1)) = 0.6
        _Seed ("Seed", Float) = 0
        _Fade ("Fade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Sandstorm"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Light, _Sand, _Dark;
                float _Kind, _Speed, _Shear, _Dense, _Seed, _Fade;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.pos = TransformObjectToHClip(v.pos.xyz); o.uv = v.uv; return o; }
            float h2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            // 둘레 방향으로 per칸마다 되풀이 → 이음매 없음
            float n2(float2 p, float per)
            {
                float2 i = floor(p), f = frac(p), u = f * f * (3 - 2 * f);
                float x0 = i.x - per * floor(i.x / per), x1 = i.x + 1 - per * floor((i.x + 1) / per);
                return lerp(lerp(h2(float2(x0, i.y)), h2(float2(x1, i.y)), u.x), lerp(h2(float2(x0, i.y + 1)), h2(float2(x1, i.y + 1)), u.x), u.y);
            }
            half4 frag(V i) : SV_Target
            {
                float a = i.uv.x + i.uv.y * _Shear - _Time.y * _Speed, h = i.uv.y;
                // 길게 끌린 모래 줄기 셋
                float big = n2(float2(a * 7, h * 2.2 + _Seed), 7);
                float mid = n2(float2((a - _Time.y * _Speed * 0.4) * 16, h * 6 + _Seed * 2), 16);
                float fine = n2(float2((a - _Time.y * _Speed * 0.9) * 46, h * 26 + _Seed * 3), 46);
                float body = big * 0.5 + mid * 0.32 + fine * 0.18;
                float top = _Kind < 0.5 ? smoothstep(1.0, 0.45, h + (big - 0.5) * 0.5) * smoothstep(0, 0.05, h)
                                        : smoothstep(0.12, 0.4, h) * smoothstep(1.0, 0.94, h);
                float dens = body * (0.55 + 0.75 * top) + (_Dense - 0.5) * 0.6;
                float solid = smoothstep(0.42, 0.5, dens), veil = smoothstep(0.2, 0.55, dens);
                half alpha = saturate(solid * 0.82 + veil * 0.3) * top * _Fade;
                half3 col = lerp(_Dark.rgb, _Sand.rgb, smoothstep(0.4, 0.53, dens));
                col = lerp(col, _Light.rgb, smoothstep(0.6, 0.66, dens));
                col = lerp(col, _Light.rgb * 1.15, step(0.8, fine) * 0.7);          // 반짝이는 낟알
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
