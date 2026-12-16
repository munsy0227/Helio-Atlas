// SPDX-License-Identifier: GPL-3.0-only

Shader "HelioAtlas/Sky"
{
    Properties
    {
        _StarMap("Milky Way", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_StarMap);
            SAMPLER(sampler_StarMap);
            float _Level;
            struct Output
            {
                float4 pos : SV_POSITION;
                float3 ray : TEXCOORD0;
            };
            Output vert(float3 p : POSITION)
            {
                Output o;
                o.pos = TransformObjectToHClip(p);
                o.ray = p;
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                float3 d = normalize(i.ray);
                // Ecliptic J2000 -> equatorial -> Galactic. The sky map is centred on Sagittarius.
                float3 eq = float3(d.x, .917482 * d.z - .397777 * d.y, .397777 * d.z + .917482 * d.y);
                float3 g = mul(float3x3(
                    -.05487556, -.87343709, -.48383502,
                     .49410943, -.44482963,  .74698224,
                    -.86766615, -.19807637,  .45598378), eq);
                float2 uv = float2(.5 - atan2(g.y,g.x) * .15915494, asin(clamp(g.z,-1,1)) * .318309886 + .5);
                float3 stars = SAMPLE_TEXTURE2D_LOD(_StarMap, sampler_StarMap, uv, 2.35).rgb;
                float3 distant = SAMPLE_TEXTURE2D_LOD(_StarMap, sampler_StarMap, uv, 4.7).rgb;
                float3 haze = min(distant * 1.38 + .001, stars);
                haze = .32 * distant + .68 * haze;
                haze *= float3(.88,.96,1.08) * _Level;
                float3 floorColor = float3(.00091,.0018,.0039);
                return half4(haze + floorColor, 1);
            }
            ENDHLSL
        }
    }
}
