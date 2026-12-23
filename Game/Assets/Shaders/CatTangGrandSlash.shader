// 큰 참격 리본 (사신의 낫): BladeStreak.BeginGrand가 그리는 여러 겹 띠.
// UV.x = 꼬리(0) → 칼끝 머리(1), UV.y = 칼끝 바깥 날(0) → 안쪽(1).
// COLOR.r = 휘두름 세기, COLOR.g = 나이(0~1), COLOR.b = 겹 종류, COLOR.a = 겹 씨앗.
//   b 0   몸통: 흰 날 → 진홍 → 보라 붓결, 안쪽부터 결대로 찢겨 사라짐
//   b .2  심지: 바깥 날을 따라 달리는 흰 섬광 선
//   b .4  메아리: 몸통 바깥 · 안쪽에 따로 그은 가는 붓선 (끊김)
//   b .6  번짐: 넓고 옅은 빛 번짐
Shader "CatTang/GrandSlash"
{
    Properties
    {
        _MainTex ("Flow (R grain G decay B intensity)", 2D) = "gray" {}
        _Color ("Base", Color) = (1, 0.1, 0.16, 1)
        _HotColor ("Hot edge", Color) = (1, 0.93, 0.95, 1)
        _DeepColor ("Deep inner", Color) = (0.34, 0.05, 0.46, 1)
        _Intensity ("HDR boost", Float) = 2.6
        _Scroll ("Scroll", Float) = 0.7
        _Seed ("Seed", Float) = 0
        // 1 = 식으면 흰 날도 같이 꺼지고 꼬리부터 찢겨 사라짐 (2026-12-21 사용자: 남은 궤적이 선처럼 보임)
        _Cool ("Cool with age", Float) = 0
        _AgeAdd ("Extra age", Float) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Color, _HotColor, _DeepColor;
            float _Intensity, _Scroll, _Seed, _Cool, _AgeAdd, _Alpha;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }

            // 식는 리본 한 겹. flow · streak은 밖에서 읽어 넘김
            float4 Cooled (float layer, float q, float a, float energy, float age, float3 flow, float streak, float endFade)
            {
                // 꼬리(q 0) → 머리(q 1)로 번져 가는 찢김. 결(streak)을 따라 갈라져 리본 끝처럼 풀림
                float wipe = age * 1.5 - 0.42;
                float fray = smoothstep(wipe - 0.12, wipe + 0.2, q + (streak - 0.5) * 0.5);
                if (layer > 0.5)   // 넓은 빛 번짐
                {
                    float h = pow(saturate(sin(a * UNITY_PI)), 1.8) * (1 - smoothstep(0.05, 0.85, age)) * smoothstep(0.0, 0.25, q) * (1 - smoothstep(0.9, 1.0, q));
                    float3 c = lerp(_DeepColor.rgb * 1.3, _Color.rgb, saturate(1.35 - a));
                    return float4(c * h * (0.45 + 0.5 * energy) * _Alpha, 0);
                }
                if (layer > 0.3) return 0;   // 겉도는 가는 선은 안 그림
                if (layer > 0.1)   // 막 벤 순간의 흰 심지
                {
                    float v = pow(saturate(sin(a * UNITY_PI)), 1.6) * (1 - smoothstep(0.0, 0.3, age)) * smoothstep(0.05, 0.45, q) * (1 - smoothstep(0.93, 1.0, q)) * (0.55 + 0.45 * energy);
                    return float4(_HotColor.rgb * v * _Intensity * _Alpha, v * 0.5 * _Alpha);
                }
                float heat = 1 - smoothstep(0.08, 0.5, age);
                float edge = smoothstep(0.0, lerp(0.05, 0.34, age), a + (flow.g - 0.5) * 0.12 * age);
                float back = 1 - smoothstep(0.45, 1.0, a + (streak - 0.5) * 0.65 + age * 0.12);
                float grain = smoothstep(age * 0.85 - 0.16, age * 0.85 + 0.08, flow.g * 0.5 + streak * 0.5 + 0.1);
                float b = edge * back * grain * fray * smoothstep(0.0, 0.16, q) * lerp(0.65, 1.0, energy) * endFade;
                float3 k = lerp(_Color.rgb * 1.5, _HotColor.rgb * _Intensity, heat * (1 - smoothstep(0.03, 0.26, a)));
                k = lerp(k, _DeepColor.rgb * 1.15, smoothstep(0.32, 0.85, a) * (1 - 0.35 * heat));
                k *= lerp(0.72, 1.28, streak) * lerp(0.9, 1.1, flow.r);
                k *= 1 + smoothstep(0.8, 1.0, q) * heat * 0.8;
                // 식을수록 불투명한 띠 → 비치는 빛
                return float4(k * b * _Alpha, saturate(b * lerp(0.95, 0.6, smoothstep(0.2, 0.85, age))) * _Alpha);
            }

            float4 frag (v2f i) : SV_Target
            {
                float q = saturate(i.uv.x), a = saturate(i.uv.y);
                float energy = i.color.r, age = saturate(i.color.g + _AgeAdd), layer = i.color.b, sd = i.color.a;
                float t = _Time.y;
                float3 flow = tex2D(_MainTex, float2(q * 1.3 + _Seed - t * _Scroll, a * 0.9 + 0.05)).rgb;
                float streak = tex2D(_MainTex, float2(q * 0.42 + _Seed * 1.7 + sd * 3.1, a * 2.4 + 0.13)).r;
                float endFade = 1 - smoothstep(0.78, 1.0, age);

                if (_Cool > 0.5) return Cooled(layer, q, a, energy, age, flow, streak, endFade);

                if (layer > 0.5)   // 번짐
                {
                    float h = pow(saturate(sin(a * UNITY_PI)), 2.2) * (1 - smoothstep(0.0, 0.75, age)) * smoothstep(0.0, 0.25, q);
                    float3 c = lerp(_DeepColor.rgb * 1.6, _Color.rgb, saturate(1.25 - a));
                    return float4(c * h * (0.30 + 0.45 * energy), 0);
                }
                if (layer > 0.3)   // 메아리 붓선
                {
                    float lineMask = pow(saturate(sin(a * UNITY_PI)), 1.4);
                    float ends = smoothstep(0.0, 0.3, q) * (1 - smoothstep(0.82, 1.0, q));
                    float dashN = tex2D(_MainTex, float2(q * 2.1 + sd * 5.3 - t * _Scroll * 1.4, 0.37 + sd * 0.4)).g;
                    float dash = smoothstep(0.3, 0.5, dashN + 0.32 - age * 0.55);
                    float v = lineMask * ends * dash * (1 - smoothstep(0.15, 0.8, age));
                    float3 c = lerp(_Color.rgb * 1.7, _HotColor.rgb * 1.4, lineMask * lineMask * 0.6);
                    return float4(c * v, v * 0.55);
                }
                if (layer > 0.1)   // 심지 섬광
                {
                    float lineMask = pow(saturate(sin(a * UNITY_PI)), 2.0);
                    float fade = 1 - smoothstep(0.0, 0.6, age + (flow.g - 0.5) * 0.2);
                    float v = lineMask * fade * smoothstep(0.0, 0.3, q) * (0.55 + 0.45 * energy);
                    return float4(_HotColor.rgb * v * _Intensity * 1.35, v * 0.65);
                }

                // 몸통
                float edgeIn = smoothstep(0.0, 0.035, a);
                // 안쪽 가장자리는 붓결 줄무늬로 들쭉날쭉
                float inner = 1 - smoothstep(0.5, 1.0, a + (streak - 0.5) * 0.6);
                // 안쪽 · 꼬리부터 결대로 찢겨 사라지고 바깥 날은 끝까지 남음
                float n = flow.g * 0.5 + streak * 0.5;
                float d = pow(age, 1.6) * (1.0 + a * 0.8);
                float alive = smoothstep(d - 0.08, d + 0.06, n * 0.85 + 0.12 + (1 - a) * 0.18);
                float tail = smoothstep(0.0, 0.18, q);
                float body = edgeIn * inner * alive * tail * lerp(0.6, 1.0, energy) * endFade;

                float3 col = lerp(_HotColor.rgb * _Intensity, _Color.rgb * 1.8, smoothstep(0.04, 0.24, a));
                col = lerp(col, _DeepColor.rgb, smoothstep(0.30, 0.78, a));
                col = lerp(col, _DeepColor.rgb * 1.2, smoothstep(0.35, 1.0, age) * 0.55);
                col *= lerp(0.82, 1.18, flow.r) * lerp(0.85, 1.15, streak);
                col *= 1 + smoothstep(0.86, 1.0, q) * (1 - age) * 1.1;   // 머리 섬광
                return float4(col * body, saturate(body * 0.95));
            }
            ENDCG
        }
    }
}
