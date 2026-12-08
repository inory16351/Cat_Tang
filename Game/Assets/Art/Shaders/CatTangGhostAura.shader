// 유령 오라 셰이더 (2026-11-25 사용자: 미련 원혼 "주변에 오라처럼 광 효과 넣어서 연출")
// 몸 메시를 법선 방향으로 _Inflate만큼 부풀린 껍데기에 가장자리(프레넬) 빛을 더함 → 실루엣 둘레로 번지는 후광
// - FxPart가 넣는 _Heat(1 → 0 식음) · _Dissolve(0 → 1 사라짐)를 그대로 받아 몸과 같이 밝아졌다 흐려짐
// - 아지랑이: 높이 · 시간에 따라 껍데기가 살짝 일렁이고 빛 세기가 위로 흘러가며 깜빡임
Shader "CatTang/GhostAura"
{
    Properties
    {
        _Color ("Color", Color) = (0.45, 0.52, 1, 1)
        _CoreColor ("Core Color", Color) = (0.85, 0.9, 1, 1)
        _Intensity ("Intensity", Range(0, 8)) = 2.2
        _Inflate ("Inflate", Range(0, 0.3)) = 0.06
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.2
        _Wobble ("Wobble", Range(0, 0.1)) = 0.025
        _Heat ("Heat", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Seed ("Seed", Float) = 0
        _Flicker ("Flame Flicker (0 = off, ToonFire와 같은 식)", Range(0, 1)) = 0
        _FlickerHeight ("Flicker Full Height (object Y)", Float) = 0.7
        [HideInInspector] _SurfaceFlow ("Surface Flow", Vector) = (0,0,1,1)
        [HideInInspector] _SurfaceTime ("Surface Time", Float) = 0
        [HideInInspector] _SurfaceAge ("Surface Age", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+5" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Back

        Pass
        {
            Name "Aura"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _CoreColor;
                half _Intensity, _Inflate, _RimPower, _Wobble, _Heat, _Dissolve, _Seed;
                float _Flicker, _FlickerHeight;
                float4 _SurfaceFlow;
                float _SurfaceTime, _SurfaceAge;
            CBUFFER_END
            #include "CatTangSurfaceFlow.hlsl"

            // 2026-12-07 불꽃 빛 껍질: CatTangToonFire의 FlickerOS와 똑같은 식 (같은 메시 · 같은 자리면 불꽃과 함께 일렁임)
            float FHash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float FNoise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(FHash(i + float3(0, 0, 0)), FHash(i + float3(1, 0, 0)), f.x),
                                 lerp(FHash(i + float3(0, 1, 0)), FHash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(FHash(i + float3(0, 0, 1)), FHash(i + float3(1, 0, 1)), f.x),
                                 lerp(FHash(i + float3(0, 1, 1)), FHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }
            float3 FlickerOS(float3 p)
            {
                if (_SurfaceFlow.x > 0.5) return SurfaceDeform(p);
                if (_Flicker <= 0) return p;
                float h = saturate(p.y / max(0.01, _FlickerHeight));
                h = h * h;
                float t = _Time.y;
                float3 q = float3(p.x * 2.3, p.z * 2.3, 0.37);
                float a = FNoise(q + float3(0, 0, t * 3.1)) - 0.5;
                float b = FNoise(q * 1.7 + float3(5.2, 1.3, t * 4.3)) - 0.5;
                float c = FNoise(q * 0.9 + float3(2.1, 8.4, t * 2.2)) - 0.5;
                p.y *= 1 + _Flicker * h * (a * 1.3 + 0.15 * sin(t * 9 + p.x * 4 + p.z * 3));
                p.x += _Flicker * h * b * 0.35 * max(0.3, _FlickerHeight);
                p.z += _Flicker * h * c * 0.35 * max(0.3, _FlickerHeight);
                return p;
            }

            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 nW : TEXCOORD0; float3 vW : TEXCOORD1; float h : TEXCOORD2; float3 pOS : TEXCOORD3; };

            V vert(A i)
            {
                V o;
                float t = _Time.y * 2.6 + _Seed;
                float w = sin(i.pos.y * 9.0 + t) * 0.5 + sin(i.pos.x * 13.0 - t * 1.3) * 0.5;
                float3 p = FlickerOS(i.pos.xyz) + i.n * (_Inflate + w * _Wobble);
                float3 pw = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(pw);
                o.nW = TransformObjectToWorldNormal(i.n);
                o.vW = GetWorldSpaceViewDir(pw);
                o.h = i.pos.y;
                o.pOS = i.pos.xyz;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.nW), v = normalize(i.vW);
                half facing = saturate(dot(n, v));
                half rim = pow(1 - facing, _RimPower);
                // 위로 흘러가는 빛 띠 (아지랑이)
                half flow = 0.75 + 0.25 * sin(i.h * 14.0 - _Time.y * 6.0 + _Seed);
                half life = saturate(_Heat * 0.7 + 0.3) * saturate(1 - _Dissolve * 1.2);
                half3 c = lerp(_Color.rgb, _CoreColor.rgb, rim * rim * _Heat);
                if (_SurfaceFlow.x > 0.5)
                {
                    float coverage = smoothstep(0, 0.14, SurfaceCoverage(i.pOS));
                    flow *= coverage * (1 - smoothstep(0.65, 1, _SurfaceAge));
                    rim = max(rim, _SurfaceFlow.x > 1.5 ? 0.16 : 0.06);
                    c = lerp(_Color.rgb, _CoreColor.rgb, 0.12 * rim);
                }
                return half4(c * rim * flow * life * _Intensity, 0);
            }
            ENDHLSL
        }
    }
}
