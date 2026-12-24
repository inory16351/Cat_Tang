// 시간 정지 (마지막 종소리, 2026-12-24 사용자: "이펙트가 너무 그림인게 티나서")
// 바닥에 그림을 깔지 않고 화면 자체를 바꾼다: 깊이로 각 픽셀의 월드 자리를 구해, 파동이 지나간 곳의 배경 · 적이 색을 잃고 식는다.
//   _Radius 파동 앞면(m) · _Inner 색이 돌아온 안쪽(m) · _Fade 전체 세기 · _Flash 터지는 순간 명암 반전 · _Settle 1 = 멈춘 뒤
// 고양이와 이펙트는 후처리 뒤(Vivid)에 그려져 제 색 그대로 남는다. 렌더러의 Opaque · Depth Texture 필요.
Shader "CatTang/TimeField"
{
    Properties
    {
        _Center ("Center", Vector) = (0, 0, 0, 0)
        _Radius ("Radius", Float) = 8
        _Inner ("Inner", Float) = 0
        _Reach ("Reach", Float) = 8
        _Fade ("Fade", Range(0, 1)) = 1
        _Flash ("Flash", Range(0, 1)) = 0
        _Settle ("Settle", Range(0, 1)) = 0
        _Band ("Border Band", Range(0, 1)) = 0
        _Left ("Time Left", Range(0, 1)) = 0
        _Cold ("Shadow Color", Color) = (0.1, 0.09, 0.13, 1)
        _Pale ("Light Color", Color) = (0.9, 0.9, 0.93, 1)
        _Edge ("Wave Color", Color) = (1, 0.86, 0.5, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-80" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "TimeField"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest Always
            Cull Off
            Blend One SrcAlpha     // 결과 = 새 색 + 원래 화면 x k (원래 화면을 남겨 선이 흐려지지 않음)
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Center;
                half4 _Cold, _Pale, _Edge;
                float _Radius, _Inner, _Reach;
                half _Fade, _Flash, _Settle, _Band, _Left;
            CBUFFER_END
            struct Attributes { float4 pos : POSITION; };
            struct Varyings { float4 pos : SV_POSITION; };
            Varyings vert(Attributes v) { Varyings o; o.pos = TransformObjectToHClip(v.pos.xyz); return o; }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.pos);
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);     // OpenGL은 깊이가 -1~1
                #endif
                float3 w = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float2 q = w.xz - _Center.xz;
                float warp = (noise(w.xz * 1.1) - 0.5) * 0.5 + (noise(w.xz * 3.7) - 0.5) * 0.16;   // 앞면이 자로 그은 원이 아니게
                float d = length(q), outer = d + warp * 0.55, inner = d + warp * 0.8;
                float back = _Radius - outer;
                half opening = step(0.01, _Inner), moving = 1 - _Settle;
                half inside = smoothstep(0, 0.12, back) * lerp(1, smoothstep(0, 0.35, inner - _Inner), opening);
                half lens = saturate(1 - abs(back - 0.35) / 0.9) * moving;
                half lens2 = saturate(1 - abs(inner - _Inner - 0.2) / 0.8) * step(outer, _Radius) * opening;
                half bend = max(lens, lens2);
                half shown = saturate(max(inside, bend) * _Fade * 8);
                if (shown < 0.01) return half4(0, 0, 0, 1);

                // 굴절: 앞면에서만 화면을 밀어 봄 + 색 갈라짐
                float2 cuv = ComputeNormalizedDeviceCoordinates(_Center.xyz, UNITY_MATRIX_VP);
                float2 dir = normalize(uv - cuv + 1e-5);
                float push = bend * bend * 0.03 * _Fade;
                half3 lo;
                lo.r = SampleSceneColor(uv - dir * push * 1.35).r;
                lo.g = SampleSceneColor(uv - dir * push).g;
                lo.b = SampleSceneColor(uv - dir * push * 0.65).b;

                // 멈춘 세계: 명암만 남기고 차갑게
                half lum = dot(lo, half3(0.3, 0.55, 0.15));
                half g = saturate(lum * 1.35 + 0.05);
                half3 cold = lerp(_Cold.rgb, _Pale.rgb, g * g * (3 - 2 * g)) * (0.55 + 0.6 * g);
                cold = lerp(cold, _Pale.rgb * saturate(1 - lum * 1.1), _Flash);

                // 열두 시 눈금: 바닥에 얹힌 가는 빛 (멈춘 뒤에만, 땅의 굴곡을 따라감)
                float turn = atan2(q.x, q.y) / 6.2831853 * 12;
                float off = abs(frac(turn + 0.5) - 0.5) * 6.2831853 / 12 * d;                        // 가장 가까운 눈금까지(m)
                float rim = d / max(_Reach, 0.1);
                half tick = exp(-off * off * 260) * smoothstep(0.8, 0.84, rim) * (1 - smoothstep(0.93, 0.97, rim));
                half3 light = _Edge.rgb * tick * 0.8 * _Settle * inside;
                float b = max(back, 0);
                // 멈춘 경계: 얇은 금빛 실선 + 안쪽으로 번지는 빛 / 달리는 앞면: 굵고 밝게
                light += _Edge.rgb * (exp(-abs(back - 0.07) * 26) * 0.9 + exp(-b * 2.6) * 0.16) * step(-0.02, back) * _Settle;
                light += _Edge.rgb * (exp(-abs(back - 0.1) * 9) * 1.5 + exp(-b * 1.7) * 0.4) * step(-0.25, back) * moving;
                light += lerp(_Edge.rgb, 1, 0.3) * exp(-abs(inner - _Inner) * 6) * 1.1 * step(outer, _Radius) * opening;

                // 해로운 정지장: 굵은 테두리 띠가 12시부터 시계 방향으로 남은 시간만큼 남음 + 안쪽에 비스듬한 줄무늬 (_Band 1일 때만)
                half band = smoothstep(0.915, 0.93, rim) * (1 - smoothstep(0.985, 1.0, rim)) * _Band * _Settle;
                half lit = step(frac(turn / 12), _Left);
                light += _Edge.rgb * band * lerp(0.12, 0.95, lit);
                half hatch = smoothstep(0.42, 0.5, abs(frac((w.x + w.z) * 0.55 - _Time.y * 0.12) - 0.5)) * _Band * _Settle * inside;
                light += _Edge.rgb * hatch * 0.22;

                half3 want = lerp(lo, cold, inside * _Fade) + light * _Fade;
                // 원래 화면을 얼마나 남길까: 어느 색도 넘치지 않는 만큼 (굴절된 자리는 0)
                half3 hi = SampleSceneColor(uv);
                half3 ratio = want / max(hi, 0.004);
                half k = min(0.62, min(ratio.r, min(ratio.g, ratio.b))) * (1 - saturate(bend * 3 * _Fade));
                half3 add = max(0, want - hi * k);
                return half4(add * shown, lerp(1, k, shown));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
