// Additive particle shader for hit VFX (hand-written, URP). Meant for the white-on-black "additive/" sprites:
// texture × particle colour × intensity, blended One One, so black is invisible and colour comes from the
// particle system. Intensity > 1 pushes it into HDR so Bloom makes it glow.
Shader "NeonRhythmBrawl/NeonAdditive"
{
    Properties
    {
        _MainTex ("Texture (white on black)", 2D) = "white" {}
        _Intensity ("Intensity", Range(0, 8)) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                // Works for both white-on-black and white-with-alpha sprites; particle alpha fades it out.
                half3 c = tex.rgb * tex.a * i.color.rgb * i.color.a * _Intensity;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
