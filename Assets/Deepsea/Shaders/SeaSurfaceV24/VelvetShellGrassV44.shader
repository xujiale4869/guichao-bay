Shader "Deepsea/VelvetShellGrassV44"
{
    Properties
    {
        _ShellThickness ("Tuft Reference Height", Range(0.25, 1.2)) = 0.56
        _StrandDensity ("Meadow Clump Scale", Range(4, 18)) = 8.5
        _WindStrength ("Sea Breeze Bend Strength", Range(0, 1.0)) = 0.82
        _WindSpeed ("Sea Breeze Wave Speed", Range(0.2, 4)) = 1.28
        _GrassRootCol ("Grass Mound Viridian Shadow", Color) = (0.118, 0.388, 0.116, 1)
        _GrassMidCol ("Grass Meadow Lush Green", Color) = (0.194, 0.496, 0.125, 1)
        _GrassTipCol ("Grass Sunlit Wave Green", Color) = (0.316, 0.622, 0.148, 1)
        _GoldRootCol ("Sunlit Clearing Root", Color) = (0.136, 0.414, 0.120, 1)
        _GoldMidCol ("Sunlit Clearing Mid", Color) = (0.228, 0.534, 0.136, 1)
        _GoldTipCol ("Sunlit Clearing Tip", Color) = (0.362, 0.658, 0.160, 1)
        _SandGrassCol ("Dune Transition Color", Color) = (0.36, 0.47, 0.22, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" "RenderPipeline"="UniversalPipeline" }
        Cull [_Cull]
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "OptionCHillside.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _ShellThickness;
            float _StrandDensity;
            float _WindStrength;
            float _WindSpeed;
            half4 _GrassRootCol;
            half4 _GrassMidCol;
            half4 _GrassTipCol;
            half4 _GoldRootCol;
            half4 _GoldMidCol;
            half4 _GoldTipCol;
            half4 _SandGrassCol;
        CBUFFER_END

        float4 _CoastAtmosphereV37;
        float4 _CoastMistV37;
        float4 _CoastWalkerV45;

        struct Attributes
        {
            float3 position : POSITION;
            float3 normal : NORMAL;
            float4 tangent : TANGENT;
            float2 shell : TEXCOORD0;
            half4 biome : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            half4 shell : TEXCOORD2;
            half3 surface : TEXCOORD3;
            half4 ribbon : TEXCOORD4;
            #if defined(_MEADOW_SHELLS)
                float2 roots : TEXCOORD5;
            #endif
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        inline float3 StrandNoise(float2 cell)
        {
            float3 hash = frac(cell.xyx * float3(.1031, .1030, .0973));
            hash += dot(hash, hash.yzx + 33.33);
            return frac((hash.xxy + hash.yzz) * hash.zyx);
        }

        float2 FlowValue(float2 p)
        {
            float2 cell = floor(p);
            float2 f = frac(p);
            float2 u = f * f * (3.0 - 2.0 * f);
            float2 a = StrandNoise(cell).xz;
            float2 b = StrandNoise(cell + float2(1.0, 0.0)).xz;
            float2 c = StrandNoise(cell + float2(0.0, 1.0)).xz;
            float2 d = StrandNoise(cell + 1.0).xz;
            return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
        }

        // Puffy 2.8m-5.5m Ghibli tuft mounds with analytic gradient (zero finite-difference hash overhead)
        float EvaluateMoundAndGrad(float2 xz, out float2 grad)
        {
            float u1 = xz.x * 0.68 + 1.35 * cos(xz.y * 0.61 + 1.1);
            float u2 = xz.y * 0.34 - xz.x * 0.29 + 2.3;
            float s1 = sin(u1), c1 = cos(u1);
            float s2 = sin(u2), c2 = cos(u2);
            float raw = 0.50 + 0.29 * s1 + 0.21 * c2;
            float t = saturate((raw - 0.18) * (1.0 / 0.68));
            float dm = 6.0 * t * (1.0 - t) * (1.0 / 0.68);
            float dRawDx = 0.29 * c1 * 0.68 + 0.21 * s2 * 0.29;
            float dRawDz = -0.29 * c1 * (1.35 * 0.61 * sin(xz.y * 0.61 + 1.1)) - 0.21 * s2 * 0.34;
            grad = float2(dRawDx, dRawDz) * dm;
            return t * t * (3.0 - 2.0 * t);
        }

        #if defined(_MEADOW_SHELLS)
        Varyings Vert(Attributes input)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            Varyings output;
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            float3 root = TransformObjectToWorld(input.position);
            float3 normal = normalize(TransformObjectToWorldNormal(input.normal));
            float height = input.shell.x;
            float coverage = input.biome.r;
            float feather = input.tangent.y;
            float growth = input.shell.y;
            float phase = root.x * .13 + cos(root.z * .16) * 1.44;
            float mound = .5 + .5 * sin(phase);
            float taper = smoothstep(.025, .32, coverage) * growth;
            float rise = lerp(.012, .054, smoothstep(.06, .52, coverage)) * feather;
            float3 pos = root + normal * rise;
            if (height > 0)
            {
                // The colors stay anchored to the roots. Only the upper shells bend.
                float t = _Time.y * _WindSpeed;
                float a = root.x * .13 + root.z * .09 - t * .54;
                float b = root.z * .18 - root.x * .06 + t * .39;
                float2 curl = float2(.47 + .38 * cos(a) + .15 * sin(b),
                                     .31 + .36 * sin(a) - .22 * cos(b));
                float bend = taper * height * height;
                pos.y += height * _ShellThickness * taper * lerp(.86, 1.12, mound);
                pos.xz += curl * (_WindStrength * .46 * bend);
                float2 walker = root.xz - _CoastWalkerV45.xz;
                float push = (1 - smoothstep(.15, 1.45, length(walker))) * _CoastWalkerV45.w;
                pos.xz += walker * (push * .20 * bend);
                pos.y -= push * .19 * bend;
            }
            output.positionCS = TransformWorldToHClip(pos);
            output.positionWS = pos;
            output.normalWS = normal;
            output.shell = half4(height, coverage, input.biome.g, input.biome.b);
            output.surface = half3(mound, feather, 0);
            output.ribbon = 0;
            output.roots = root.xz;
            return output;
        }

        half4 Frag(Varyings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            half height = input.shell.x;
            half coverage = input.shell.y;
            half forest = input.shell.w;
            half variation = input.surface.x;
            #if !defined(_GRASS_BASE_ONLY)
                [branch] if (height > 0)
                {
                    float2 coords = input.roots * (_StrandDensity * .66);
                    float2 center = floor(coords);
                    float3 hash = StrandNoise(center);
                    float2 offset = frac(coords) - lerp(.31, .69, hash.xy);
                    half top = lerp(.44h, 1.16h, (half)hash.z) *
                        smoothstep(.029h, .38h, coverage) * lerp(.25h, 1, input.surface.y);
                    half radius = lerp(.70h, .30h, height) * lerp(.59h, 1, input.surface.y);
                    clip(min(top - height, radius * radius - dot(offset, offset)));
                    variation = lerp(variation, (half)hash.z, .48h);
                }
            #endif
            // Linear RGB values from the three sRGB swatches 275330, 568746 and 7BB046.
            const half3 root = half3(.02029, .08650, .02956);
            const half3 mid  = half3(.09306, .24228, .06125);
            const half3 tip  = half3(.19807, .43415, .06125);
            Light sun = GetMainLight();
            half slopeLight = saturate(dot(normalize(input.normalWS), sun.direction) * .57h + .40h);
            half tone = saturate(.43h + .30h * slopeLight + .13h * (variation - .5h)
                + .18h * height - .25h * forest);
            half3 color = lerp(root, mid, smoothstep(.19h, .63h, tone));
            color = lerp(color, tip, smoothstep(.58h, .96h, tone));
            half petal = smoothstep(.38h, .88h, input.shell.z) * smoothstep(.44h, .92h, height);
            petal *= smoothstep(.58h, .85h, variation);
            color = lerp(color, lerp(half3(.45079,.25818,.05951),half3(.72306,.46778,.08650),variation),petal);
            color *= half3(.60,.64,.63) + min(sun.color,1.20h) * .33h;
            float depth = TransformWorldToView(_CoastAtmosphereV37.xyz).z - TransformWorldToView(input.positionWS).z;
            half fog = smoothstep(26.0, 90.0, depth) * _CoastMistV37.a * .58 * step(.01, _CoastAtmosphereV37.w);
            return half4(lerp(color, _CoastMistV37.rgb, fog), 1);
        }
        #else
        Varyings Vert(Attributes input)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            Varyings output;
            UNITY_TRANSFER_INSTANCE_ID(input, output);

            float3 rootWS = TransformObjectToWorld(input.position);
            float3 terrainN = normalize(TransformObjectToWorldNormal(input.normal));
            float2 rootXZ = rootWS.xz;
            float segH = input.shell.x;
            float ribbonU = input.shell.y;
            float coverage = input.biome.r;

            [branch] if (coverage > 0.0 && coverage < 0.52)
            {
                float shoreWave = 0.58 * sin(rootXZ.x * 0.62 + 1.35 * cos(rootXZ.y * 0.54)) +
                                  0.42 * cos(rootXZ.y * 0.95 - rootXZ.x * 0.48);
                coverage = saturate(coverage + 0.09 * shoreWave * smoothstep(0.02, 0.12, coverage) *
                                    (1.0 - smoothstep(0.14, 0.52, coverage)));
            }

            // Meadow contours and pigment stay attached to the terrain.
            const float2 leanDirection = float2(-0.8216, 0.5701);
            float2 tuftField = FlowValue(rootXZ * 0.29);
            float2 moundDeriv;
            float mound = EvaluateMoundAndGrad(rootXZ, moundDeriv);
            float3 cushionN = normalize(terrainN - float3(moundDeriv.x, 0.0, moundDeriv.y) * 0.29);
            float detailFade;
            float geomFade;
            if (unity_OrthoParams.w > 0.5)
            {
                detailFade = 1.0 - smoothstep(26.0, 46.0, unity_OrthoParams.y);
                geomFade = 1.0 - smoothstep(32.0, 50.0, unity_OrthoParams.y);
            }
            else
            {
                float effDist = length(_WorldSpaceCameraPos - rootWS) / max(1.0, abs(unity_CameraProjection._m11) * 0.48);
                detailFade = 1.0 - smoothstep(24.0, 44.0, effDist);
                geomFade = 1.0 - smoothstep(30.0, 58.0, effDist);
            }

            float strokeAlong = dot(rootXZ, leanDirection);
            float strokeAcross = dot(rootXZ, float2(-leanDirection.y, leanDirection.x));
            half gouacheBrush = (half)sin(strokeAcross * 2.65 + strokeAlong * 0.74 + tuftField.y * 1.3);

            // Ground-fitted velvet cushion base (segH == 0)
            [branch] if (segH <= 0.0005)
            {
                float interiorMask = smoothstep(0.18, 0.50, coverage);
                float moundLift = mound * 0.043 * interiorMask;
                float normalLift = lerp(-0.008, 0.096, interiorMask) + moundLift;
                float3 basePos = rootWS + terrainN * normalLift;
                output.positionWS = basePos;
                output.positionCS = TransformWorldToHClip(basePos);
                output.normalWS = cushionN;
                output.shell = half4(0.0, coverage, input.biome.g, input.biome.b);
                output.surface = half3(mound, tuftField.y, detailFade);
                output.ribbon = half4(0.0, 1.0, gouacheBrush, 0.0);
                return output;
            }

            // Wide overlapping Ghibli tuft cushion ribbon (zero hair needles!)
            float h = saturate(segH);
            float yaw = input.tangent.x;
            float sideOffset = input.tangent.y;
            float rawLen = input.tangent.z;
            float seed = input.tangent.w;

            float edgeTaper = smoothstep(0.06, 0.40, coverage);
            float bladeLen = rawLen * edgeTaper * geomFade * lerp(0.87, 1.21, mound);
            float leanAngle = (tuftField.x - 0.5) * 0.92 + sin(yaw) * 0.23;
            float2 bendDir = normalize(leanDirection + float2(-leanDirection.y, leanDirection.x) * leanAngle);
            float totalAngle = lerp(0.61, 0.89, seed);

            [branch] if (_CoastWalkerV45.w > 0.5)
            {
                float2 away = rootXZ - _CoastWalkerV45.xz;
                float distSq = dot(away, away);
                if (distSq < 1.45 * 1.45)
                {
                    float push = 1.0 - sqrt(distSq) / 1.45;
                    push = push * push;
                    bendDir = normalize(lerp(bendDir, normalize(away + float2(0.001, 0.001)), push * 0.88));
                    totalAngle = lerp(totalAngle, 1.24, push);
                }
            }


            float curveH = pow(h, 1.15);
            float theta = totalAngle * curveH;
            float upDist = bladeLen * (sin(theta) / totalAngle);
            float fwdDist = bladeLen * ((1.0 - cos(theta)) / totalAngle);

            float3 flatFwd = float3(bendDir.x, 0.0, bendDir.y);
            float3 slopeFwd = flatFwd - terrainN * dot(terrainN, flatFwd);
            float slopeLenSq = dot(slopeFwd, slopeFwd);
            slopeFwd = slopeLenSq > 0.0001 ? slopeFwd * rsqrt(slopeLenSq) : flatFwd;

            float3 sideAxis = normalize(cross(terrainN, slopeFwd));
            float3 toCam = GetWorldSpaceNormalizeViewDir(rootWS);
            float3 camRight = normalize(cross(float3(0.0, 1.0, 0.0), toCam) + float3(0.0001, 0.0, 0.0));
            float alignSign = dot(sideAxis, camRight) >= 0.0 ? 1.0 : -1.0;
            float3 ribbonSide = normalize(lerp(sideAxis, camRight * alignSign, 0.58));

            // Gentle dome arch across ribbonU so each wide tuft wraps softly over the mound
            float domeDrop = -0.025 * (ribbonU * ribbonU) * edgeTaper * geomFade;
            float widthScale = edgeTaper * geomFade;
            float baseClearance = (0.055 + mound * 0.035) * smoothstep(0.14, 0.42, coverage);
            float3 posWS = rootWS + terrainN * (baseClearance + upDist + domeDrop) + slopeFwd * fwdDist + ribbonSide * (sideOffset * widthScale);

            // Only nearby tuft tips bend in the breeze. Each tuft has its own phase.
            float tipMotion = detailFade * detailFade * h * h;
            float flutter = sin(_Time.y * (_WindSpeed * 1.10) + dot(rootXZ, float2(0.77, 1.21)) + seed * 6.283185);
            posWS += sideAxis * (flutter * min(bladeLen * 0.046, 0.022) * _WindStrength * tipMotion);

            output.positionWS = posWS;
            output.positionCS = TransformWorldToHClip(posWS);
            output.normalWS = cushionN;
            output.shell = half4(h, coverage, input.biome.g, input.biome.b);
            output.surface = half3(mound, tuftField.y, detailFade);
            output.ribbon = half4(ribbonU, 0.0, gouacheBrush, 0.0);
            return output;
        }

        half4 Frag(Varyings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);

            half height = input.shell.x;
            half coverage = input.shell.y;
            half clearingWarmth = input.shell.z;
            half forest = input.shell.w;
            half mound = input.surface.x;
            half patchTone = input.surface.y;
            half detailFade = input.surface.z;
            half ribbonU = input.ribbon.x;
            half isBase = input.ribbon.y;
            half gouacheBrush = input.ribbon.z;

            // Each tuft keeps a stable silhouette as the tips bend.
            #if !defined(_GRASS_BASE_ONLY)
            if (isBase < 0.5h)
            {
                half absU = abs(ribbonU);
                half shoulder = 1.0h - smoothstep(0.58h, 1.0h, absU) * 0.74h;
                half phase = patchTone * 12.566h;
                half t1 = sin(ribbonU * 10.5h + phase);
                half t2 = sin(ribbonU * 18.5h - phase * 1.31h);
                half t3 = cos(ribbonU * 6.2h + phase * 0.67h);
                half teeth = saturate(0.54h + 0.25h * t1 + 0.14h * t2 + 0.08h * t3);
                half featheryCrown = (0.48h + 0.50h * teeth) * shoulder;
                half smoothCrown = 0.88h * shoulder;
                half crown = lerp(smoothCrown, featheryCrown, detailFade);
                clip(crown - height);
            }
            #endif


            half covSmooth = smoothstep(0.14h, 0.56h, coverage);
            half macroTone = saturate(0.50h + mound * 0.25h + gouacheBrush * 0.083h * covSmooth);

            // The fixed height gradient distinguishes tuft tips from the turf.
            half tuftTipLift = isBase < 0.5h
                ? (smoothstep(0.16h, 0.88h, height) - 0.26h) * 0.19h * detailFade
                : 0.0h;
            half effectiveH = saturate(macroTone + tuftTipLift);

            half3 rootCol = lerp(_GrassRootCol.rgb, _GoldRootCol.rgb, clearingWarmth * 0.38h);
            half3 midCol = lerp(_GrassMidCol.rgb, _GoldMidCol.rgb, clearingWarmth * 0.38h);
            half3 tipCol = lerp(_GrassTipCol.rgb, _GoldTipCol.rgb, clearingWarmth * 0.42h);

            half3 green = lerp(rootCol, midCol, smoothstep(0.10h, 0.56h, effectiveH));
            green = lerp(green, tipCol, smoothstep(0.46h, 0.95h, effectiveH));
            green *= lerp(half3(0.96h, 0.99h, 1.02h), half3(1.04h, 1.02h, 0.95h), patchTone);


            // Organic shoreline dune-grass & warm sand transition
            half sandMix = 1.0h - smoothstep(0.05h, 0.34h, coverage);
            half3 duneCol = lerp(_SandGrassCol.rgb, half3(0.56h, 0.49h, 0.34h), sandMix * 0.67h);
            half3 albedo = lerp(green, duneCol * lerp(0.92h, 1.04h, effectiveH), sandMix * 0.84h);

            Light sun = GetMainLight();
            half3 normal = normalize(input.normalWS);


            half ndotl = saturate(dot(normal, sun.direction) * 0.38h + 0.62h);
            half3 sunTint = lerp(half3(1.0h, 0.97h, 0.89h), min(sun.color, 1.36h), 0.52h);
            half3 skyAmbient = half3(0.35h, 0.46h, 0.42h);
            half3 light = skyAmbient + sunTint * (ndotl * 0.60h);

            // Gentle volumetric mound & canopy shading (zero muddy dark blobs under trees or on west back-slopes!)
            half moundAO = lerp(0.90h, 1.04h, effectiveH);
            half canopyShade = lerp(1.0h, 0.91h, forest);
            half3 canopyTint = lerp(half3(1.0h, 1.0h, 1.0h), half3(0.90h, 0.98h, 1.02h), forest * 0.42h);

            half3 color = albedo * half3(1.04h, 0.91h, 1.05h) * canopyTint * light * (moundAO * canopyShade);

            half4 pigments = OptionCHillsideSample(input.positionWS.xz);
            [branch] if (pigments.a > .001h)
            {
                half3 painted = OptionCHillsideGrass(pigments, normal, input.positionWS.xz,
                    (1 - isBase) * height, sun);
                color = lerp(color, painted, pigments.a * smoothstep(.10h,.50h,coverage));
            }
            float depth = TransformWorldToView(_CoastAtmosphereV37.xyz).z - TransformWorldToView(input.positionWS).z;
            half fog = smoothstep(26.0, 90.0, depth) * _CoastMistV37.a * 0.58 * step(0.01, _CoastAtmosphereV37.w);
            return half4(lerp(color, _CoastMistV37.rgb, fog), 1.0);
        }
        #endif
        ENDHLSL

        Pass
        {
            Name "VelvetShellForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ _MEADOW_SHELLS
            #pragma shader_feature_local_fragment _ _GRASS_BASE_ONLY
            ENDHLSL
        }
    }
    FallBack Off
}
