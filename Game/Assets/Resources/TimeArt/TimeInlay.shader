Shader "CatTang/TimeInlay" {
 Properties { [PerRendererData] _MainTex("Base",2D)="white"{} _Fit("Fit",Float)=0 _Fill("Icon",Float)=-1 }
 SubShader {
 Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False"}
 Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;float _Fit,_Fill;
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;half4 col:COLOR;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 col:COLOR){
 V o;o.p=UnityObjectToClipPos(p);o.uv=uv;o.col=col;return o;}
 half4 frag(V i):SV_Target{
 half4 c=tex2D(_MainTex,i.uv)*i.col;
 float2 d=i.uv-.5;
 if(_Fill>=0){
  float y=abs(d.y);
  float width=min(.222,.77*y);
  float fraction=d.y>0?_Fill:1-_Fill;
  float height=d.y>0?y:.34-y;
  if(y<.34 && height<.34*fraction && abs(d.x)<width && c.a<.35)c=half4(.96,.55,.13,1);
 }else{
  float r=length(d);
  float scale=atan2(d.y,d.x+1e-6)*9.5492966;
  float mark=step(.418,r)*step(r,.443)*step(.77,frac(scale+.385));
  c.rgb*=1-.44*mark;
  float stroke=1-smoothstep(.002,.006,abs(r-.278));
  c.rgb=lerp(c.rgb,lerp(float3(.15,.08,.05),float3(.85,.44,.07),_Fit),stroke*.75);
 }
 return c;
 }
 ENDHLSL
 }
 }
}
