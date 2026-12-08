Shader "CatTang/PlasmaRibbon"
{
    Properties
    {
        _Color ("Plasma body",Color)=(1,0.5,0.08,1)
        _CoreColor ("Hot filament",Color)=(1,0.94,0.6,1)
        _Intensity ("Intensity",Float)=1.3
        _Heat ("Heat",Range(0,1))=1
        _Dissolve ("Dissolve",Range(0,1))=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+14" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color,_CoreColor;
                float _Intensity,_Heat,_Dissolve;
            CBUFFER_END
            struct A {float4 p:POSITION;float2 uv:TEXCOORD0;};
            struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.uv=i.uv;return o;}
            half4 frag(V i):SV_Target
            {
                float filament=pow(saturate(sin(i.uv.y*3.14159265)),0.7);
                float taper=smoothstep(0,0.06,i.uv.x)*(1-smoothstep(0.86,1,i.uv.x));
                float flow=0.82+0.18*sin(i.uv.x*25-_Time.y*9);
                float life=saturate(1-_Dissolve*1.15)*(0.6+0.4*_Heat);
                half3 color=lerp(_Color.rgb,_CoreColor.rgb,smoothstep(0.70,0.98,filament)*0.55);
                return half4(color*filament*taper*flow*life*_Intensity,0);
            }
            ENDHLSL
        }
    }
}
