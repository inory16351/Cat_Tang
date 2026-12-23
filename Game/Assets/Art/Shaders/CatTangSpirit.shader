// Cat_Tang 반투명 영혼 · 유리 (URP, 3D 메시 이펙트용, 2026-12-21 사용자: 진혼곡 유령 · 거울 표적이 너무 선명함)
// - 속은 비치고 가장자리만 은은하게 밝음. 검은 외곽선 없음
// - _Fade: xyz = 물체 기준 축, w = 더하는 값 → 0(꼬리 · 옷자락 끝, 사라짐) ~ 1(머리)
// - _Dissolve 0 → 1: 구멍이 뚫리지 않고 옅어지며 사라짐
Shader "CatTang/Spirit"
{
    Properties
    {
        _ColBody ("Body", Color) = (0.36, 0.4, 0.9, 1)
        _ColRim ("Rim", Color) = (0.75, 0.82, 1, 1)
        _BodyAlpha ("Body Alpha", Range(0, 1)) = 0.2
        _RimAlpha ("Rim Alpha", Range(0, 1)) = 0.55
        _RimPower ("Rim Power", Float) = 1.6
        _Fade ("Fade Axis", Vector) = (0, 0, 0, 1)
        _Wisp ("Wisp Noise", Range(0, 1)) = 0.5
        _NoiseScale ("Noise Scale", Float) = 3
        _Glint ("Glass Glint", Range(0, 1)) = 0
        _EdgeAlpha ("Outline Alpha", Range(0, 1)) = 0
        _EdgeWidth ("Outline Width (px)", Float) = 2
        _Heat ("Heat", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Seed ("Seed", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+35" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ColBody, _ColRim;
            float4 _Fade;
            half _BodyAlpha, _RimAlpha, _RimPower, _Wisp, _NoiseScale, _Glint, _EdgeAlpha, _EdgeWidth;
            half _Heat, _Dissolve;
            float _Seed;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

        Varyings vert(Attributes v)
        {
            Varyings o;
            o.positionOS = v.positionOS.xyz;
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            return o;
        }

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
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x),
                             lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                             lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        float Along(float3 p) { return saturate(dot(p, _Fade.xyz) + _Fade.w); }
        ENDHLSL

        // 1) 앞면 깊이만 → 자기 몸 안쪽 면이 겹쳐 비치지 않음
        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "Body"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            half4 frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS), V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half rim = pow(saturate(1 - abs(dot(N, V))), _RimPower);
                half along = Along(i.positionOS);
                half n = Noise(i.positionOS * _NoiseScale + _Seed * 7.13 + float3(0, -_Time.y * 1.6, 0));
                // 옷자락 · 꼬리 쪽일수록 연기처럼 듬성듬성
                half veil = smoothstep(0, 0.55, along) * lerp(1, smoothstep(0.15, 0.75, n + along * 0.55), _Wisp);
                half3 c = lerp(_ColBody.rgb, _ColRim.rgb, saturate(rim + _Heat * 0.25));
                half a = lerp(_BodyAlpha, _RimAlpha, rim);
                // 유리: 비스듬한 반사 띠 두 줄이 지나감
                float s = dot(i.positionWS, float3(0.8, 0.45, 0.6)) * 0.62 + _Seed - _Heat * 0.9;
                float f = frac(s);
                half glint = _Glint * (smoothstep(0.06, 0.1, f) * smoothstep(0.24, 0.2, f) + 0.6 * smoothstep(0.29, 0.31, f) * smoothstep(0.36, 0.34, f));
                c = lerp(c, half3(1, 1, 1), glint * 0.7);
                a = saturate(a + glint * 0.34);
                return half4(c, a * veil * (1 - _Dissolve));
            }
            ENDHLSL
        }

        // 3) 몸 바깥으로만 보이는 얇고 옅은 테 (유리 조각용)
        Pass
        {
            Name "Edge"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vertEdge
            #pragma fragment frag

            Varyings vertEdge(Attributes v)
            {
                Varyings o = vert(v);
                float2 n = mul((float3x3)UNITY_MATRIX_VP, o.normalWS).xy;
                float len = length(n);
                n = len > 1e-5 ? n / len : float2(0, 0);
                o.positionCS.xy += n * _EdgeWidth * 2.0 * o.positionCS.w / _ScreenParams.xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half a = _EdgeAlpha * Along(i.positionOS) * (1 - _Dissolve);
                clip(a - 0.004);
                return half4(_ColRim.rgb, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
