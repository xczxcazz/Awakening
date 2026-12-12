// Mirror glass for the Mirror Chamber. Samples a reflection texture rendered by MirrorReflection
// (Presentation) at this pixel's screen position. The reflection camera renders the real room from the
// mirrored viewpoint without a handedness flip, so its image is mirrored left-right; flipping U here
// turns it into the true reflection. One texture fetch, no lighting: cheap on the Integrated GPU tier.
// If the reflection shows upside down on a platform, tick Flip Y on M_Mirror.
Shader "Awakening/MirrorSurface"
{
    Properties
    {
        _BaseColor("Glass Tint", Color) = (0.62, 0.62, 0.75, 1)
        _Glow("Glow", Color) = (0, 0, 0, 0)
        [NoScaleOffset] _ReflectionTex("Reflection (set at runtime)", 2D) = "black" {}
        [Toggle] _FlipY("Flip Y", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "MirrorUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ReflectionTex);
            SAMPLER(sampler_ReflectionTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Glow;
                float _FlipY;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.screenPos.xy / i.screenPos.w;
                uv.x = 1.0 - uv.x;
                uv.y = lerp(uv.y, 1.0 - uv.y, _FlipY);
                half3 c = SAMPLE_TEXTURE2D(_ReflectionTex, sampler_ReflectionTex, uv).rgb * _BaseColor.rgb + _Glow.rgb;
                c = MixFog(c, i.fogFactor);
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
