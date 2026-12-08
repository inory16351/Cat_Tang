Shader "CatTang/ParticleFlame"
{
    Properties
    {
        _MainTex ("Flame flipbook",2D)="white"{}
        _Intensity ("Intensity",Float)=1.6
        _Ember ("Ember",Float)=0
        _Layer ("Layer (0 body, 1 core, 2 halo)",Float)=0
        _Additive ("Additive light",Range(0,1))=0
        _RootColor ("Deep green outer folds",Color)=(0.045,0.15,0.065,1)
        _BodyColor ("Green body",Color)=(0.22,0.62,0.18,1)
        _HotColor ("Light green inner folds",Color)=(0.48,0.82,0.34,1)
        _CoreColor ("Pale green hot core",Color)=(0.80,0.96,0.69,1)
        _EdgeColor ("Dark green edge",Color)=(0.08,0.29,0.12,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+12" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        // Premultiplied body plus additive core/halo, including on the post-process Vivid layer.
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
                float _Intensity,_Ember,_Layer,_Additive;
                half4 _RootColor,_BodyColor,_HotColor,_CoreColor,_EdgeColor;
                float4 _MainTex_TexelSize;
            CBUFFER_END
            struct A {float4 p:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.uv=i.uv;o.color=i.color;return o;}
            float HaloAlpha(float2 uv)
            {
                // Clamp every tap to its own flipbook cell; neighboring frames must not bleed in.
                float2 cellSize=float2(0.25,0.5),cell=floor(uv/cellSize)*cellSize;
                float2 lo=cell+_MainTex_TexelSize.xy,hi=cell+cellSize-_MainTex_TexelSize.xy;
                float2 d=float2(0.011,0.022);
                float a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(uv,lo,hi)).a*0.20;
                a+=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(uv+float2(d.x,0),lo,hi)).a*0.12;
                a+=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(uv-float2(d.x,0),lo,hi)).a*0.12;
                a+=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(uv+float2(0,d.y),lo,hi)).a*0.12;
                a+=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(uv-float2(0,d.y),lo,hi)).a*0.12;
                a+=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(uv+d,lo,hi)).a*0.08;
                a+=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(uv-d,lo,hi)).a*0.08;
                a+=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(uv+float2(d.x,-d.y),lo,hi)).a*0.08;
                a+=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(uv+float2(-d.x,d.y),lo,hi)).a*0.08;
                return a;
            }
            half4 frag(V i):SV_Target
            {
                half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                float value=dot(tex.rgb,float3(0.3,0.59,0.11));
                float alpha=tex.a;
                if(_Ember>0.5){float2 p=i.uv*2-1;alpha=pow(saturate(1-dot(p,p)),2);value=1;}
                // Keep the laser's green hue, separating dark folds, body and hot regions by value.
                // The sparse smaller core system supplies pale light instead of bleaching every flame.
                half3 c=lerp(_RootColor.rgb,_BodyColor.rgb,smoothstep(0.20,0.67,value));
                c=lerp(c,_HotColor.rgb,smoothstep(0.68,0.98,value)*0.60);
                float edge=(1-smoothstep(0.10,0.55,tex.a))*0.18;
                c=lerp(c,_EdgeColor.rgb,edge);
                if(_Layer>0.5)c=lerp(_HotColor.rgb,_CoreColor.rgb,smoothstep(0.5,0.95,value));
                if(_Layer>1.5){alpha=HaloAlpha(i.uv);c=_HotColor.rgb;}
                if(_Ember>0.5)c=i.color.rgb;
                alpha*=i.color.a;
                return half4(c*_Intensity*alpha,alpha*(1-_Additive));
            }
            ENDHLSL
        }
    }
}
