// SPDX-License-Identifier: GPL-3.0-only

Shader "HelioAtlas/Halo"
{
    Properties
    {
        _Tint ("Atmosphere", Vector) = (0,0,0,0)
        _Sun ("Direction to Sun", Vector) = (0,1,0,0)
        _Ellipsoid ("Pole, oblateness", Vector) = (0,1,0,0)
        _AirShell ("Radius, extent, Earth, scale height", Vector) = (1,1,0,.005)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-8" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "EarthAir.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _AirShell;
                float4 _Sun;
                float4 _Tint;
                float4 _Ellipsoid;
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
                o.ray = o.center + (p.x * r + p.y * up) * _AirShell.x * _AirShell.y;
                o.clip = TransformWorldToHClip(o.ray + _WorldSpaceCameraPos);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                // Transform an oblate planet to a unit sphere before computing tangent height.
                float3 pole = _Ellipsoid.xyz;
                float3 d = normalize(ray + pole * dot(ray,pole) * _Ellipsoid.w);
                float3 center = i.center + pole * dot(i.center,pole) * _Ellipsoid.w;
                float3 n = (dot(center, d) * d - center) / _AirShell.x;
                float altitude = max(0,length(n) - 1);
                if (_AirShell.z > .5)
                {
                    float hKm = altitude * PlanetKm;
                    clip(TopKm - hKm);
                    float halfChord = sqrt(max(0,(TopKm - hKm) * (2 * PlanetKm + TopKm + hKm)));
                    float3 sun = normalize(_Sun.xyz + pole * dot(_Sun.xyz,pole) * _Ellipsoid.w);
                    int samples = _AtlasDetail < .5 ? 8 : 16;
                    AirPath air = airAlong(n * PlanetKm + d * halfChord, -d, sun, 2 * halfChord, samples);
                    // A faint blue layer of multiply scattered twilight beyond the terminator.
                    float twilight = smoothstep(-.16,.018,dot(normalize(n),sun));
                    air.radiance += float3(.009,.043,.15) * twilight * exp(-hKm / 12);
                    float nearView = saturate(_AirShell.z - 1);
                    float forward = exp(-length(cross(sun,d)) * 8) * saturate(dot(sun,d));
                    float horizon = exp(-abs(hKm - 11) * .055);
                    air.radiance += float3(1.9,.54,.103) * forward * horizon * twilight * nearView;
                    air.radiance += float3(.035,.155,.60) * exp(-hKm / 19) * (1 - nearView)
                        * smoothstep(-.026,.26,dot(normalize(n),sun));
                    return half4(air.radiance, 1 - air.transmission.g);
                }
                float3 outward = normalize(n);
                float mu = dot(outward, _Sun.xyz);
                float illumination = smoothstep(-.14,.34,mu);
                float tangentDepth = altitude / max(.00001, _AirShell.w);
                float3 redShift = float3(1.6,.35,.065) * exp(-abs(mu+.025) * 17);
                float3 color = _Tint.rgb * (.006 + 1.16 * illumination) * exp(-1.22 * tangentDepth);
                color += (redShift * .23 + _Tint.rgb * (.012 + .11 * illumination)) * exp(-.44 * tangentDepth);
                color += float3(.23,.32,.49) * illumination * exp(-5.6 * tangentDepth);
                return half4(color, 0);
            }
            ENDHLSL
        }
    }
}
