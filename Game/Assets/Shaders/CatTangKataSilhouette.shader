// 건카타 V2 분신 실루엣 (시안 Art/concepts/gunkata_20261220/gunkata_sheet_a.png 8번)
// 속 = 짙은 호박색 판(살짝 비침) + 옷 주름만 금빛 림, 겉 = 화면 픽셀 폭이 일정한 금빛 테두리 (뒤집은 껍질)
Shader "CatTang/KataSilhouette"
{
    Properties
    {
        _Color ("Body (a = 진하기)", Color) = (0.3, 0.105, 0.012, 0.94)
        _Rim ("Edge Light (HDR)", Color) = (1.0, 0.58, 0.06, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.2
        _Width ("Edge Width (px @1080)", Range(0, 12)) = 4.5
        _Fade ("Fade (1 = 보임)", Range(0, 1)) = 1
        _Flash ("Flash (쏘는 순간)", Range(0, 1)) = 0
        _FlashCol ("Flash Color", Color) = (1, 0.74, 0.26, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color, _Rim, _FlashCol;
            half _RimPower, _Width, _Fade, _Flash;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Body"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite On ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
            V vert(A v)
            {
                V o; o.w = TransformObjectToWorld(v.p.xyz); o.pos = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(v.n); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float f = saturate(dot(normalize(i.n), GetWorldSpaceNormalizeViewDir(i.w)));
                float rim = step(0.55, pow(1 - f, _RimPower) * 1.6);                 // 툰: 부드러운 번짐 없이 딱 끊김
                half3 c = lerp(_Color.rgb, _Rim.rgb * 0.62, rim * 0.75);
                c = lerp(c, _FlashCol.rgb, _Flash);
                return half4(c, saturate(_Color.a + rim * 0.1) * _Fade);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Edge"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; };
            V vert(A v)
            {
                V o; o.pos = TransformObjectToHClip(v.p.xyz);
                float2 n = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(v.n)).xy;
                float l = length(n);
                o.pos.xy += (l > 1e-5 ? n / l : 0) * _Width * (_ScreenParams.y / 1080.0) * 2.0 * o.pos.w / _ScreenParams.xy;
                return o;
            }
            half4 frag(V i) : SV_Target { return half4(_Rim.rgb, _Fade); }
            ENDHLSL
        }
    }
    FallBack Off
}
