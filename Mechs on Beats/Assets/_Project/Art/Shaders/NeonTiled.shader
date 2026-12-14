// Neon Rhythm Brawl level-geometry shader (URP, hand-written HLSL).
// Box-mapped world-space texturing: each face picks its UVs from the world axes it faces (front/back: XY,
// sides: ZY, top/bottom: XZ), so one material tiles at a fixed size (_TileSize metres per texture repeat) on any
// block, however it's scaled; no per-object materials or UV edits. Lit by the main light (wrapped Lambert,
// shadows), the street lamps and other point lights (URP additional lights, Forward and Forward+), and SH ambient.
// The texture's bright, saturated pixels (the panel's neon lights) glow: _GlowStrength x their colour, pulsed on the
// beat by the global _NeonBeatPulse (set by FX/BeatPulse).
Shader "NeonRhythmBrawl/NeonTiled"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _TileSize ("Metres per Tile", Float) = 4
        _Wrap ("Light Wrap", Range(0, 1)) = 0.4
        _GlowStrength ("Neon Glow", Range(0, 8)) = 2
        _GlowThreshold ("Glow Saturation Threshold", Range(0, 1)) = 0.45
        _Pulse ("Beat Pulse Amount", Range(0, 2)) = 0.4
        [HDR] _EmissionColor ("Emission (HitFlash)", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _TileSize;
            half _Wrap;
            half _GlowStrength;
            half _GlowThreshold;
            half _Pulse;
            half4 _EmissionColor;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        half _NeonBeatPulse;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            float2 BoxUV(float3 p, float3 n)
            {
                float3 a = abs(n);
                // Front/back faces read left-to-right as seen from the camera; sides run along Z.
                float2 uv = a.z >= a.x && a.z >= a.y ? p.xy : (a.x >= a.y ? p.zy : p.xz);
                return uv / max(_TileSize, 0.01) * _BaseMap_ST.xy + _BaseMap_ST.zw;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, BoxUV(i.positionWS, n)).rgb * _BaseColor.rgb;

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl = saturate((dot(n, light.direction) + _Wrap) / (1 + _Wrap));
                half3 lighting = light.color * ndl * light.shadowAttenuation + SampleSH(n);

            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light extra = GetAdditionalLight(lightIndex, i.positionWS);
                    half extraNdl = saturate((dot(n, extra.direction) + _Wrap) / (1 + _Wrap));
                    lighting += extra.color * extra.distanceAttenuation * extraNdl;
                LIGHT_LOOP_END
            #endif

                // Neon bits of the texture: saturated and bright pixels glow regardless of lighting.
                half maxC = max(albedo.r, max(albedo.g, albedo.b));
                half minC = min(albedo.r, min(albedo.g, albedo.b));
                half saturation = maxC > 0.001 ? (maxC - minC) / maxC : 0;
                half glowMask = smoothstep(_GlowThreshold, 1, saturation) * smoothstep(0.25, 0.6, maxC);
                half beat = 1 + _Pulse * _NeonBeatPulse;
                half3 glow = albedo * glowMask * _GlowStrength * beat;

                half3 color = albedo * lighting + glow + _EmissionColor.rgb;
                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 ShadowVert(Attributes v) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - positionWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }

    FallBack Off
}
