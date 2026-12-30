Shader "Hidden/Landing/Mila Caster"
{
    Properties
    {
        [PerRendererData] _MilaStride("Step", Vector) = (0,0,0,0)
        [PerRendererData] _MilaStance("Brace", Vector) = (0,0,0,0)
        [PerRendererData] _Footing("Planted stance", Vector) = (0,0,0,0)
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
                float4 _MilaStride, _MilaStance, _MilaPulse, _Footing;
            CBUFFER_END
            float3 _LightDirection;
            float3 _LightPosition;

            float3 StepUnderWeapon(float3 position, float4 stride)
            {
                float leg = 1 - smoothstep(.081, .454, position.y);
                float support = (2 * smoothstep(-.042, .042, position.x) - 1) * (stride.x < 2 ? 1 : -1);
                bool reach = fmod(floor(stride.x), 2) < .5;
                float lift = reach ? 0 : .041 * saturate(-support);
                if (stride.w < 0)
                    return leg * float3(position.x * (reach ? .12 : -.57), lift, 0);
                float slide = reach ? -.193 * support : -.049 * support;
                return leg * float3(-.57 * position.x, lift, slide);
            }

            float4 Cast(float3 vertex : POSITION) : SV_POSITION
            {
                UNITY_BRANCH if (_Footing.z > 0)
                {
                    float axis = .5 * (_Footing.x + _Footing.y);
                    float leg = 1 - smoothstep(.124, .433, vertex.y);
                    float side = smoothstep(axis - .021, axis + .021, vertex.x);
                    float source = lerp(_Footing.x, _Footing.y, side);
                    vertex.xz += leg * float2((side * 2 - 1) * _Footing.z - source, _Footing.w);
                }
                UNITY_BRANCH if (_MilaStride.y > .5)
                {
                    if (_MilaStance.w > 0) vertex += StepUnderWeapon(vertex, _MilaStride);
                    vertex += StrideOffset(vertex, _MilaStride, float2(0,-1), float2(1,0), true);
                }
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
