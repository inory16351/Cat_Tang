// Cat_Tang 툰 불꽃 셰이더 (URP, 3D 메시 이펙트용)
// - 빛 계산 없음. 가운데(카메라를 정면으로 보는 면)일수록 뜨겁고, 가장자리일수록 붉고 어두움 → 4단으로 딱 끊김
// - _Heat 1 → 0 으로 식으면 흰 심지가 사라지고 붉은색 → 그을린 갈색으로
// - _Dissolve 0 → 1 로 3D 노이즈 구멍이 뚫리며 사라짐 (구멍 가장자리는 주황 불테)
// - 외곽선: 뒤집은 겹, 같은 구멍으로 잘림 → 잉크 선이 있는 만화 불꽃
Shader "CatTang/ToonFire"
{
    Properties
    {
        _ColCore ("Core (white hot)", Color) = (1, 0.98, 0.86, 1)
        _ColHot ("Hot (yellow)", Color) = (1, 0.82, 0.25, 1)
        _ColMid ("Mid (orange)", Color) = (1, 0.45, 0.1, 1)
        _ColEdge ("Edge (red)", Color) = (0.78, 0.13, 0.08, 1)
        _ColAsh ("Ash (cooled)", Color) = (0.3, 0.17, 0.15, 1)
        _Heat ("Heat", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _NoiseScale ("Noise Scale", Float) = 3.2
        _Seed ("Seed", Float) = 0
        _Intensity ("HDR Intensity", Range(1, 4)) = 1.6
        _OutlineColor ("Outline Color", Color) = (0.16, 0.04, 0.05, 1)
        _OutlineWidth ("Outline Width (px)", Range(0, 10)) = 2.5
        _Flicker ("Flame Flicker (0 = off)", Range(0, 1)) = 0
        _FlickerHeight ("Flicker Full Height (object Y)", Float) = 0.7
        [HideInInspector] _SurfaceFlow ("Surface Flow", Vector) = (0,0,1,1)
        [HideInInspector] _SurfaceTime ("Surface Time", Float) = 0
        [HideInInspector] _SurfaceAge ("Surface Age", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+20" }

        HLSLINCLUDE
        #pragma multi_compile_instancing
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // 같은 메시 조각은 한 번에 그림 (GPU 인스턴싱, 2026-12-24 최적화). 값은 조각마다 다르므로 전부 인스턴스 값으로 받아 옴 → 셰이더 본문은 그대로
        #if defined(UNITY_INSTANCING_ENABLED)
        UNITY_INSTANCING_BUFFER_START(FxPer)
            UNITY_DEFINE_INSTANCED_PROP(half4, _ColCore)
            UNITY_DEFINE_INSTANCED_PROP(half4, _ColHot)
            UNITY_DEFINE_INSTANCED_PROP(half4, _ColMid)
            UNITY_DEFINE_INSTANCED_PROP(half4, _ColEdge)
            UNITY_DEFINE_INSTANCED_PROP(half4, _ColAsh)
            UNITY_DEFINE_INSTANCED_PROP(half, _Heat)
            UNITY_DEFINE_INSTANCED_PROP(half, _Dissolve)
            UNITY_DEFINE_INSTANCED_PROP(half, _NoiseScale)
            UNITY_DEFINE_INSTANCED_PROP(half, _Seed)
            UNITY_DEFINE_INSTANCED_PROP(half, _Intensity)
            UNITY_DEFINE_INSTANCED_PROP(float, _Flicker)
            UNITY_DEFINE_INSTANCED_PROP(float, _FlickerHeight)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SurfaceFlow)
            UNITY_DEFINE_INSTANCED_PROP(float, _SurfaceTime)
            UNITY_DEFINE_INSTANCED_PROP(float, _SurfaceAge)
            UNITY_DEFINE_INSTANCED_PROP(half4, _OutlineColor)
            UNITY_DEFINE_INSTANCED_PROP(half, _OutlineWidth)
        UNITY_INSTANCING_BUFFER_END(FxPer)
        static half4 _ColCore;
        static half4 _ColHot;
        static half4 _ColMid;
        static half4 _ColEdge;
        static half4 _ColAsh;
        static half _Heat;
        static half _Dissolve;
        static half _NoiseScale;
        static half _Seed;
        static half _Intensity;
        static float _Flicker;
        static float _FlickerHeight;
        static float4 _SurfaceFlow;
        static float _SurfaceTime;
        static float _SurfaceAge;
        static half4 _OutlineColor;
        static half _OutlineWidth;
        void LoadFx()
        {
            _ColCore = UNITY_ACCESS_INSTANCED_PROP(FxPer, _ColCore);
            _ColHot = UNITY_ACCESS_INSTANCED_PROP(FxPer, _ColHot);
            _ColMid = UNITY_ACCESS_INSTANCED_PROP(FxPer, _ColMid);
            _ColEdge = UNITY_ACCESS_INSTANCED_PROP(FxPer, _ColEdge);
            _ColAsh = UNITY_ACCESS_INSTANCED_PROP(FxPer, _ColAsh);
            _Heat = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Heat);
            _Dissolve = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Dissolve);
            _NoiseScale = UNITY_ACCESS_INSTANCED_PROP(FxPer, _NoiseScale);
            _Seed = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Seed);
            _Intensity = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Intensity);
            _Flicker = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Flicker);
            _FlickerHeight = UNITY_ACCESS_INSTANCED_PROP(FxPer, _FlickerHeight);
            _SurfaceFlow = UNITY_ACCESS_INSTANCED_PROP(FxPer, _SurfaceFlow);
            _SurfaceTime = UNITY_ACCESS_INSTANCED_PROP(FxPer, _SurfaceTime);
            _SurfaceAge = UNITY_ACCESS_INSTANCED_PROP(FxPer, _SurfaceAge);
            _OutlineColor = UNITY_ACCESS_INSTANCED_PROP(FxPer, _OutlineColor);
            _OutlineWidth = UNITY_ACCESS_INSTANCED_PROP(FxPer, _OutlineWidth);
        }
        #else
        CBUFFER_START(UnityPerMaterial)
            half4 _ColCore, _ColHot, _ColMid, _ColEdge, _ColAsh;
            half _Heat, _Dissolve, _NoiseScale, _Seed, _Intensity;
            float _Flicker, _FlickerHeight;
            float4 _SurfaceFlow;
            float _SurfaceTime, _SurfaceAge;
            half4 _OutlineColor;
            half _OutlineWidth;
        CBUFFER_END
        void LoadFx() { }
        #endif
        #include "CatTangSurfaceFlow.hlsl"

        float Hash(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i + float3(0, 0, 0)), Hash(i + float3(1, 0, 0)), f.x),
                             lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                             lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        // 물체 기준 좌표 노이즈 (크기 · 방향이 바뀌어도 무늬가 따라감)
        float Fbm(float3 p)
        {
            p = p * _NoiseScale + _Seed * 7.13;
            return Noise(p) * 0.65 + Noise(p * 2.1 + 3.7) * 0.35;
        }

        // 2026-12-07 불꽃 일렁임 (사용자: 자연스러운 플레임 효과): 물체 기준 높이(y)에 비례해 위로 늘었다 줄고 옆으로 흔들림 — 밑동은 고정
        // _Flicker 0이면 아무것도 안 함 (다른 불 이펙트는 그대로)
        float3 FlickerOS(float3 p)
        {
            if (_SurfaceFlow.x > 0.5) return SurfaceDeform(p);
            if (_Flicker <= 0) return p;
            float h = saturate(p.y / max(0.01, _FlickerHeight));
            h = h * h;
            float t = _Time.y;
            float3 q = float3(p.x * 2.3, p.z * 2.3, 0.37);   // 씨앗 무관 → 같은 메시의 빛 껍질(GhostAura)과 똑같이 흔들림
            float a = Noise(q + float3(0, 0, t * 3.1)) - 0.5;
            float b = Noise(q * 1.7 + float3(5.2, 1.3, t * 4.3)) - 0.5;
            float c = Noise(q * 0.9 + float3(2.1, 8.4, t * 2.2)) - 0.5;
            p.y *= 1 + _Flicker * h * (a * 1.3 + 0.15 * sin(t * 9 + p.x * 4 + p.z * 3));
            p.x += _Flicker * h * b * 0.35 * max(0.3, _FlickerHeight);
            p.z += _Flicker * h * c * 0.35 * max(0.3, _FlickerHeight);
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "Fire"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); LoadFx();
                float3 pOS = FlickerOS(v.positionOS.xyz);
                o.positionOS = v.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(pOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); LoadFx();
                float n = Fbm(i.positionOS);
                clip(SurfaceCoverage(i.positionOS));
                clip(n - _Dissolve * 1.05);
                float3 N = normalize(i.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float facing = saturate(dot(N, V));
                // 열: 정면일수록 높고, 노이즈로 경계를 일렁이게, 식을수록 전체가 내려감
                float h = lerp(0.3, 1.0, facing) * sqrt(_Heat) + (n - 0.5) * 0.3;
                if (_SurfaceFlow.x > 0.5) h = SurfaceHeat(i.positionOS) * lerp(0.65, 1, saturate(_Heat * 2));
                half3 c = _ColAsh.rgb;
                c = h > 0.12 ? _ColEdge.rgb : c;
                c = h > 0.38 ? _ColMid.rgb : c;
                c = h > 0.6 ? _ColHot.rgb : c;
                c = h > 0.8 ? _ColCore.rgb : c;
                // 녹아 사라지는 구멍 가장자리 = 주황 불테
                float rim = 1 - step(0.06, n - _Dissolve * 1.05);
                c = lerp(c, _ColMid.rgb * 1.2, rim * step(0.001, _Dissolve) * _Heat);
                half glow = lerp(1.0, _Intensity, saturate(h));
                return half4(c * glow, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            // 몸통과 같은 렌더 패스에서 두 겹을 그리면 유니티가 인스턴싱으로 묶지 않음(30개 = 60번) → 렌더러 기능 "Fx Ink"가 외곽선만 따로 모아 그림 (30개 = 1번, 2026-12-28)
            Tags { "LightMode" = "CatTangFxInk" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); LoadFx();
                o.positionOS = v.positionOS.xyz;
                float4 posCS = TransformObjectToHClip(FlickerOS(v.positionOS.xyz));
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                float2 nCS = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                float len = length(nCS);
                float2 dir = len > 1e-5 ? nCS / len : float2(0, 0);
                float width = _SurfaceFlow.x > 0.5 ? min(_OutlineWidth, 0.35) : _OutlineWidth;
                posCS.xy += dir * width * 2.0 * posCS.w / _ScreenParams.xy;
                o.positionCS = posCS;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); LoadFx();
                clip(Fbm(i.positionOS) - _Dissolve * 1.05);
                clip(SurfaceCoverage(i.positionOS));
                return half4(lerp(_ColAsh.rgb * 0.5, _OutlineColor.rgb, _Heat), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
