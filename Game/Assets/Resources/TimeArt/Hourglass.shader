Shader "CatTang/Hourglass" {
 Properties { _MainTex("Palette",2D)="white"{} _Part("Part",Float)=0 _Rewind("Reverse",Float)=0 _Flow("Flow",Float)=0 }
 SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; float _Part,_Rewind,_Flow;
 struct Input {float4 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0;};
 struct V {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 p:TEXCOORD1; float2 uv:TEXCOORD2;};
 V vert(Input i){
 V o; o.pos=UnityObjectToClipPos(i.pos);o.n=UnityObjectToWorldNormal(i.normal);
 o.p=i.pos.xyz;o.uv=i.uv;return o;}
 half4 frag(V i):SV_Target {
 float3 n=normalize(i.n);
 float light=dot(n,normalize(float3(-.45,.84,-.31)));
 float3 col=tex2D(_MainTex,i.uv).rgb;
 float band=.59+.23*step(-.18,light)+.18*step(.51,light);
 if(_Part<.5){
  // Sparse lathe cuts in brass, grain on the three wooden rails.
  float wood=step(.06,i.uv.x)*step(i.uv.x,.195);
  float cut=lerp(i.p.y*37,length(i.p.xz)*69+i.p.y*.21,wood);
  float aa=1-smoothstep(.25,.7,fwidth(cut));
  band*=1-.13*aa*step(.81,frac(cut));
 }else{
  float3 q=i.p*float3(38,46,38);
  if(_Part>2.5) q.y+=_Flow*13;
  float noise=frac(sin(dot(floor(q),float3(21.13,37.73,15.7)))*1983.51);
  band*=.92+.08*step(.3,noise);
  col=lerp(col,float3(.94,.66,.29),_Rewind*.6);
 }
 return half4(col*band,1);
 }
 ENDHLSL
 }
 }
}
