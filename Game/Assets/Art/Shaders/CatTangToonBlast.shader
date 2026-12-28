// 공용 폭발 불덩이 셰이더 (2026-12-09, 시안 Art/tools/specs/fx_explosion_1209_concept.jpg)
// 사용자: '폭발 이펙트 새로 만들어 · 총알 발사 이펙트 복사해서 쓰지 말고' → 총구 섬광(CatTang/FX 모드 0 · ToonFire 가시)을 안 쓰는 전용 셰이더.
//  - 뭉게구름 메시(fx_blast_puff_*)에 바르는 덮는 색 툰: 정면 · 위쪽일수록 밝은 계단 4색 (흰 심지 → 금 → 주황 → 진홍)
//  - _Heat 1 = 막 터진 섬광 (전부 흰 심지) → 0
//  - _Burn 0 → 1 = 바깥 · 위 덩이부터 숯빛 보라 연기로 식음, 아래 골에 불씨가 남음
//  - _Dissolve 0 → 1 = 모래 알갱이 단위로 부서져 사라짐, 부서지는 경계는 금빛 모래 (녹는 표현 = 흐르는 모래, 물방울 X)
//  - 두 번째 패스 = 뒤집은 껍질 잉크 외곽선 (시안의 굵은 테두리)
// 색은 BlastFx가 MaterialPropertyBlock으로 넣음 (탄 색 · 장 색으로 바꿔 칠할 수 있게)
Shader "CatTang/ToonBlast"
{
    Properties
    {
        _Core ("Core (HDR)", Color) = (3.0, 2.7, 2.0, 1)
        _Mid ("Gold (HDR)", Color) = (2.6, 1.55, 0.3, 1)
        _Edge ("Orange (HDR)", Color) = (1.9, 0.62, 0.12, 1)
        _Rim ("Crimson", Color) = (0.62, 0.09, 0.07, 1)
        _SmokeA ("Smoke Light", Color) = (0.44, 0.34, 0.44, 1)
        _SmokeB ("Smoke Dark", Color) = (0.21, 0.14, 0.23, 1)
        _InkCol ("Ink", Color) = (0.1, 0.04, 0.07, 1)
        _Sand ("Sand Edge (HDR)", Color) = (2.3, 1.65, 0.55, 1)
        _Heat ("Heat (1 = 섬광)", Range(0, 1)) = 0
        _Burn ("Burn (0 불 → 1 연기)", Range(0, 1)) = 0
        _Dissolve ("Dissolve (모래로 부서짐)", Range(0, 1)) = 0
        _Seed ("Seed", Float) = 0
        _Outline ("Outline (물체 좌표 폭)", Float) = 0.035
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #pragma multi_compile_instancing
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // 같은 메시 조각은 한 번에 그림 (GPU 인스턴싱, 2026-12-24 최적화). 값은 조각마다 다르므로 전부 인스턴스 값으로 받아 옴 → 셰이더 본문은 그대로
        #if defined(UNITY_INSTANCING_ENABLED)
        UNITY_INSTANCING_BUFFER_START(FxPer)
            UNITY_DEFINE_INSTANCED_PROP(half4, _Core)
            UNITY_DEFINE_INSTANCED_PROP(half4, _Mid)
            UNITY_DEFINE_INSTANCED_PROP(half4, _Edge)
            UNITY_DEFINE_INSTANCED_PROP(half4, _Rim)
            UNITY_DEFINE_INSTANCED_PROP(half4, _SmokeA)
            UNITY_DEFINE_INSTANCED_PROP(half4, _SmokeB)
            UNITY_DEFINE_INSTANCED_PROP(half4, _InkCol)
            UNITY_DEFINE_INSTANCED_PROP(half4, _Sand)
            UNITY_DEFINE_INSTANCED_PROP(half, _Heat)
            UNITY_DEFINE_INSTANCED_PROP(half, _Burn)
            UNITY_DEFINE_INSTANCED_PROP(half, _Dissolve)
            UNITY_DEFINE_INSTANCED_PROP(float, _Seed)
            UNITY_DEFINE_INSTANCED_PROP(float, _Outline)
        UNITY_INSTANCING_BUFFER_END(FxPer)
        static half4 _Core;
        static half4 _Mid;
        static half4 _Edge;
        static half4 _Rim;
        static half4 _SmokeA;
        static half4 _SmokeB;
        static half4 _InkCol;
        static half4 _Sand;
        static half _Heat;
        static half _Burn;
        static half _Dissolve;
        static float _Seed;
        static float _Outline;
        void LoadFx()
        {
            _Core = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Core);
            _Mid = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Mid);
            _Edge = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Edge);
            _Rim = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Rim);
            _SmokeA = UNITY_ACCESS_INSTANCED_PROP(FxPer, _SmokeA);
            _SmokeB = UNITY_ACCESS_INSTANCED_PROP(FxPer, _SmokeB);
            _InkCol = UNITY_ACCESS_INSTANCED_PROP(FxPer, _InkCol);
            _Sand = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Sand);
            _Heat = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Heat);
            _Burn = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Burn);
            _Dissolve = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Dissolve);
            _Seed = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Seed);
            _Outline = UNITY_ACCESS_INSTANCED_PROP(FxPer, _Outline);
        }
        #else
        CBUFFER_START(UnityPerMaterial)
            half4 _Core, _Mid, _Edge, _Rim, _SmokeA, _SmokeB, _InkCol, _Sand;
            half _Heat, _Burn, _Dissolve;
            float _Seed, _Outline;
        CBUFFER_END
        void LoadFx() { }
        #endif

        float Hash31(float3 p) { p = frac(p * 0.1031); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
        float Noise3(float3 p)
        {
            float3 i = floor(p), f = frac(p), u = f * f * (3 - 2 * f);
            float a = lerp(lerp(Hash31(i), Hash31(i + float3(1, 0, 0)), u.x), lerp(Hash31(i + float3(0, 1, 0)), Hash31(i + float3(1, 1, 0)), u.x), u.y);
            float b = lerp(lerp(Hash31(i + float3(0, 0, 1)), Hash31(i + float3(1, 0, 1)), u.x), lerp(Hash31(i + float3(0, 1, 1)), Hash31(i + float3(1, 1, 1)), u.x), u.y);
            return lerp(a, b, u.z);
        }
        float Fbm3(float3 p) { return Noise3(p) * 0.62 + Noise3(p * 2.07 + 5.3) * 0.28 + Noise3(p * 4.3 + 1.7) * 0.1; }
        // 모래 알갱이: 작은 칸마다 정해진 문턱 → 디졸브가 알갱이 단위로 뚫림
        float Grain(float3 p) { return Hash31(floor(p) + _Seed); }
        // 남는 정도 (0 아래 = 부서져 사라짐). facing이 낮은 가장자리부터 부서짐
        float Keep(float3 pOS, float facing)
        {
            float g = Grain(pOS * 11.0) * 0.55 + Noise3(pOS * 3.1 + _Seed) * 0.15;
            return g + facing * 0.3 + 0.02 - _Dissolve * 1.04;
        }
        ENDHLSL

        Pass
        {
            Name "Body"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 positionOS : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); LoadFx();
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); LoadFx();
                float3 N = normalize(i.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float facing = saturate(dot(N, V));
                float up = N.y * 0.5 + 0.5;
                float k = Keep(i.positionOS, facing);
                clip(k);

                // 끓어오르는 결: 위로 흐르는 3D 노이즈
                float n = Fbm3(i.positionOS * 2.3 + float3(0, -_Time.y * 1.1, 0) + _Seed);
                // 위에서 내려다보는 카메라라 위쪽 면 가중은 작게 (전부 금빛 한 색이 되지 않게)
                float shade = facing * 0.52 + up * 0.2 + (n - 0.5) * 0.5 + _Heat * 1.3;
                half3 fire = shade > 0.84 ? _Core.rgb : shade > 0.62 ? _Mid.rgb : shade > 0.4 ? _Edge.rgb : _Rim.rgb;

                // 식음: 아래 · 가운데 골이 가장 늦게까지 뜨거움
                float heatLeft = (1 - up) * 0.38 + facing * 0.32 + n * 0.3;
                float smokeShade = facing * 0.6 + up * 0.3 + (n - 0.5) * 0.3;
                half3 smoke = smokeShade > 0.58 ? _SmokeA.rgb : _SmokeB.rgb;
                // 연기 속 불씨 (시안 0.30s): 골 · 아래쪽 노이즈 봉우리
                float ember = step(0.66 + _Burn * 0.2, n + (1 - up) * 0.12) * (1 - _Burn * 0.6);
                smoke = lerp(smoke, _Edge.rgb, ember);
                half3 col = heatLeft < _Burn * 1.15 ? smoke : fire;

                // 부서지는 경계 = 금빛 모래
                if (_Dissolve > 0.001 && k < 0.075) col = _Sand.rgb;
                return half4(col, 1);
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
                float w = _Outline * (1 - _Dissolve);           // 부서질수록 테두리도 가늘어짐
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz + normalize(v.normalOS) * w);
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); LoadFx();
                clip(Keep(i.positionOS, 0.35));
                // 섬광 순간엔 잉크 대신 진홍 테두리 (하얀 덩이가 검게 갇혀 보이지 않게)
                return half4(lerp(_InkCol.rgb, _Rim.rgb, _Heat), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
