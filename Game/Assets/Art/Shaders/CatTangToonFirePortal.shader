// Cat_Tang 툰 불꽃 + 포털 (주시자의 눈이 허공 균열을 뚫고 나오는 느낌)
// CatTang/ToonFire와 같은 색 · 열 · 외곽선 + 두 가지를 더함
//   - 포털 면(_CatTangPortalPlane, 전역 · 게임 코드가 매 프레임 넣음: xyz = 균열 앞쪽 법선, w = -dot(법선, 균열 가운데))으로 잘라냄
//       _PortalSide  1 = 면 앞쪽만 그림 (균열 밖으로 나온 부분만 보이고, 아직 균열 안(면 뒤)에 있는 부분은 안 보임)
//       _PortalSide -1 = 면 뒤쪽만 그림 (지금은 안 씀)
//     포털이 없을 때(전역 값이 0)는 앞쪽 재질은 다 그림
//   - 잘린 자리 빛 (2026-12-08 사용자: 균열을 뚫고 나오는 단면): 면에서 _CutGlow(월드 m) 안쪽은 _CutColor, 그 절반 안쪽은 _CutHot (툰 2단)
//   - 스텐실: _StencilComp (Always = 8 · Equal = 3), _StencilRef
Shader "CatTang/ToonFirePortal"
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
        _PortalSide ("Portal Side (1 front, -1 behind)", Float) = 1
        _StencilRef ("Stencil Ref", Int) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil Comp", Float) = 8
        _CutGlow ("Cut Glow Width (m)", Float) = 0
        _CutColor ("Cut Glow Color", Color) = (1, 0.36, 0.85, 1)
        _CutHot ("Cut Glow Hot", Color) = (1, 0.88, 0.97, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+20" }
        Stencil { Ref [_StencilRef] Comp [_StencilComp] }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ColCore, _ColHot, _ColMid, _ColEdge, _ColAsh;
            half _Heat, _Dissolve, _NoiseScale, _Seed, _Intensity;
            half4 _OutlineColor;
            half _OutlineWidth;
            float _PortalSide;
            float _CutGlow;
            half4 _CutColor, _CutHot;
        CBUFFER_END
        float4 _CatTangPortalPlane;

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

        float Fbm(float3 p)
        {
            p = p * _NoiseScale + _Seed * 7.13;
            return Noise(p) * 0.65 + Noise(p * 2.1 + 3.7) * 0.35;
        }

        // 포털 면까지 거리 (면 앞 +) · 포털 없으면 큰 값
        float PortalDist(float3 positionWS)
        {
            return dot(_CatTangPortalPlane.xyz, _CatTangPortalPlane.xyz) < 0.25 ? 100.0 : dot(_CatTangPortalPlane.xyz, positionWS) + _CatTangPortalPlane.w;
        }

        // 포털 면 기준으로 남길지: 앞쪽 재질은 면 앞(d ≥ 0), 뒤쪽 재질은 면 뒤(d < 0) · 남은 d를 돌려줌
        float PortalClip(float3 positionWS)
        {
            float d = PortalDist(positionWS);
            clip(_PortalSide > 0 ? d : -d - 1e-4);
            return d;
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

            half4 frag(Varyings i) : SV_Target
            {
                float pd = PortalClip(i.positionWS);
                float n = Fbm(i.positionOS);
                clip(n - _Dissolve * 1.05);
                float3 N = normalize(i.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float facing = saturate(dot(N, V));
                float h = lerp(0.3, 1.0, facing) * sqrt(_Heat) + (n - 0.5) * 0.3;
                half3 c = _ColAsh.rgb;
                c = h > 0.12 ? _ColEdge.rgb : c;
                c = h > 0.38 ? _ColMid.rgb : c;
                c = h > 0.6 ? _ColHot.rgb : c;
                c = h > 0.8 ? _ColCore.rgb : c;
                float rim = 1 - step(0.06, n - _Dissolve * 1.05);
                c = lerp(c, _ColMid.rgb * 1.2, rim * step(0.001, _Dissolve) * _Heat);
                half glow = lerp(1.0, _Intensity, saturate(h));
                c *= glow;
                // 균열 면에 막 걸린 단면: 마젠타 빛 테 (안쪽 절반은 흰 심지)
                if (_CutGlow > 0 && _PortalSide > 0)
                {
                    c = pd < _CutGlow ? _CutColor.rgb * _Intensity : c;
                    c = pd < _CutGlow * 0.45 ? _CutHot.rgb * _Intensity : c;
                }
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionOS = v.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float4 posCS = TransformWorldToHClip(o.positionWS);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                float2 nCS = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                float len = length(nCS);
                float2 dir = len > 1e-5 ? nCS / len : float2(0, 0);
                posCS.xy += dir * _OutlineWidth * 2.0 * posCS.w / _ScreenParams.xy;
                o.positionCS = posCS;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                PortalClip(i.positionWS);
                clip(Fbm(i.positionOS) - _Dissolve * 1.05);
                return half4(lerp(_ColAsh.rgb * 0.5, _OutlineColor.rgb, _Heat), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
