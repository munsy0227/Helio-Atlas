// SPDX-License-Identifier: GPL-3.0-only

Shader "HelioAtlas/Pebbles"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Offset;
            float4 _Rates;
            struct Input
            {
                float3 vertexPosition : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 clip : SV_POSITION;
                float3 color : COLOR;
            };
            Output vert(Input i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Output o;
                float3 center = TransformObjectToWorld(float3(0,0,0));
                float d = length(center);
                float a = atan2(center.z,center.x) + _Rates.z / sqrt(d*d*d);
                float3 dir = float3(cos(a),center.y/d,sin(a));
                float radius = d * _Rates.x + 1.94 * log(1 + 4.15 * d) * _Rates.y;
                float3 p = dir * radius + _Offset.xyz;
                p += TransformObjectToWorldDir(i.vertexPosition,false) * (_Rates.x + _Rates.y);
                o.clip = TransformWorldToHClip(p);
                o.color = (.16 + saturate(dot(TransformObjectToWorldNormal(i.normal),-dir))) *
                    float3(.31,.285,.25) * _Rates.w;
                return o;
            }
            half4 frag(Output i) : SV_TARGET
            {
                return half4(i.color, 1);
            }
            ENDHLSL
        }
    }
}
