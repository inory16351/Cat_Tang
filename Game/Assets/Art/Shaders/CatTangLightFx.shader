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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Power;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv * 2 - 1; return o; }
            half4 frag(V i) : SV_Target
            {
                half r = saturate(1 - length(i.uv));
                half k = r * r * (0.55 + 0.45 * r) * _Power;
                half3 c = lerp(_Color.rgb, 1, saturate(k - 0.55) * 0.75);
                return half4(c * k * 1.15, saturate(k * 0.62));
            }
            ENDHLSL
        }
    }
}
