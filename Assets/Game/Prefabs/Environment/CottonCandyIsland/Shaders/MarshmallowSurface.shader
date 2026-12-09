Shader "DarkBrine/Marshmallow Surface"
{
    Properties
    {
        _Vanilla ("Vanilla cream", Color) = (1,.94,.90,1)
        _Strawberry ("Strawberry floss", Color) = (1,.72,.82,1)
        _Lavender ("Lavender sugar", Color) = (.84,.79,.98,1)
        _PressedColor ("Compressed strawberry", Color) = (.96,.50,.68,1)
        _PatchScale ("World palette scale", Float) = .035
        _FiberScale ("Fine sugar texture scale", Float) = 10
        _CloudMode ("Distant cloud mode", Float) = 0
        _SurfaceFinish ("Velvet sugar finish", Range(0,1)) = 0
        _OpeningPalette ("Arrival palette", Range(0,1)) = 0
        _RebuiltIsland ("Rebuilt island palette", Range(0,1)) = 0
        _OpeningCream ("Arrival vanilla", Color) = (1,.94,.82,1)
        _MintGateSugar ("Mint Gate sugar", Color) = (.63,.86,.74,1)
        _OpeningCreamPatch ("Arrival patch (world XZ, radii)", Vector) = (-146,1610,20,20)
        _MintGatePatch ("Mint Gate patch (world XZ, radii)", Vector) = (-166,1638,29,29)
        [Toggle] _CocoaShore ("Use baked chocolate shore", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "MarshmallowSurface.hlsl"
        ENDHLSL
        Pass
        {
            Name "FluffyForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CandyVertex
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            float TrailDistance(float2 worldXZ, float2 from, float2 to)
            {
                float2 leg = to - from;
                float progress = saturate(dot(worldXZ - from, leg) / dot(leg, leg));
                return length(worldXZ - from - progress * leg);
            }

            half3 LandscapeDetail(half3 crown, float2 worldXZ, float broad)
            {
                if (all(worldXZ > float2(-225,1540)) && all(worldXZ < float2(-22,1712)))
                {
                    float breakup = CandyNoise(worldXZ * .19);
                    float orchard = 1 - smoothstep(.35, 1.1, length((worldXZ - float2(-102,1642)) / float2(55,49)) + (breakup - .5) * .27);
                    float grove = 1 - smoothstep(.33, 1.1, length((worldXZ - float2(-158,1591)) / float2(48,27)) + (breakup - .5) * .34);
                    half3 moss = lerp(half3(.55,.63,.42), half3(.72,.75,.50), breakup);
                    crown = lerp(crown, moss, max(orchard * .6, grove * .50));

                    float path = TrailDistance(worldXZ, float2(-115.7,1667.3), float2(-105.1,1640));
                    path = min(path, TrailDistance(worldXZ, float2(-105.1,1640), float2(-79.2,1623.3)));
                    float approach = TrailDistance(worldXZ, float2(-148,1610), float2(-143,1632));
                    approach = min(approach, TrailDistance(worldXZ, float2(-143,1632), float2(-127,1650)));
                    approach = min(approach, TrailDistance(worldXZ, float2(-127,1650), float2(-115.7,1667.3)));
                    float worn = 1 - smoothstep(1.0, 4.2, min(path, approach) + (breakup - .5) * 2.0);
                    crown = lerp(crown, lerp(half3(.53,.39,.27), half3(.73,.59,.42), breakup), worn * .64);
                }
                else if (all(worldXZ > float2(23,1890)) && all(worldXZ < float2(183,2030)))
                {
                    float breakup = CandyNoise(worldXZ * .17);
                    float gardens = 1 - smoothstep(.31, 1.07, length((worldXZ - float2(103,1962)) / float2(79,61)) + (breakup - .5) * .38);
                    crown = lerp(crown, lerp(half3(.67,.62,.42),half3(.79,.70,.51),breakup), gardens * .53);
                    float street = TrailDistance(worldXZ,float2(41,1946),float2(76,1946));
                    street = min(street, TrailDistance(worldXZ,float2(76,1946),float2(88,1957)));
                    street = min(street, TrailDistance(worldXZ,float2(88,1957),float2(112,1968)));
                    float worn = 1 - smoothstep(1.2, 5.2, street + (breakup - .5) * 2.4);
                    crown = lerp(crown, half3(.63,.43,.30) * lerp(.9,1.1,broad), worn * .42);
                }
                return crown;
            }

            half4 frag(CandyVaryings i) : SV_Target
            {
                float3 response = CandyResponse(i.restWS);
                float2 p = i.restWS.xz * _PatchScale;
                float broad = CandyNoise(p + float2(CandyNoise(p * .61), CandyNoise(p * .7 + 31)) * 2);
                float swirls = .5 + .5 * sin(p.x * .8 + p.y * .55 + broad * 5);
                half3 albedo = lerp(_Vanilla.rgb, _Strawberry.rgb, smoothstep(.24, .8, broad) * .76);
                albedo = lerp(albedo, _Lavender.rgb, smoothstep(.38, .9, swirls) * .42);
                if (_RebuiltIsland > 0)
                {
                    float2 xz = i.restWS.xz;
                    float pattern = (broad - .5) * .17;
                    float west = 1 - smoothstep(.38,1.16,length((xz-float2(-655,1635))/float2(490,630))+pattern);
                    float east = 1 - smoothstep(.42,1.18,length((xz-float2(390,1560))/float2(525,560))-pattern);
                    float village = 1 - smoothstep(.42,1.18,length((xz-float2(94,1970))/float2(262,248))+pattern);
                    float kiln = 1 - smoothstep(.28,1.14,length((xz-float2(-142,1815))/float2(114,126))-pattern);
                    float coast = 1 - smoothstep(2370,2500,i.restWS.y);
                    half3 crown = lerp(half3(.96,.89,.79),half3(.73,.87,.82),west*.83);
                    crown = lerp(crown,half3(.78,.83,.94),east*.75);
                    crown = lerp(crown,half3(.97,.78,.67),village*.80);
                    crown = lerp(crown,half3(.71,.61,.60),kiln*.73);
                    crown = lerp(crown,half3(.78,.69,.76),coast*.54);
                    crown = LandscapeDetail(crown, xz, broad);
                    albedo = lerp(albedo,crown*lerp(.93,1.08,broad),_RebuiltIsland);
                }
                if (_OpeningPalette > 0)
                {
                    // Broad areas keep their colour from the arrival camera and when seen from the skyboard.
                    float breakup = (broad - .5) * .24;
                    float arrival = 1 - smoothstep(.35,1.15,length((i.restWS.xz - _OpeningCreamPatch.xy) / _OpeningCreamPatch.zw) + breakup);
                    float mint = 1 - smoothstep(.30,1.18,length((i.restWS.xz - _MintGatePatch.xy) / _MintGatePatch.zw) - breakup);
                    albedo = lerp(albedo, _OpeningCream.rgb, arrival * _OpeningPalette);
                    albedo = lerp(albedo, _MintGateSugar.rgb * lerp(.88,1.07,broad), mint * _OpeningPalette * .83);
                }
                // Stable fine fibres and tiny sugar highlights, softened with distance.
                float fibre = CandyNoise(i.restWS.xz * _FiberScale + i.restWS.y * .13);
                float detailFade = 1 - smoothstep(18, 65, distance(GetCameraPositionWS(), i.positionWS));
                if (_SurfaceFinish > 0)
                {
                    // Fade the weave before its world-space fibres become subpixel.
                    float2 grain = (i.restWS.xz + float2(.34,.71) * i.restWS.y) * _FiberScale;
                    float pixelSize = max(length(ddx(grain)), length(ddy(grain)));
                    detailFade *= 1 - smoothstep(.24, 1.12, pixelSize);
                    float2 weave = float2(dot(grain, float2(.84,.54)), dot(grain, float2(-.54,.84)));
                    fibre = lerp(fibre, CandyNoise(weave * float2(.57,1.37)), _SurfaceFinish);
                    float tufts = CandyNoise(weave * .105 + broad * 3);
                    albedo *= 1 + (tufts - .5) * .083 * _SurfaceFinish;
                }
                albedo *= 1 + (fibre - .5) * .065 * detailFade;
                albedo = lerp(albedo, _PressedColor.rgb, saturate(response.y) * .46);
                albedo = lerp(albedo, _Vanilla.rgb * 1.12, saturate(response.z) * .55);
                half wet = 0;
                if (i.cocoa > .002)
                {
                    float breakup = CandyNoise(i.restWS.xz * .72) * .55 + CandyNoise(i.restWS.xz * 2.6) * .45;
                    wet = smoothstep(.08, .7, i.cocoa + (breakup - .5) * .36 * saturate(i.cocoa * 4));
                    half3 cocoa = lerp(half3(.16,.065,.036), half3(.27,.125,.071), breakup);
                    albedo = lerp(albedo, cocoa, wet);
                }
                half3 n = normalize(i.normalWS);
                if (abs(response.x) > .001 || max(response.y, response.z) > .005)
                {
                    float epsilon = .13;
                    float dx = (CandyResponse(i.restWS + float3(epsilon,0,0)).x - response.x) / epsilon;
                    float dz = (CandyResponse(i.restWS + float3(0,0,epsilon)).x - response.x) / epsilon;
                    n = normalize(i.normalWS - float3(dx,0,dz) * smoothstep(.1,.8,i.normalWS.y));
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half wrapped = saturate((dot(n, sun.direction) + .4h) / 1.4h);
                half shadow = lerp(.57h, 1.h, sun.shadowAttenuation);
                half3 ambient = max(SampleSH(n), half3(.22,.19,.26));
                half3 color = albedo * (ambient * .7 + sun.color * wrapped * shadow * .62 + .13);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half rim = pow(1 - saturate(dot(n, view)), 3);
                color += _Vanilla.rgb * rim * .065 * (1-wet);
                color += pow(saturate(fibre), 18) * detailFade * .035 * wrapped * (1-wet);
                color += half3(.29,.16,.081) * pow(saturate(dot(n, SafeNormalize(view + sun.direction))), 24)
                    * wet * .32 * sun.shadowAttenuation;
                if (_SurfaceFinish > 0)
                {
                    half sheen = pow(saturate(dot(n, SafeNormalize(view + sun.direction))), 20) * wrapped;
                    color += _Vanilla.rgb * sheen * .085 * _SurfaceFinish * sun.shadowAttenuation;
                }
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex shadowVertex
            #pragma fragment shadowFragment
            float3 _LightDirection;
            CandyVaryings shadowVertex(CandyAttributes v)
            {
                CandyVaryings o = CandyVertex(v);
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(o.positionWS,o.normalWS,_LightDirection));
                #if UNITY_REVERSED_Z
                    o.positionCS.z = min(o.positionCS.z, UNITY_NEAR_CLIP_VALUE * o.positionCS.w);
                #else
                    o.positionCS.z = max(o.positionCS.z, UNITY_NEAR_CLIP_VALUE * o.positionCS.w);
                #endif
                return o;
            }
            half4 shadowFragment(CandyVaryings i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CandyVertex
            #pragma fragment depthFragment
            half4 depthFragment(CandyVaryings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CandyVertex
            #pragma fragment normalsFragment
            half4 normalsFragment(CandyVaryings i) : SV_Target { return half4(normalize(i.normalWS),0); }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
