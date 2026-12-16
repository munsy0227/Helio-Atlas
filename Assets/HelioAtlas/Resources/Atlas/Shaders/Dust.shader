// SPDX-License-Identifier: GPL-3.0-only

Shader "HelioAtlas/Dust"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-18" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Offset;
            float4 _Rates;
            struct Output
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 color : COLOR;
            };
            Output vert(float3 data : POSITION, float2 uv : TEXCOORD0, float4 color : COLOR)
            {
                Output o;
                float a = data.x + _Rates.z / sqrt(data.y * data.y * data.y);
                float3 dir = float3(cos(a),data.z,sin(a));
                float radius = data.y * _Rates.x + 1.94 * log(1 + 4.15 * data.y) * _Rates.y;
                float3 p = dir * radius + _Offset.xyz;
                o.clip = TransformWorldToHClip(p);
                float pixels = 1.12 + color.a * 1.4;
                o.clip.xy += uv * pixels * 2.0 / _ScreenParams.xy * o.clip.w * max(.82, _ScreenParams.y / 1080);
                o.uv = uv;
                o.color = lerp(color.rgb, dot(color.rgb,float3(.22,.69,.09)).xxx, .38) * _Rates.w * (.24 + .84 * color.a);
                return o;
            }
            half4 frag(Output i) : SV_TARGET
            {
                float mask = exp(-2.8 * dot(i.uv,i.uv));
                return half4(i.color * mask * mask, 0);
            }
            ENDHLSL
        }
    }
}
