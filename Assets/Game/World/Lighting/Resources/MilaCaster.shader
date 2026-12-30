Shader "Hidden/Landing/Mila Caster"
{
    Properties
    {
        [PerRendererData] _MilaStride("Step", Vector) = (0,0,0,0)
        [PerRendererData] _MilaStance("Brace", Vector) = (0,0,0,0)
        [PerRendererData] _MilaPulse("Hit response", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull Front
            ColorMask 0
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Cast
            #pragma fragment Mask
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "../MilaStride.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _MilaStride, _MilaStance, _MilaPulse;
            CBUFFER_END
            float3 _LightDirection;
            float3 _LightPosition;

            float4 Cast(float3 vertex : POSITION) : SV_POSITION
            {
                UNITY_BRANCH if (_MilaStride.y > .5)
                    vertex += StrideOffset(vertex, _MilaStride, float2(0,-1), float2(1,0), true);
                UNITY_BRANCH if (_MilaStance.w > 0)
                    vertex += StanceOffset(vertex.xy, _MilaStance, float2(0,-1));
                vertex.xy += FlinchOffset(vertex.y, _MilaPulse);
                float3 p = TransformObjectToWorld(vertex);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 light = SafeNormalize(_LightPosition - p);
                #else
                    float3 light = _LightDirection;
                #endif
                float3 shifted = ApplyShadowBias(p, light, light);
                return ApplyShadowClamping(TransformWorldToHClip(shifted));
            }

            half4 Mask() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
