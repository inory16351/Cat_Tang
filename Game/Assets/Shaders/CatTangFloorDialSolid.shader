// 1장 '시계 시험' 바닥 시계판의 입체 부분 (2026-12-24 사용자: "이미지 티가 너무 많이 나서 … 블렌더 모델로 깎거나 좀더 자연스럽게").
// 나타나는 방식(손 자리에서 퍼지는 빛 앞머리) · 칸 물듦 · 번쩍임은 CatTang/FloorDial과 같은 값(_Origin · _Reveal · _Tint …)을 받고,
// 여기에 빛 · 그림자 · 금속 반사를 더했다. 불투명 + 깊이 기록, 사라질 땐 점점이 흩어짐(반투명으로 겹치면 입체가 뒤섞여 보임)
//   _Mode 0 = 장식(금 · 톱니 · 숫자), 1 = 사기 타일 칸.  _Metal 금속 느낌 · _Gloss 반들거림
Shader "CatTang/FloorDialSolid"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Mode ("Mode", Float) = 0
        _Metal ("Metal", Range(0, 1)) = 0
        _Gloss ("Gloss", Range(0, 1)) = 0.4
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _TintAmt ("Tint Amount", Range(0, 1)) = 0
        _Energy ("Energy Color", Color) = (1, 0.62, 0.22, 1)
        _Stain ("Stain (face mottle)", Color) = (0.58, 0.42, 0.72, 1)
        _Origin ("Origin (world)", Vector) = (0, 0, 0, 0)
        _Reveal ("Reveal Radius (world)", Float) = 999
        _Flow ("Flow", Range(0, 1)) = 0
        _Fade ("Fade", Range(0, 1)) = 1
        _Glow ("Glow", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+20" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color, _Tint, _Energy, _Stain;
            float4 _Origin;
            half _Mode, _TintAmt, _Flow, _Fade, _Glow, _Metal, _Gloss;
            float _Reveal;
        CBUFFER_END
        // 4x4 점무늬: 사라질 때 (빈칸이 고르게 늘어남)
        half Dither(float2 p)
        {
            uint2 q = (uint2)p & 3;
            const half m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            return (m[q.y * 4 + q.x] + 0.5) / 16;
        }
        // 빛 앞머리가 닿기 전엔 바닥 아래 잠겨 있다가 지나가는 순간 솟아오름
        float3 Rise(float3 w)
        {
            float front = _Reveal - distance(w.xz, _Origin.xz);
            float k = saturate(front / 1.6);
            w.y -= (1 - k) * (1 - k) * max(0, w.y - _Origin.y);
            return w;
        }
        ENDHLSL
        Pass
        {
            Name "FloorDialSolid"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            struct Attributes { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; half3 n : TEXCOORD2; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.w = Rise(TransformObjectToWorld(v.pos.xyz));
                o.pos = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv;
                return o;
            }
            float hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 q = floor(p), f = frac(p), u = f * f * (3 - 2 * f);
                return lerp(lerp(hash2(q), hash2(q + float2(1, 0)), u.x), lerp(hash2(q + float2(0, 1)), hash2(q + float2(1, 1)), u.x), u.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float d = distance(i.w.xz, _Origin.xz);
                float front = _Reveal - d;
                clip(front);
                clip(_Fade - Dither(i.pos.xy));
                half3 n = normalize(i.n), v = normalize(GetWorldSpaceViewDir(i.w));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.w));
                half3 col = _Color.rgb;
                // 때 · 긁힘: 넓은 얼룩은 부드럽게 (계단진 물감 얼룩이 그림처럼 보였음)
                half cloud = vnoise(i.w.xz * 0.7) * 0.65 + vnoise(i.w.xz * 2.3) * 0.35;
                half fine = vnoise(i.w.xz * 9);
                half tile = step(0.5, _Mode);
                col = lerp(col * (0.9 + 0.2 * cloud), lerp(col, col * lerp(1, _Stain.rgb, 0.55), smoothstep(0.42, 0.85, cloud)), tile);
                // 사기 실금: 잡음이 만나는 가는 선
                half crack = 1 - smoothstep(0, 0.035, abs(vnoise(i.w.xz * 1.15 + 7.3) - 0.5 + (fine - 0.5) * 0.05));
                col *= 1 - crack * 0.16 * tile;
                // 칸 물듦 (안전 = 초록, 위험 = 진홍): 유약 색이 바뀌고 테두리가 달아오름
                half edge = max(1 - smoothstep(0.02, 0.07, min(i.uv.x, 1 - i.uv.x)), smoothstep(0.94, 0.985, i.uv.y)) * tile;
                col = lerp(col, _Tint.rgb * (0.62 + 0.5 * dot(col, half3(0.3, 0.6, 0.1))), _TintAmt * 0.86 * tile);

                half wrap = saturate(dot(n, sun.direction) * 0.6 + 0.4);
                half shade = lerp(0.42, 1.0, smoothstep(0.25, 0.8, wrap)) * lerp(0.6, 1, sun.shadowAttenuation);
                half3 lit = col * (shade * lerp(half3(1, 1, 1), sun.color.rgb, 0.5) + SampleSH(n) * 0.18);
                // 금속: 하늘빛이 위, 땅빛이 아래로 비치는 띠 + 또렷한 반짝임
                half3 r = reflect(-v, n);
                half band = smoothstep(-0.1, 0.35, r.y) * (0.55 + 0.45 * smoothstep(0.75, 0.95, r.y + 0.08 * sin(r.x * 9)));
                lit = lerp(lit, col * lerp(half3(0.28, 0.16, 0.2), half3(1.25, 1.16, 1.02), band) * lerp(0.62, 1, sun.shadowAttenuation), _Metal);
                half spec = pow(saturate(dot(n, normalize(sun.direction + v))), lerp(14, 90, _Gloss)) * _Gloss * sun.shadowAttenuation;
                lit += spec * lerp(half3(1, 1, 1), col + 0.35, _Metal) * 0.9;
                lit += pow(1 - saturate(dot(n, v)), 4) * 0.22 * lerp(1, col, _Metal);

                lit += lerp(_Tint.rgb, 1, 0.35) * edge * _TintAmt * 0.75;
                // 손 자리에서 퍼지는 빛 물결 (칸에만)
                half wave = frac((d - _Time.y * 7.0) / 3.2);
                lit = lerp(lit, _Energy.rgb * 1.15 + 0.15, (1 - smoothstep(0, 0.22, wave)) * _Flow * tile * 0.28);
                half head = 1 - saturate(front / 1.1);
                lit = lerp(lit, _Energy.rgb * 1.3 + 0.2, head);
                lit = lerp(lit, 1, _Glow * 0.75);
                return half4(lit, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            V sv(A v)
            {
                V o; o.w = Rise(TransformObjectToWorld(v.pos.xyz));
                o.pos = TransformWorldToHClip(ApplyShadowBias(o.w, TransformObjectToWorldNormal(v.n), _LightDirection));
                #if UNITY_REVERSED_Z
                o.pos.z = min(o.pos.z, o.pos.w * UNITY_NEAR_CLIP_VALUE);
                #else
                o.pos.z = max(o.pos.z, o.pos.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 sf(V i) : SV_Target { clip(_Reveal - distance(i.w.xz, _Origin.xz)); clip(_Fade - Dither(i.pos.xy)); return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
