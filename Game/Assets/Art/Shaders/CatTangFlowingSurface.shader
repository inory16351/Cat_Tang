// Soft UV edges and continuous coverage. No angular clipping or opaque silhouette outlines.
Shader "CatTang/FlowingSurface"
{
    Properties
    {
        _ColCore ("Core", Color) = (0.9,1,0.8,1)
        _ColHot ("Hot", Color) = (0.6,1,0.4,1)
        _ColMid ("Body", Color) = (0.3,0.85,0.2,1)
        _ColEdge ("Fold", Color) = (0.08,0.3,0.12,1)
        _Intensity ("Intensity", Float) = 1.4
        _Opacity ("Opacity", Range(0,1)) = 0.72
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination Blend", Float) = 10
        _Heat ("Heat", Range(0,1)) = 0.5
        _Dissolve ("Fade", Range(0,1)) = 0
        _Seed ("Seed", Float) = 0
        _SurfaceFlow ("Profile", Vector) = (1,0,1,1)
        _SurfaceTime ("Time", Float) = 0
        _SurfaceAge ("Age", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+8" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha [_DstBlend]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _ColCore,_ColHot,_ColMid,_ColEdge;
                float4 _SurfaceFlow;
                float _SurfaceTime,_SurfaceAge,_Heat,_Dissolve,_Seed,_Intensity,_Opacity;
            CBUFFER_END
            #include "CatTangSurfaceFlow.hlsl"
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A i)
            {
                V o;
                o.p=TransformObjectToHClip(SurfaceDeform(i.p.xyz));
                o.uv=i.uv; return o;
            }
            half4 frag(V i):SV_Target
            {
                float u=saturate(i.uv.x),v=saturate(i.uv.y),t=_SurfaceTime;
                float fade=(1-smoothstep(0.62,1,_SurfaceAge))*(1-smoothstep(0.15,1,_Dissolve));
                float alpha,energy,hot;
                if(_SurfaceFlow.x<1.5)
                {
                    float flow=SurfaceNoise(float3(u*4,v*6-t*3.2,0.5));
                    float edge=pow(saturate(4*u*(1-u)),1.25);
                    float root=smoothstep(0,0.07,v);
                    float tip=pow(saturate(1-v),0.45);
                    alpha=edge*root*tip*(0.70+0.30*flow);
                    energy=0.45+0.55*flow;
                    hot=pow(saturate(1-abs(u-0.48)*17),4)*(1-v)*0.35;
                }
                else
                {
                    // Seamless angular variation changes light, never removes circle sectors.
                    float flow=0.80+0.20*sin(u*6.283185*11-t*6);
                    float trail=smoothstep(0,0.45,v)*(1-smoothstep(0.85,1,v));
                    float crest=exp(-pow((v-0.83)*24,2));
                    alpha=(trail*0.24+crest*0.76)*flow;
                    energy=0.55+crest*0.45;
                    hot=crest*0.13;
                }
                half3 color=lerp(_ColEdge.rgb,_ColMid.rgb,energy);
                color=lerp(color,_ColHot.rgb,hot);
                return half4(color*_Intensity, saturate(alpha*fade*_Opacity));
            }
            ENDHLSL
        }
    }
}
