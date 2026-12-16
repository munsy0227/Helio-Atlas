// SPDX-License-Identifier: GPL-3.0-only

Shader "HelioAtlas/Path"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Offset;
            float4 _Rates;
            float4 _Color;
            float4 _Body;
            struct Output
            {
                float4 clip : SV_POSITION;
                float side : TEXCOORD0;
                float weight : TEXCOORD1;
            };

            Output vert(float3 pos : POSITION, float3 chart : NORMAL, float3 tangent : TEXCOORD1, float3 tangentMap : TEXCOORD2, float2 uv : TEXCOORD0)
            {
                Output o;
                float3 p = pos * _Rates.x + chart * _Rates.y + _Offset.xyz;
                float3 slope = tangent * _Rates.x + tangentMap * _Rates.y;
                o.clip = TransformWorldToHClip(p);
                float4 next = TransformWorldToHClip(p + slope);
                float2 dir = (next.xy * o.clip.w - o.clip.xy * next.w) * _ScreenParams.xy;
                float2 normal = float2(-dir.y,dir.x) / max(1e-12, length(dir));
                o.clip.xy += normal * uv.x * 2.0 * _Rates.z / _ScreenParams.xy * o.clip.w;
                o.side = uv.x;
                float distance = length(p - _Body.xyz);
                float separation = max(_Body.w, .001);
                float clearance = smoothstep(1.08, 2.15, distance / separation);
                float angle = dot(normalize(p - _Offset.xyz), normalize(_Body.xyz - _Offset.xyz));
                float approach = saturate(.5 + .5 * angle);
                o.weight = clearance * lerp(.36 + .64 * approach * approach, 1, _Rates.w);
                return o;
            }

            half4 frag(Output i) : SV_TARGET
            {
                return half4(_Color.rgb, _Color.a * i.weight * (1 - smoothstep(.015, 1, abs(i.side))));
            }
            ENDHLSL
        }
    }
}
