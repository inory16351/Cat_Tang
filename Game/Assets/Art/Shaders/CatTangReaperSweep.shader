Shader "CatTang/ReaperSweep"
{
    Properties
    {
        _Age ("Seconds since the cut started", Float) = 0
        _MainTex ("Baked sweep", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+18" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Age;
                float4 _MainTex_TexelSize;
            CBUFFER_END
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A i) { V o; o.p=TransformObjectToHClip(i.p.xyz); o.uv=i.uv; return o; }
            half4 SampleSweep(float2 uv, float frame)
            {
                float2 cell = float2(fmod(frame,8), 3-floor(frame/8));
                float2 tile = 1.0/float2(8,4);
                float2 halfTexel = _MainTex_TexelSize.xy*0.5;
                float2 at = cell*tile + lerp(halfTexel, tile-halfTexel, uv);
                return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,at);
            }
            half4 frag(V i):SV_Target
            {
                // The old cross-body accent occupied the second UV band.
                clip(1.5-i.uv.y);
                float2 uv = float2(saturate(i.uv.x), saturate(i.uv.y)*0.99+0.005);
                float frame = 31 * saturate(_Age / 1.28);
                half4 baked = lerp(SampleSweep(uv,floor(frame)),SampleSweep(uv,ceil(frame)),frac(frame));
                return half4(baked.rgb * 1.38, baked.a);
            }
            ENDHLSL
        }
    }
}
