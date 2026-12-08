Shader "CatTang/ReaperVeil"
{
    Properties
    {
        _BaseColor ("Cloth", Color) = (1,1,1,1)
        _Radiance ("Radiance", Float) = 0
        _Veil ("Origin and reveal", Vector) = (0,0,0,1)
        _InvSize ("Inverse size", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _Veil;
                float _Radiance, _InvSize;
            CBUFFER_END
            struct A { float4 p:POSITION; float3 n:NORMAL; };
            struct V { float4 p:SV_POSITION; float3 local:TEXCOORD0; float3 normal:TEXCOORD1; };
            V vert(A i)
            {
                V o;
                float3 world=TransformObjectToWorld(i.p.xyz);
                o.p=TransformWorldToHClip(world);
                o.local=(world-_Veil.xyz)*_InvSize;
                o.normal=TransformObjectToWorldNormal(i.n);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 p=i.local;
                float swirl=sin(p.x*6+p.z*4+sin(p.y*9))*0.19+sin(p.z*12-p.x*14+p.y*5)*0.10;
                float veil=p.y+swirl-lerp(4.45,-0.82,_Veil.w);
                clip(veil);
                float3 n=normalize(i.normal);
                float light=dot(n,normalize(float3(-0.4,0.8,-0.42)));
                half3 c=_BaseColor.rgb*(0.52+0.31*step(-0.15,light)+0.28*step(0.6,light)+_Radiance);
                float rim=1-abs(dot(n,GetWorldSpaceNormalizeViewDir(p/max(_InvSize,0.001)+_Veil.xyz)));
                c+=half3(0.12,0.046,0.112)*smoothstep(0.62,0.97,rim);
                c+=half3(0.9,0.026,0.11)*(1-smoothstep(0.0,0.17,veil));
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
