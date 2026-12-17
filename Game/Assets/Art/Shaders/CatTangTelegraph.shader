// 적 공격 예고 전용 (2026-12-18): 바닥 장식(조약돌 · 판자 · 모래)에 가려 구멍 나던 문제 → 카메라 쪽으로 살짝 당겨 그림
// 화면 위치는 그대로(카메라 광선을 따라 당김) · 키 큰 벽 · 몸통에는 그대로 가려짐
// _SrcBlend/_DstBlend: 반투명 판(SrcAlpha, OneMinusSrcAlpha) · 빛 선(SrcAlpha, One)
Shader "CatTang/Telegraph"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Intensity ("Intensity", Range(0, 8)) = 1
        _DepthBias ("Depth Bias (m)", Range(0, 1)) = 0.15
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Telegraph"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Intensity;
                float _DepthBias;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; };
            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                float3 toCam = GetCameraPositionWS() - ws;
                ws += normalize(toCam) * min(_DepthBias, length(toCam) * 0.5);
                o.pos = TransformWorldToHClip(ws);
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.col = i.col;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.col;
                return half4(c.rgb * _Intensity, c.a);
            }
            ENDHLSL
        }
    }
}
