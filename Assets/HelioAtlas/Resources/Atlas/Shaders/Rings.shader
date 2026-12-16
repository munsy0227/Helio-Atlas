// SPDX-License-Identifier: GPL-3.0-only

Shader "HelioAtlas/Rings"
{
    Properties
    {
        _RingTex ("Density", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "OrbitLighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _LightDir;
                float4 _Pole;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 vertexPosition : TEXCOORD0;
                float3 view : TEXCOORD1;
                float r : TEXCOORD2;
            };

            Varyings vert(float3 p : POSITION)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(p);
                o.r = length(p);
                o.vertexPosition = TransformObjectToWorldDir(p) * o.r;
                o.view = _WorldSpaceCameraPos - TransformObjectToWorld(p);
                return o;
            }

            half4 frag(Varyings i) : SV_TARGET
            {
                bool saturn = _Pole.w == 6;
                float r = saturn ? i.r * 1.03495 : i.r;
                float lod = clamp(log2(max(1, fwidth(r) * 3640)), 0, 7.5);
                float density = ringDensity(r, (int)_Pole.w, lod, fwidth(r));
                float3 L = _LightDir.xyz;
                float3 V = normalize(i.view);
                // Intersect the shadow with the oblate planet in unit-sphere coordinates.
                float slope = dot(L,_Pole.xyz);
                float flattening = saturn ? .10837 : _Pole.w == 5 ? .0694 : .022;
                float3 ray = normalize(L + _Pole.xyz * slope * flattening);
                float shadow = visibility(i.vertexPosition, ray, max(.009,_LightDir.w), float4(0,0,0,1));
                float viewAngle = max(.083,abs(dot(V,_Pole.xyz)));
                float solarAngle = max(.13,abs(slope));
                float transmission = pow(max(.00001,1-saturate(density)), 1 / viewAngle);
                float alpha = 1 - transmission;
                float3 ice = float3(.44,.56,.67);
                if (saturn)
                {
                    float u = saturate((r * 58232 - 69300) / 71700);
                    float3 observed = SAMPLE_TEXTURE2D_LOD(_RingTex,sampler_RingTex,float2(u,.5),lod).rgb;
                    float lum = dot(observed,float3(.213,.715,.072));
                    ice = lerp(lum.xxx,observed,.55) / max(.34,pow(max(.001,density),.45));
                    ice = lerp(float3(.085,.078,.063), ice, .90);
                }
                float backlit = slope * dot(V,_Pole.xyz) < 0 ? lerp(.62,.18,density) : 1;
                float phase = 1 + .28 * pow(saturate(dot(L,V)),17);
                float illumination = (.38 + .78 * solarAngle) * backlit * shadow * phase;
                float indirect = .078 * saturate(2.7-i.r) * (.63+.37*dot(normalize(i.vertexPosition),L));
                return half4(ice * (illumination + max(.036,indirect)), alpha);
            }
            ENDHLSL
        }
    }
}
