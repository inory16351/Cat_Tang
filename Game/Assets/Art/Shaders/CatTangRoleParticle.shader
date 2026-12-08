Shader "CatTang/RoleParticle"
{
    Properties
    {
        _MainTex ("Role-specific alpha mask",2D)="white"{}
        _LowColor ("Shadow folds",Color)=(0.05,0.03,0.14,1)
        _Color ("Body",Color)=(0.4,0.2,0.8,1)
        _CoreColor ("Luminous veins",Color)=(0.8,0.7,1,1)
        _Intensity ("Intensity",Float)=1
        _Additive ("Additive light",Range(0,1))=0
        _Flow ("Flow distortion",Range(0,0.06))=0.015
        _Wave ("Continuous pressure crest",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+12" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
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
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _LowColor,_Color,_CoreColor;
                float _Intensity,_Additive,_Flow,_Wave;
            CBUFFER_END
            struct A {float4 p:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.uv=i.uv;o.color=i.color;return o;}
            half4 frag(V i):SV_Target
            {
                float2 uv=i.uv;
                float envelope=sin(saturate(uv.y)*3.14159265)*sin(saturate(uv.x)*3.14159265);
                uv+=float2(sin(uv.y*13-_Time.y*3.1),cos(uv.x*11+_Time.y*2.4))*_Flow*envelope;
                half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                float value=dot(tex.rgb,float3(0.3,0.59,0.11));
                if(_Wave>0.5)
                {
                    float radius=length((i.uv-0.5)*float2(1.5,1));
                    float crest=exp(-pow((radius-0.287)/0.010,2));
                    // Continuous crest plus the irregular image wake; no clipped angular sectors.
                    tex.a=max(tex.a,crest*0.82);
                    value=max(value,crest);
                }
                half3 col=lerp(_LowColor.rgb,_Color.rgb,smoothstep(0.16,0.65,value));
                col=lerp(col,_CoreColor.rgb,smoothstep(0.66,0.98,value));
                float alpha=tex.a*i.color.a;
                return half4(col*i.color.rgb*_Intensity*alpha,alpha*(1-_Additive));
            }
            ENDHLSL
        }
    }
}
