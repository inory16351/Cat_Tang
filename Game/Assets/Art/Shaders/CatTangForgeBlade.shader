// 빛으로 빚어지는 칼날 (ForgeBlade.cs). z 0 → 1 = 손잡이 → 칼끝, x −0.5 ~ 0.5 = 폭
// _Form: 손잡이부터 칼끝까지 생겨남(앞머리는 희게 달아오름) · _Break: 조각나 사라짐 · _Heat: 번쩍임
Shader "CatTang/ForgeBlade"
{
    Properties
    {
        _Deep ("Steel", Color) = (0.07, 0.03, 0.05, 1)
        _Color ("Body", Color) = (1, 0.06, 0.08, 1)
        _Hot ("Hot", Color) = (1, 0.93, 0.9, 1)
        _Form ("Form", Range(0, 1)) = 1
        _Break ("Break", Range(0, 1)) = 0
        _Heat ("Heat", Range(0, 1)) = 0
        _Ghost ("See through", Range(0, 1)) = 0
        _Size ("Size (m)", Vector) = (1.5, 0.3, 8, 0)
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Deep, _Color, _Hot;
            float4 _Size;
            float _Form, _Break, _Heat, _Seed, _Ghost;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
        struct V { float4 cs : SV_POSITION; float3 os : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float2 uv : TEXCOORD3; };
        V vert(A i)
        {
            V o; o.uv = i.uv; o.os = i.pos.xyz; o.ws = TransformObjectToWorld(i.pos.xyz);
            o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); return o;
        }
        float2 Hash2(float2 p) { p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3))); return frac(sin(p) * 43758.5453); }
        // 유리 조각 칸: x = 칸 번호 값, y = 칸 경계까지 거리
        float2 Cell(float2 p)
        {
            float2 g = floor(p), f = frac(p); float a = 9, b = 9; float2 id = 0;
            for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
            {
                float2 o = float2(x, y), h = Hash2(g + o); float d = length(o + h - f);
                if (d < a) { b = a; a = d; id = h; } else b = min(b, d);
            }
            return float2(id.x, b - a);
        }
        // 남아 있는 정도(0 미만 = 없음)
        float Alive(float3 os, out float2 cell)
        {
            cell = Cell(float2(os.x * _Size.x, os.z * _Size.z) * 2.1 + _Seed * 17);
            float f = _Form * 1.16 - os.z - cell.x * 0.13;                       // 조각 단위로 붙어 나감
            float b = 1.12 - _Break * 1.3 - cell.x * 0.75 - (1 - os.z) * 0.2;    // 손잡이 쪽부터 부서짐
            return min(f, _Break > 0 ? b : 9);
        }
        ENDHLSL

        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target { float2 c; clip(Alive(i.os, c)); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Body"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target
            {
                float2 cell; float alive = Alive(i.os, cell); clip(alive);
                float3 N = normalize(i.n), W = GetWorldSpaceNormalizeViewDir(i.ws);
                half rim = pow(saturate(1 - abs(dot(N, W))), 1.4);
                half facet = 0.5 + 0.5 * dot(N, normalize(float3(0.4, 0.8, -0.35)));
                // 검은 강철 몸 + 날에서 안쪽으로 번지는 붉은 달아오름 + 날 끝 흰 선 + 가운데 홈을 흐르는 빛
                half side = min(i.uv.x, 1 - i.uv.x) * 2;                         // 0 = 날, 1 = 한가운데
                half flow = 0.5 + 0.5 * sin(i.os.z * _Size.z * 1.7 - _Time.y * 22);
                half3 c = lerp(_Deep.rgb, _Deep.rgb * 2.4 + 0.06, facet);
                c = lerp(c, _Color.rgb, saturate(pow(saturate(1 - side), 3.2) * 1.3 + rim * 0.1 + _Heat * 0.35 * (1 - side)));
                c = lerp(c, _Color.rgb * 1.1, smoothstep(0.88, 0.94, side) * (0.3 + 0.7 * flow));
                c = lerp(c, _Hot.rgb, 1 - smoothstep(0.1, 0.2, side));
                half seam = 1 - smoothstep(0.02, 0.09, cell.y);
                half young = 1 - smoothstep(0.0, 0.2, alive);                    // 막 생긴(부서지는) 자리
                c = lerp(c, _Hot.rgb * 1.2, saturate(young + seam * (0.25 * young + _Break * 0.8 + (1 - _Form) * 0.4)));
                c = lerp(c, _Hot.rgb, _Heat * 0.5 * (1 - smoothstep(0.1, 0.75, side)));
                half a = 0.94 * (1 - _Break * 0.5) * (1 - _Ghost);
                return half4(c * a, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
