Shader "CatTang/BossVolume"
{
    Properties
    {
        _Motion ("Surface, local seconds, visibility, flash", Vector) = (0,0,1,1)
        _Cat ("Player centre, guard", Vector) = (0,0,0,0)
        _Accent ("Rose, fracture pulse, phase, reserved", Vector) = (0,0,0,0)
        _Tint ("Kind 9 colour (rgb), glow (a)", Vector) = (1,.8,.3,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-6" "RenderType"="Transparent" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Pass
        {
            Name "BossGlass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Motion, _Cat, _Accent, _Tint;
            CBUFFER_END
            struct Attributes
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float2 heightFog : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(v.pos);
                o.clipPos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.heightFog = float2(v.pos.y, ComputeFogFactor(o.clipPos.z));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 V = GetWorldSpaceNormalizeViewDir(i.world);
                half3 N = normalize(i.normal);
                half grazing = 1 - saturate(abs(dot(N,V)));
                half rim = grazing*grazing;
                half light = saturate(dot(N,half3(-.54,.76,.36))*.52+.48);
                half spec = pow(saturate(dot(N,normalize(V+float3(-.54,.76,.36)))),18);
                float u = i.uv.x, v = i.uv.y, t = _Motion.y;
                float kind = _Motion.x;
                half gain = _Motion.w;
                half a = _Motion.z, cover = 1;
                half3 sea = half3(.015,.124,.20);
                half3 sky = half3(.45,.86,1);
                half3 rose = half3(1,.45,.62);
                half3 pink = half3(1,.30,.85);
                half3 ink = half3(.095,.022,.18);
                half3 c;
                // Continuous lighting along the flow. No alpha tests or billboard noise.
                if (kind < 3.5)
                {
                    float s = u*32 - t*16 + _Accent.z + 1.7*sin(11*u - 9*t + 3*v);
                    half caustic = pow(saturate(.5+.5*sin(s + 4*v)),5);
                    if (kind < .5) // rolled water, splash jets and droplets
                    {
                        // 2026-12-21 사용자 "파도 같지가 않아": 가시 톱니 대신 입술 위에 이어진 거품 띠,
                        // 앞면은 진한 청록 그림자, 몸통엔 흐르는 물결 줄.
                        half n = .5 + .25*sin(u*41 - t*5 + v*9) + .25*sin(u*97 + t*3.1 - v*5);
                        half crest = smoothstep(.55,.95,v);
                        // 거품은 입술 끝의 가는 띠만, 군데군데 끊김 (흰 면이 넓으면 날개처럼 보임)
                        half foam = smoothstep(.885,.965, v + .24*(n-.5));
                        half shade = saturate(.15 + .85*light);
                        c = lerp(sea, half3(.02,.4,.6), saturate(.08 + .92*v*shade));
                        c = lerp(c, half3(.22,.74,.93), crest*shade*.48);
                        c = lerp(c, rose, saturate(_Accent.x*(.4+.6*rim)));
                        c += sky*(.26*rim + .42*spec + .1*caustic*crest)*gain;
                        c = lerp(c, half3(.9,.99,1.03)*(.8+.28*gain), foam*.9);
                        a *= saturate(smoothstep(0,.14,v)*(.5 + .3*v + .22*rim) + foam*.55);
                    }
                    else if (kind < 1.5) // solid quarter-width filament
                    {
                        c = lerp(sky,half3(1.24,1.39,1.46),(.63+.19*caustic)*gain);
                        cover = .87;
                    }
                    else if (kind < 2.5) // outer envelope
                    {
                        c = lerp(sky,rose,smoothstep(.29,.95,u+.13*sin(s*.32)));
                        c = lerp(c,sea,.51*rim);
                        a *= .10+.38*rim+.083*caustic;
                        cover = .76;
                    }
                    else // three helical fins
                    {
                        c = lerp(sea,sky,saturate(.14+.54*light+.26*v+.18*caustic));
                        c += (.34*spec+.19*caustic+.11*rim)*gain*sky;
                        c = lerp(c,rose,_Accent.x*rim);
                        a *= .83;
                    }
                }
                else if (kind < 4.5) // refracted floor light
                {
                    c = lerp(sea,sky,.3+.66*light)*(.55+.57*gain);
                    cover = .57;
                    a *= (1-smoothstep(.6,1,u))*.83;
                }
                else if (kind < 5.5) // frozen dome: hide all seams until release
                {
                    half foot = 1-smoothstep(.012,.071,i.heightFog.x);
                    c = lerp(half3(.46,.22,.72),pink,.62*rim+.21*light);
                    c += (.18*rim+.14*spec)*gain;
                    a *= .047+.135*rim+.047*spec+foot*(.42+.16*sin(31*u));
                }
                else if (kind < 6.5) // fracture faces, pulse on cut edges only
                {
                    half edge = smoothstep(.925,.998,v);
                    c = lerp(ink,half3(.68,.35,.83),light*.77+.19*rim);
                    c = lerp(c,pink,edge*.8);
                    c += (spec*.51+rim*.27+edge*_Accent.y*1.18)*pink*gain;
                    a *= .21+.23*rim+.38*edge;
                }
                else if (kind < 7.5)
                {
                    c = lerp(ink,pink,.12+.42*light+.24*rim);
                    c += half3(1,.74,.93)*(.64*spec+.35*rim+.18*_Accent.y)*gain;
                }
                else if (kind < 8.5) // 8 용오름 벽 (2026-12-21 사용자 "물이 소용돌이 쳐서 모이는 용오름"): 파도와 같은 바다색 · 청록 · 흰 거품, 감아 오르는 물줄기
                {
                    float ang = u*6.2831853, h = v;
                    half n = .5 + .25*sin(ang*3 + h*9 - t*4) + .25*sin(ang*7 - h*15 + t*6);
                    half streak = pow(saturate(.5 + .5*sin(ang*6 - h*11 - t*13 + 2.2*n)), 5);
                    half fine = pow(saturate(.5 + .5*sin(ang*17 - h*26 - t*19 + 3*n)), 9);
                    half shade = saturate(.15 + .85*light);
                    c = lerp(sea, half3(.02,.4,.6), saturate(.25 + .6*shade + .3*rim));
                    c = lerp(c, half3(.22,.74,.93), saturate(.55*streak + .25*rim)*shade);
                    c += sky*(.26*rim + .42*spec + .16*fine)*gain;
                    half skirt = 1 - smoothstep(0, .13, h + .05*(n-.5));
                    half top = smoothstep(.74, .97, h + .1*(n-.5));
                    half foam = saturate(skirt*(.55 + .6*n) + top*.7*n + fine*.55 + streak*.2*h);
                    c = lerp(c, half3(.9,.99,1.03)*(.8+.28*gain), foam*.8);
                    a *= saturate(.12 + .4*rim + .34*streak + .5*foam) * (1 - smoothstep(.86, 1, h));
                }
                else // 9 색 입힌 금속 · 유리 (2026-12-22 시계 장판 · 시간 정지 시계): 면 명암 + 위 모서리 빛 + 둘레를 도는 반짝임
                {
                    half3 tint = _Tint.rgb;
                    if (v < -.5) // 바닥 장판 면 (uv.x = 반경 비율): 옅은 색 + 테 쪽으로 진해짐 + 안쪽으로 도는 물결
                    {
                        half wave = .5 + .5*sin(u*26 - t*5);
                        c = tint*(.55 + .35*wave)*gain;
                        a *= (.1 + .22*smoothstep(.55, 1, u) + .06*wave)*_Tint.a;
                    }
                    else
                    {
                        half top = smoothstep(.55, 1, v);
                        half glint = pow(saturate(.5 + .5*sin(u*6.2831853 - t*2.6)), 14);
                        c = lerp(tint*.3, tint*1.05, saturate(.15 + .85*light));
                        c += lerp(tint, half3(1,1,1), .3)*(.6*spec + .35*rim + .3*top + .8*glint)*gain;
                        a *= saturate(.85 + .3*rim + .3*glint);
                    }
                }
                // Project onto the view plane so even a raised lip clears the cat.
                float3 offset = i.world - _Cat.xyz;
                float3 plane = offset - V*dot(offset,V);
                a *= lerp(1, smoothstep(.78,1.31,length(plane)), _Cat.w);
                c = MixFogColor(c, unity_FogColor.rgb*cover, i.heightFog.y);
                return half4(c*a,a*cover);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
