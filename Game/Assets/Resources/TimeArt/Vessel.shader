Shader "CatTang/Vessel" {
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 p:SV_POSITION;float3 normal:TEXCOORD0;float3 view:TEXCOORD1;};
 V vert(float4 p:POSITION,float3 n:NORMAL) {
 V o;o.p=UnityObjectToClipPos(p);o.normal=UnityObjectToWorldNormal(n);o.view=UnityWorldSpaceViewDir(mul(unity_ObjectToWorld,p).xyz);return o;}
 half4 frag(V i):SV_Target {
 float rim=abs(dot(normalize(i.normal),normalize(i.view)));
 float edge=1-smoothstep(.07,.13,rim);
 float band=1-smoothstep(.24,.30,rim);
 return half4(lerp(float3(.26,.58,.56),float3(.04,.065,.087),edge),.105+band*.44+edge*.38);
 }
 ENDHLSL
 }
 }
}
