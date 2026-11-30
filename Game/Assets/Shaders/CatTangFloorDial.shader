// 1장 보스 달리오스 '시각 패턴' 바닥 시계판 (메시 = Art/tools/blender_fx_floordial.py, 프리팹 = Resources/FX/Prefabs/FX_FloorDial)
// 2026-11-30 사용자: 손을 바닥에 짚고 에너지를 흘려보내는 듯 → 시계판이 손 짚은 자리(_Origin)에서 퍼져 나가며 나타나고(_Reveal = 월드 반지름),
//   짚고 있는 동안 손 자리에서 빛 물결이 시계판을 타고 계속 퍼짐(_Flow). 숫자 칸이 안전 범위 (로아 아르고스 피자처럼) → 칸마다 _Tint로 물듦
// _Mode 0 = 판 · 금 장식 · 숫자(단색 + 물결), 1 = 숫자 칸(안 → 밖 명암 + 칸 테두리 빛 + _Tint), 2 = 에너지 줄기(V 방향으로 빛 덩어리가 흘러 나감, _Grow까지만 보임)
// _Fade 전체 투명도, _Glow 흰 번쩍임 (FloorClock이 MaterialPropertyBlock으로 줌)
Shader "CatTang/FloorDial"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Mode ("Mode", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _TintAmt ("Tint Amount", Range(0, 1)) = 0
        _Energy ("Energy Color", Color) = (1, 0.62, 0.22, 1)
        _Stain ("Stain (face mottle)", Color) = (0.58, 0.42, 0.72, 1)
        _Origin ("Origin (world)", Vector) = (0, 0, 0, 0)
        _Reveal ("Reveal Radius (world)", Float) = 999
        _Flow ("Flow", Range(0, 1)) = 0
        _Grow ("Vein Grow", Range(0, 1)) = 1
        _Fade ("Fade", Range(0, 1)) = 1
        _Glow ("Glow", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "FloorDial"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Tint, _Energy, _Stain;
                float4 _Origin;
                half _Mode, _TintAmt, _Flow, _Grow, _Fade, _Glow;
                float _Reveal;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.uv = v.uv;
                return o;
            }
            float hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 q = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(hash2(q), hash2(q + float2(1, 0)), u.x), lerp(hash2(q + float2(0, 1)), hash2(q + float2(1, 1)), u.x), u.y);
            }
            float fbm(float2 p) { return (vnoise(p) * 0.6 + vnoise(p * 2.1 + 5.3) * 0.3 + vnoise(p * 4.3 + 1.7) * 0.1); }

            half4 frag(Varyings i) : SV_Target
            {
                half3 col = _Color.rgb;
                half a = _Color.a;
                if (_Mode > 1.5)
                {
                    // 에너지 줄기: 가운데가 밝은 심 + 바깥으로 흘러가는 빛 덩어리
                    half across = 1.0h - abs(i.uv.x * 2.0h - 1.0h);
                    half pulse = frac(i.uv.y * 3.0 - _Time.y * 2.2);
                    half blob = smoothstep(0.55h, 0.85h, pulse) * (1.0h - smoothstep(0.85h, 1.0h, pulse));
                    half core = step(0.45h, across);
                    col = lerp(_Energy.rgb * 0.8h, lerp(_Energy.rgb, 1.0h, 0.6h), saturate(core * 0.5h + blob * 0.9h));
                    a = saturate(step(0.08h, across) * (0.55h + 0.45h * blob)) * (1.0h - i.uv.y * 0.45h);
                    a *= step(i.uv.y, _Grow);
                    col = lerp(col, 1.0h, _Glow * 0.7h);
                    return half4(col, a * _Fade);
                }
                if (_Mode > 0.5)
                {
                    // 숫자 칸 = 달리오스 얼굴: 창백한 라벤더에 보라 얼룩(보스 텍스처처럼, 계단진 두 단) · 안쪽은 살짝 짙게
                    half v = i.uv.y;
                    col *= lerp(0.9h, 1.0h, step(0.4h, v));
                    float n = fbm(i.positionWS.xz * 0.45);
                    half stain = step(0.58h, n) * 0.55h + step(0.68h, n) * 0.45h;
                    col = lerp(col, col * _Stain.rgb, stain * 0.7h);
                    // 물듦 (안전 = 초록, 위험 = 진홍) + 물들면 칸 테두리 안쪽이 밝게 빛남
                    half edge = max(step(i.uv.x, 0.035h), step(0.965h, i.uv.x));
                    edge = max(edge, step(0.965h, v));
                    half3 tinted = lerp(col, _Tint.rgb * lerp(0.82h, 1.05h, step(0.4h, v)) * lerp(1.0h, 0.85h, stain), _TintAmt);
                    col = lerp(tinted, lerp(_Tint.rgb, 1.0h, 0.55h), edge * _TintAmt);
                    a = lerp(a, max(a, 0.9h), _TintAmt);
                }
                // 손 짚은 자리에서 퍼지는 빛 물결 (짚고 있는 동안)
                float d = distance(i.positionWS.xz, _Origin.xz);
                half wave = frac((d - _Time.y * 7.0) / 3.2);
                // 숫자 칸에만 옅게 (숫자 · 먹선까지 물들면 안 읽힘 — 몸에서 퍼지는 파장 고리가 따로 있음)
                half ring = (1.0h - smoothstep(0.0h, 0.16h, wave)) * _Flow * step(0.5h, _Mode);
                col = lerp(col, _Energy.rgb * 1.15h + 0.15h, ring * 0.35h);
                // 나타남: 손 자리에서 퍼지는 앞머리 (지나간 자리만 보임, 앞머리는 에너지 색으로 번쩍)
                float front = _Reveal - d;
                clip(front);
                half head = 1.0h - saturate(front / 1.1);
                col = lerp(col, _Energy.rgb * 1.3h + 0.2h, head);
                a = saturate(a + head * 0.5h);
                col = lerp(col, 1.0h, _Glow * 0.75h);
                a = saturate(a + _Glow * 0.25h);
                return half4(col, a * _Fade);
            }
            ENDHLSL
        }
    }
}
