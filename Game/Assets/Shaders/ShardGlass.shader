// Floating reflectors only. The metal frame keeps its normal toon material.
Shader "CatTang/ShardGlass"
{
    Properties
    {
        _Color ("Glass", Color) = (0.86,0.95,1,1)
        _RimBoost ("Rim", Float) = 0.6
        _RimPower ("Rim Power", Float) = 2.2
        [HideInInspector] _ShardFocus ("Player", Vector) = (0,0,0,0)
        [HideInInspector] _FlashColor ("Flash", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color, _ShardFocus, _FlashColor;
            float _RimBoost, _RimPower, _CatTangMirrorPass;
            struct Varyings {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 world : TEXCOORD1;
            };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 view = normalize(UnityWorldSpaceViewDir(i.world));
                float3 ray = lerp(view, UNITY_MATRIX_V[2].xyz, unity_OrthoParams.w);
                float3 rel = i.world - _ShardFocus.xyz;
                float front = dot(ray, rel);
                if (_ShardFocus.w > 0 && _CatTangMirrorPass < .5 && front > -.08)
                {
                    // Same pattern on both glass sheets and backing. No opaque depth left inside the cut.
                    float d = length(rel - ray * front);
                    float fade = 1 - smoothstep(.48, 1.28, d);
                    float2 px = floor(i.pos.xy);
                    float rank = frac(52.982 * frac(dot(px,float2(.06711056,.00583715))));
                    clip(rank - fade * .94);
                }
                float rim = pow(1 - saturate(abs(dot(normalize(i.normal),view))),_RimPower);
                half3 color = _Color.rgb * (.85 + rim * _RimBoost) + rim * .25;
                color = lerp(color, half3(1.36,1.3,1.18), _FlashColor.a);
                return half4(color, saturate(_Color.a * (.75 + rim * .6)));
            }
            ENDCG
        }
    }
}