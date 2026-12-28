// 광 효과 판 (LightFx.cs): 둥근 빛 번짐 · 빛줄기를 한 장으로. 밝은 땅 위에서도 색이 바래지 않게 뒤를 조금 가리며 더함
Shader "CatTang/LightFx"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Power ("Power", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+45" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // 빛 조각은 모두 같은 판이라 한 번에 그림 (GPU 인스턴싱, 2026-12-28 최적화)
            #if defined(UNITY_INSTANCING_ENABLED)
            UNITY_INSTANCING_BUFFER_START(FxPer)
                UNITY_DEFINE_INSTANCED_PROP(half4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(half, _Power)
            UNITY_INSTANCING_BUFFER_END(FxPer)
            #define FX_COLOR UNITY_ACCESS_INSTANCED_PROP(FxPer, _Color)
            #define FX_POWER UNITY_ACCESS_INSTANCED_PROP(FxPer, _Power)
            #else
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Power;
            CBUFFER_END
            #define FX_COLOR _Color
            #define FX_POWER _Power
            #endif
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv * 2 - 1; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half r = saturate(1 - length(i.uv));
                half k = r * r * (0.55 + 0.45 * r) * FX_POWER;
                half3 c = lerp(FX_COLOR.rgb, 1, saturate(k - 0.55) * 0.75);
                return half4(c * k * 1.15, saturate(k * 0.62));
            }
            ENDHLSL
        }
    }
}
