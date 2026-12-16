// SPDX-License-Identifier: GPL-3.0-only

Shader "HelioAtlas/Globe"
{
    Properties
    {
        _Albedo ("Surface", 2D) = "white" {}
        _City ("Lights", 2D) = "black" {}
        _CityInset ("Northeast Asia", 2D) = "black" {}
        _Clouds ("Clouds", 2D) = "black" {}
        _Weather ("Cloud volume", 3D) = "" {}
        _Ocean ("Sea", 2D) = "black" {}
        _Bump ("Relief", 2D) = "bump" {}
        _Terrain ("Elevation", 2D) = "gray" {}
        _RingTex ("Radial density", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "OrbitLighting.hlsl"
            #include "EarthAir.hlsl"
            TEXTURE2D(_Albedo);
            SAMPLER(sampler_Albedo);
            TEXTURE2D(_City);
            TEXTURE2D(_CityInset);
            SAMPLER(sampler_CityInset);
            TEXTURE2D(_Clouds);
            TEXTURE2D(_Ocean);
            TEXTURE2D(_Bump);
            TEXTURE2D(_Terrain);

            CBUFFER_START(UnityPerMaterial)
                float4 _LightDir;
                float4 _Pole;
                float4 _Tint;
                float4 _Shape;
                float4 _BlockA;
                float4 _BlockB;
                float4 _BlockC;
                float4 _BlockD;
                float4 _Terrain_TexelSize;
                float _Glare;
                float _Relief;
                float _NearView;
                float _Dawn;
            CBUFFER_END

            #include "EarthWeather.hlsl"
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float3 local : TEXCOORD4;
                float ambientVisibility : TEXCOORD5;
            };

            Varyings vert(float3 pos : POSITION, float3 norm : NORMAL, float2 uv : TEXCOORD0, float4 color : COLOR)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(pos);
                o.pos = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(norm);
                o.tangentWS = TransformObjectToWorldDir(float3(-pos.z, .00001, pos.x));
                o.local = TransformObjectToWorldDir(pos * _Shape.xyz, false)
                    / max(1e-12, length(TransformObjectToWorldDir(float3(1,0,0), false)));
                o.uv = uv;
                o.ambientVisibility = color.r;
                return o;
            }

            float3 solar(float2 uv, float mu, float3 baseColor)
            {
                float time = _Time.y;
                float2 shift = float2(.0013 * time, .0015 * sin(time * .16 + uv.x * 78));
                float3 cells = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, frac(uv * 3 + shift)).rgb;
                float3 threads = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, frac(uv * 9 - cells.rg * .018)).rgb;
                float heat = saturate(.015 + .89 * pow(saturate(baseColor.g),.59) + .27 * sqrt(cells.g) + .21 * threads.g);
                float filaments = saturate((heat - .33) * 1.57);
                float3 fire = float3(.47,.029,.003) * (.62 + baseColor.r * .54)
                    + float3(1.14,.48,.049) * filaments
                    + float3(2.5,1.4,.34) * pow(filaments,3.5);
                fire *= .43 + .61 * pow(mu, .54);
                float3 whiteHot = float3(3.7,2.14,.85) * (.52 + 1.45 * heat) * (.36 + .7 * sqrt(mu));
                float3 sunlight = lerp(fire, whiteHot, _Glare);
                return sunlight * (1 + _Dawn * float3(6.6,7.8,11));
            }

            float2 angularUV(float v)
            {
                return float2(.15915494 / max(.16, sin(PI * v)), .31830989);
            }

            float elevation(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_Terrain, sampler_Albedo, uv).r;
            }

            // Slopes and local horizon use the DEM's metric scale, relative to the body radius.
            float3 rockNormal(float2 uv, float3 N, float3 T, float3 B, float3 L,
                inout float light, inout float occlusion)
            {
                float2 direction = angularUV(uv.y);
                float stepSize = clamp(max(6.2831853 * _Terrain_TexelSize.x, 1.9 * fwidth(uv.y)), .0006, .017);
                float2 sampleSize = direction * stepSize;
                float h = elevation(uv);
                float east = elevation(uv + float2(sampleSize.x,0));
                float west = elevation(uv - float2(sampleSize.x,0));
                float north = elevation(uv + float2(0,sampleSize.y));
                float south = elevation(uv - float2(0,sampleSize.y));
                float2 slope = float2(east-west,north-south) * (.73 * _Relief / stepSize);
                float hollow = .25 * (east + west + south + north) - h;
                float nearby = SAMPLE_TEXTURE2D_LOD(_Terrain, sampler_Albedo, uv, 4.35).r;
                occlusion *= 1 - .46 * saturate(13 * (nearby - h) + 37 * hollow);
                float sun = dot(N,L);
                if (sun > -.09 && sun < .65)
                {
                    float2 along = float2(dot(T,L),dot(B,L)) * direction;
                    float horizon = -.09;
                    float radius = stepSize * 1.65;
                    [unroll]
                    for (int k = 0; k < 5; k++)
                    {
                        float z = SAMPLE_TEXTURE2D_LOD(_Terrain, sampler_Albedo, uv+along*radius, .79*k).r;
                        horizon = max(horizon, (z-h) * _Relief / radius - radius * .5);
                        radius *= 1.88;
                    }
                    light *= lerp(.096,1,smoothstep(horizon-.025, horizon+.048, sun));
                }
                return normalize(N - T * slope.x - B * slope.y);
            }

            float cloudCover(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_Clouds, sampler_Albedo, uv).r;
            }

            float3 earth(float3 color, float2 uv, float3 N, float3 T, float3 B, float3 L, float3 V,
                float mu, float sun, float lit, float ambient)
            {
                float ocean = SAMPLE_TEXTURE2D(_Ocean, sampler_Albedo, uv).r;
                float3 relief = UnpackNormal(SAMPLE_TEXTURE2D(_Bump, sampler_Albedo, uv));
                float3 normal = normalize(N + (T * relief.x + B * relief.y) * .93 * (1-ocean));
                float2 direction = angularUV(uv.y);
                float2 towards = float2(dot(T,L), dot(B,L)) * direction;
                float2 sight = float2(dot(T,V), dot(B,V)) * direction;
                // Project sight and sunlight independently to a thin shell at 9–13 km altitude.
                float2 layer = uv + float2(_Tint.a,0);
                float2 cloudUV = layer + sight * (.00184 / max(.105,mu));
                float2 shadowUV = layer + towards * (.00159 / max(.086,sun));
                float cover = cloudCover(cloudUV);
                float upper = cloudCover(cloudUV + towards * .00125);
                float lower = cloudCover(cloudUV - towards * .00125);
                float thickness = saturate(1.34 * cover + .13 * (cover - upper));
                float shadow = saturate(cloudCover(shadowUV) * 1.41);
                float reliefLight = clamp(1.06 + .84 * (lower - upper), .46,1.54);

                float daylight = smoothstep(-.058,.09,sun);
                float3 ground = color * lerp(float3(1.12,1.04,.94), float3(.28,.82,1.14), ocean);
                ground *= (.024 + 1.44 * max(0,dot(normal,L))) * daylight * (1 - .67 * shadow);
                float3 H = normalize(L + V);
                float specAngle = saturate(dot(H,N));
                float fresnel = .025 + .975 * pow(1 - saturate(dot(H,V)),5);
                float sheen = (.66 * pow(specAngle,24) + 6.2 * pow(specAngle,260)
                    + 17.6 * pow(specAngle,1300)) * fresnel;
                ground += float3(1.1,.97,.74) * sheen * ocean * (1-.86*shadow) * daylight;
                float silver = pow(saturate(dot(L,-V)), 3.0) * pow(1-mu,2.4);
                float3 scattering = lerp(float3(1,.41,.21),float3(1,.985,.955),smoothstep(-.025,.23,sun));
                float3 clouds = scattering * (1.25 * max(0, sun + .042) * reliefLight
                    + (.058 + .47 * silver) * smoothstep(-.124,.105,sun));
                float3 radiance = lerp(ground, clouds, thickness);
                radiance += float3(.19,.38,.76) * thickness * (.026 + .12 * daylight);

                float3 night = SAMPLE_TEXTURE2D(_City, sampler_Albedo, uv).rgb;
                float lights = max(0,max(night.r, night.g) - .004);
                float darkness = 1 - smoothstep(-.18,.018,sun);
                float3 city = float3(3.8,1.6,.51) * lights * darkness * (1 - .84 * thickness);
                if (_NearView > .001)
                {
                    float4 weather = weatherLayer(layer,sight,N,L,V,mu);
                    float3 lithosphere = ground + float3(.0011,.0022,.0051)
                        * (1 + 1.8 * smoothstep(-.18,.12,sun));
                    float3 airglow = float3(.004,.018,.063) * exp(-mu*mu*14)
                        * smoothstep(-.23,.012,sun);
                    float3 nightGlow = SAMPLE_TEXTURE2D_LOD(_City, sampler_Albedo, uv, 2.6).rgb;
                    float dots = SAMPLE_TEXTURE3D_LOD(_Weather, sampler_Weather,
                        TransformWorldToObjectDir(N) * 124, 0).g;
                    // The regional Black Marble raster has a geographic cutline. Feather it over
                    // 2 degrees on all four sides so a manual orbit can cross it continuously.
                    float2 pos = uv * float2(360,180) - float2(295,114);
                    float2 size = float2(40,25);
                    float2 edge = min(pos, size-pos);
                    float blend = smoothstep(0,2,min(edge.x,edge.y));
                    float2 inset = pos / size;
                    float urban = SAMPLE_TEXTURE2D(_CityInset, sampler_CityInset, inset).r;
                    float spill = SAMPLE_TEXTURE2D_LOD(_CityInset, sampler_CityInset, inset, 3.5).r;
                    float streetLight = lerp(lights * (.05 + smoothstep(.47,.88,dots)),
                        urban * (.48 + .62 * smoothstep(.35,.8,dots)), blend);
                    float3 street = float3(1.65,.68,.25) * darkness * streetLight;
                    float3 indirect = float3(.16,.063,.023) * darkness
                        * lerp(max(0,nightGlow.r - .003),spill,blend);
                    city = lerp(city, street * weather.a + indirect, _NearView);
                    radiance = lerp(radiance, lithosphere * weather.a + weather.rgb + airglow, _NearView);
                }
                float3 result = 0;
                if (_NearView > 0 || _AtlasDetail > .5)
                {
                    int samples = _NearView > .01 ? (_AtlasDetail < .5 ? 6 : 12) : 7;
                    AirPath path = airAlong(N * PlanetKm,V,L,distanceToLayer(mu,TopKm),samples);
                    float3 skyLight = color * float3(.34,.54,1) * ambient + float3(.001,.002,.005) * darkness;
                    float3 outside = path.radiance + float3(.009,.043,.15) * smoothstep(-.16,.018,sun)
                        * exp(-mu*mu*95);
                    float3 rim = float3(.037,.166,.68) * exp(-mu*mu*85) * smoothstep(-.015,.3,sun);
                    outside = lerp(outside * float3(.66,.78,.91) + rim, outside, _NearView);
                    result = (radiance * lit + city + skyLight) * path.transmission + outside * lit;
                }
                else
                {
                    float3 airLight = float3(.061,.265,.89);
                    float slant = 1 / sqrt(.006 + mu * mu);
                    float3 extinction = exp(-float3(.034,.081,.135) * slant);
                    float3 haze = airLight * (.012 + .029 * slant) * smoothstep(-.145,.48,sun);
                    float3 rim = float3(.115,.45,1.35) * exp(-mu*mu * 58) * smoothstep(-.09,.32,sun);
                    float sunset = exp(-abs(sun+.014)*24) * (.017 + .73 * pow(1-mu,3));
                    // Night emission and weak skylight survive a solar eclipse.
                    result = (radiance * extinction + haze + rim + float3(.68,.21,.051)*sunset) * lit
                        + city + color * float3(.34,.54,1) * ambient + float3(.001,.002,.005) * darkness;
                }
                return result;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                float3 N = normalize(i.normalWS);
                float3 L = _LightDir.xyz;
                int body = (int)_Pole.w;
                float2 uv = i.uv;
                float mu = saturate(dot(N, V));
                if (body == 5 || body == 6 || body == 2)
                {
                    float speed = .33 * sin(uv.y * 53.2) + .12 * sin(uv.y * 129);
                    uv.x += speed * .012 * sin(.08 * _Time.y + uv.y * 29);
                }
                float3 color = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv).rgb;
                if (body == 16)
                {
                    // The Viking map of Deimos has a printed 180° tick at its edges.
                    // Interpolate just the margin, widening it at the equatorial label.
                    float s = uv.x - round(uv.x);
                    float gap = lerp(.018, .005, smoothstep(.011, .024, abs(uv.y - .5)));
                    float2 dx = ddx(uv);
                    float2 dy = ddy(uv);
                    if (abs(s) < gap)
                    {
                        float3 west = SAMPLE_TEXTURE2D_GRAD(_Albedo, sampler_Albedo,
                            float2(1 - gap, uv.y), dx, dy).rgb;
                        float3 east = SAMPLE_TEXTURE2D_GRAD(_Albedo, sampler_Albedo,
                            float2(gap, uv.y), dx, dy).rgb;
                        color = lerp(west, east, smoothstep(-gap, gap, s));
                    }
                }
                if (body == 0)
                {
                    return half4(solar(uv, mu, color), 1);
                }
                float3 T = normalize(i.tangentWS);
                float3 B = normalize(cross(T,N));
                float3 surface = N;
                float sun = dot(N,L);
                float lit = visibility(i.local, L, _LightDir.w, _BlockA)
                    * visibility(i.local, L, _LightDir.w, _BlockB)
                    * visibility(i.local, L, _LightDir.w, _BlockC)
                    * visibility(i.local, L, _LightDir.w, _BlockD);
                float ambient = _Shape.w;
                if (body == 3)
                {
                    return half4(earth(color,uv,N,T,B,L,V,mu,sun,lit,ambient),1);
                }
                float ringBounce = 0;
                if (body >= 5 && body <= 8)
                {
                    float slope = dot(L,_Pole.xyz);
                    float hit = -dot(i.local, _Pole.xyz) / (slope + .000001);
                    float r = length(i.local + hit * L);
                    float width = fwidth(r);
                    if (hit > 0)
                    {
                        float lod = clamp(log2(max(.001, width*6200)), 1, 7);
                        float opacity = ringDensity(r, body, lod, width);
                        lit *= pow(max(.015,1-saturate(opacity)), .85 / max(.26,abs(slope)));
                    }
                    if (body == 6)
                    {
                        ringBounce = .048 * pow(saturate(1 - abs(dot(N,_Pole.xyz))), 1.4) * saturate(.61 + .52 * sun);
                    }
                }
                float occlusion = (body == 15 || body == 16 || body > 30) ? i.ambientVisibility : 1;
                if (body == 1 || body == 4 || body == 14)
                {
                    float2 registered = uv;
                    registered.x -= (body == 1 ? 2 : body == 4 ? 1 : 0) / 8192.0;
                    surface = rockNormal(registered,N,T,B,L,lit,occlusion);
                }
                float lambert = saturate(dot(surface,L));
                float diffuse = lambert;
                bool rocky = (body == 1 || body == 4 || body > 8) && body != 21;
                if (rocky)
                {
                    float lunar = lambert / (.07 + lambert + mu);
                    diffuse = lerp(lambert, lunar, .51) * smoothstep(-.11, .042, sun);
                }
                else
                {
                    // Rayleigh limb darkening and multiple scattering in the upper cloud decks.
                    float haze = smoothstep(-.13,.1,sun);
                    diffuse = (pow(lambert,.84) * .93 + .047 * haze) * (.50 + .50 * sqrt(mu));
                    float mean = dot(color, float3(.2126,.7152,.0722));
                    color = lerp(mean.xxx,color,1.12);
                }
                float3 direct = color * (1.48 * diffuse) * float3(1.0,.963,.907) * lit;
                float3 amb = color * float3(.54,.70,1) * ambient * occlusion;
                amb += color * float3(1,.85,.67) * ringBounce;
                if (body == 14 && _BlockA.w > 1)
                {
                    // Red light refracted through Earth's atmosphere reaches the lunar umbra.
                    float offset = length(cross(_BlockA.xyz - i.local,L)) / _BlockA.w;
                    float edge = smoothstep(.07,.83,offset);
                    float3 copper = lerp(float3(.31,.056,.011),float3(.67,.22,.063),edge);
                    amb += color * copper * (1 - lit) * smoothstep(-.10,.22,sun);
                }
                float3 air = 0;
                if (_Tint.r > 0)
                {
                    float rim = pow(1 - mu, 3.45);
                    float sunlit = smoothstep(-.19,.43,sun);
                    float scatter = body == 2 || body == 21 ? .75 : .41;
                    air = _Tint.rgb * (rim * scatter + .021) * (.011 + sunlit) * lit;
                    direct *= 1 - rim * .33;
                }
                return half4(direct * lerp(.23, 1, occlusion) + amb + air, 1);
            }
            ENDHLSL
        }
    }
}
