Shader "CatTang/EarlyArrival"
{
    Properties
    {
        _Shape ("Shape (0 cord, 1 hook, 2 cut, 3 shard, 4 cord aura, 5 cut aura)", Float) = 0
        _Heat ("Heat", Range(0, 1)) = 0.55
        _Motion ("Bend X/Y, tension, dissolve", Vector) = (0, 0, 0, 0)
        [HideInInspector] _CordSize ("Cord width and length", Vector) = (1, 1, 0, 0)
        [HideInInspector] _PullLight ("Pull glow and inward sweep phase", Vector) = (0, 0, 0, 0)
        _Rim ("Burnt rim", Color) = (0.655, 0.294, 0.125, 1)
        _Amber ("Amber", Color) = (1, 0.47, 0.16, 1)
        _Gold ("Gold", Color) = (1, 0.80, 0.17, 1)
        _Core ("Hot core", Color) = (1, 0.99, 0.95, 1)
        [HideInInspector] _DstBlend ("Destination blend", Float) = 0
        [HideInInspector] _DepthWrite ("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Blend One [_DstBlend]
        ZWrite [_DepthWrite]
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Shape, _Heat;
                float4 _Motion, _CordSize, _PullLight;
                float4 _Rim, _Amber, _Gold, _Core;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 position = input.positionOS.xyz;
                float3 normal = input.normalOS;
                if (_Shape < 0.5 || (_Shape >= 3.5 && _Shape < 4.5))
                {
                    float u = saturate(input.uv.x);
                    // Use the same centerline and tangent for the tube and its additive halo.
                    float belly = sin(PI * min(u, 1.0 - u));
                    float3 center = float3(_Motion.xy * belly, _CordSize.y * u);
                    float3 tangent = normalize(float3(_Motion.xy * (PI * cos(PI * u)), _CordSize.y));
                    float3 side = normalize(float3(tangent.z, 0.0, -tangent.x));
                    float width = _CordSize.x * smoothstep(0.0, 0.18, lerp(1.36, 0.56, u) - _Motion.w * 1.42);
                    if (_Shape < 0.5)
                    {
                        float3 up = cross(tangent, side);
                        float taper = smoothstep(0.0, 0.11, u) * smoothstep(0.0, 0.06, 1.0 - u);
                        float radius = width * (lerp(0.68, 0.94, taper) + belly * (0.10 + 0.05 * _Motion.z));
                        position = center + radius * (side * position.x + up * position.y);
                        normal = side * normal.x + up * normal.y + tangent * normal.z;
                    }
                    else
                    {
                        float3 view = TransformWorldToObjectDir(GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(center)));
                        float3 across = cross(tangent, view);
                        across = dot(across, across) > 0.000001 ? normalize(across) : side;
                        float haloWidth = lerp(0.42, 0.50, _PullLight.x);
                        position = center + across * position.x * width * haloWidth;
                    }
                }
                else if (_Shape >= 4.5)
                {
                    position.y += (input.uv.y - 0.5) * 0.78 * sin(PI * input.uv.x);
                    position.z -= 0.10;
                }
                output.positionWS = TransformObjectToWorld(position);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normal);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float u = input.uv.x;
                float v = input.uv.y;
                float heat = saturate(_Heat);
                float pullGlow = _PullLight.x;
                float bandDistance = abs(frac(u + _PullLight.y + 0.5) - 0.5);
                float sweep = (1.0 - smoothstep(0.024, 0.14, bandDistance)) * pullGlow;
                const half3 whiteGold = half3(1.38, 1.24, 0.96);
                if (_Shape >= 3.5)
                {
                    float across = abs(2.0 * v - 1.0);
                    float fade = 1.0 - _Motion.w;
                    if (_Shape >= 4.5)
                    {
                        float halo = 1.0 - smoothstep(0.18, 1.0, across);
                        float tips = pow(saturate(sin(PI * u)), 0.45);
                        return half4(lerp(_Gold.rgb, _Amber.rgb, across) * halo * tips * fade * heat * 0.60, 0);
                    }

                    float ends = smoothstep(0.0, 0.11, u) * smoothstep(0.0, 0.055, 1.0 - u);
                    float haloWeight = (1.0 - smoothstep(0.19, 1.0, across)) * (0.11 + 0.045 * _Motion.z);
                    half3 glow = lerp(_Gold.rgb, _Amber.rgb, across) * haloWeight;
                    float pullHalo = 1.0 - smoothstep(0.08, 1.0, across);
                    glow += lerp(whiteGold, half3(1.1, 0.68, 0.27), across) * pullHalo * (0.90 * pullGlow + 0.65 * sweep);
                    return half4(glow * ends * fade * heat, 0);
                }

                half face = abs(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));

                if (_Shape > 2.5)
                {
                    float cell = frac(52.9829189 * frac(dot(floor(input.positionCS.xy), float2(0.06711056, 0.00583715))));
                    clip(input.color.a - cell);
                    return half4(lerp(_Rim.rgb, input.color.rgb * 1.35, smoothstep(0.08, 0.52, face)), 1);
                }

                if (_Shape > 1.5)
                {
                    if (_Motion.w > 0)
                    {
                        float grain = frac(sin(dot(floor(input.uv * float2(67, 11)), float2(47.1, 93.7))) * 36541.1);
                        clip(0.47 + sin(PI * u) * 0.64 - _Motion.w * 1.42 + 0.4 * (grain - 0.5));
                    }
                    float edge = 1.0 - abs(2.0 * v - 1.0);
                    half3 fire = lerp(_Rim.rgb, _Amber.rgb, smoothstep(0.035, 0.20, edge));
                    fire = lerp(fire, _Gold.rgb * 1.14, smoothstep(0.14, 0.34, edge));
                    return half4(lerp(fire, _Core.rgb * 1.26, smoothstep(0.31, 0.57, edge) * heat), 1);
                }

                half3 body = lerp(_Rim.rgb, _Amber.rgb, smoothstep(0.26, 0.62, face));
                body = lerp(body, _Gold.rgb, smoothstep(0.58, 0.90, face));
                float core = smoothstep(0.80, 0.99, face) * lerp(0.28, 0.60, heat);
                half3 cord = lerp(body, _Core.rgb, core);
                float facingCore = smoothstep(0.35, 0.90, face);
                sweep *= 1.0 - step(0.5, _Shape); // The knot glows with the pull. Only the cord carries the moving band.
                cord = lerp(cord, whiteGold, pullGlow * lerp(0.20, 0.86, facingCore));
                cord += whiteGold * (pullGlow * 0.70 + sweep * 0.60) * facingCore;
                return half4(cord, 1);
            }
            ENDHLSL
        }
    }
}
