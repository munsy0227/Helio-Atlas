// SPDX-License-Identifier: GPL-3.0-only

Shader "HelioAtlas/Stars"
{
    SubShader
    {
        Tags { "Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Output
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 color : COLOR;
            };

            Output vert(float3 p : POSITION, float2 uv : TEXCOORD0, float4 color : COLOR)
            {
                Output o;
                o.clip = TransformWorldToHClip(p * 4500);
                float size = 2.58 * color.a * max(.9, _ScreenParams.y / 1080);
                o.clip.xy += uv * 2.0 * size / _ScreenParams.xy * o.clip.w;
                o.color = color.rgb;
                o.uv = uv;
                return o;
            }
            half4 frag(Output i) : SV_TARGET
            {
                float d = dot(i.uv,i.uv);
                float core = exp(-31 * d);
                float halo = .068 * exp(-5.5 * d);
                return half4((core + halo) * i.color * 1.76, 0);
            }
            ENDHLSL
        }
    }
}
