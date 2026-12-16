// SPDX-License-Identifier: GPL-3.0-only

Shader "HelioAtlas/Corona"
{
    Properties
    {
        _Fire ("Solar texture", 2D) = "black" {}
        _SolarDisc ("Radius, extent, sunrise, glare", Vector) = (1,1,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Blend One One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Fire);
            SAMPLER(sampler_Fire);
            CBUFFER_START(UnityPerMaterial)
                float4 _SolarDisc;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 ray : TEXCOORD0;
                float3 center : TEXCOORD1;
            };
            Varyings vert(float3 p : POSITION)
            {
                Varyings o;
                float3 center = TransformObjectToWorld(float3(0,0,0));
                o.center = center - _WorldSpaceCameraPos;
                float3 f = normalize(o.center);
                float3 r = normalize(cross(float3(.001,1,0), f));
                float3 up = cross(f,r);
                o.ray = o.center + (p.x * r + p.y * up) * _SolarDisc.x * _SolarDisc.y;
                o.clip = TransformWorldToHClip(o.ray + _WorldSpaceCameraPos);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                float3 n = (dot(i.center, ray) * ray - i.center) / _SolarDisc.x;
                float altitude = max(0,length(n) - 1);
                float2 projected = TransformWorldToViewDir(n, false).xy;
                float angle = atan2(projected.y, projected.x + .00001);
                float2 uv = float2(angle * .159155 + .5, altitude * .46 + .21);
                float t = _Time.y;
                float flare = SAMPLE_TEXTURE2D(_Fire, sampler_Fire, uv + float2(t*.001,.08)).r;
                float noise = SAMPLE_TEXTURE2D(_Fire, sampler_Fire, uv * float2(6,1.2) - float2(0,.012 * t)).g;
                float stream = pow(max(.001, flare), 4) * (.4 + noise);
                float3 corona = float3(1,.24,.041) * (.3 + stream) * exp(-altitude * 7)
                    + float3(3.70,.95,.16) * exp(-altitude * (59 - 27 * saturate(stream)))
                    + float3(.046,.024,.011) * exp(-altitude * 1.6);
                float phase = uv.x * 19 + .028 * sin(t * .3);
                float cell = floor(phase);
                float seed = frac(sin(cell * 72.142 + 3) * 720.34);
                float arc = (frac(phase) - .5) * 4.8;
                float h = (.039 + .062 * seed) * (1 + .12 * sin(cell + t * .25));
                float dist = abs(length(float2(arc, altitude / h)) - 1);
                float loops = smoothstep(.67,.93,seed) * exp(-18 * dist) * (.15 + noise * .93);
                corona += float3(3.55,.70,.105) * loops * exp(-6 * altitude);
                // Optical glare falls off with apparent distance. It subsides in the solar close-up.
                float wave = sin(angle * 21 + .27 * sin(angle * 113)) * sin(angle * 43 - .08 * t);
                float fans = pow(saturate(.5 + .5 * cos(angle * 8 - .23)),20);
                float spikes = pow(saturate(.5 + .5 * cos(angle * 6 + .64)),125);
                float spread = exp(-.77 * altitude);
                float streak = exp(-abs(projected.y) * 14) * exp(-.36 * altitude);
                float scattering = (.97 + wave * .08 + fans * .065) * spread
                    + (.31 + .16 * spikes + .032 * fans) * exp(-.37 * altitude);
                corona += .45 * _SolarDisc.w * ((float3(.47,.212,.063) * scattering
                    + float3(.46,.27,.109) * streak) * (1 - smoothstep(8,12,altitude))
                    + float3(2.6,1.12,.38) * exp(-3.0 * altitude));
                float veil = (2.4 * exp(-.55 * altitude) + .18 * exp(-.17 * altitude))
                    * (1 - smoothstep(21,30,altitude));
                corona += _SolarDisc.z * veil * float3(1.22,.73,.31);
                return half4(corona, 0);
            }
            ENDHLSL
        }
    }
}
