Shader "Landing/Mila Study/Mesh"
{
    Properties
    {
        _Contour("Ink shell", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Back
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Contour;
        CBUFFER_END

        struct Vertex
        {
            float3 position : POSITION;
            half3 normal : NORMAL;
            half4 color : COLOR;
        };

        struct Varyings
        {
            float4 clip : SV_POSITION;
            float3 world : TEXCOORD0;
            half3 normal : TEXCOORD1;
            half fog : TEXCOORD2;
            half3 paint : COLOR;
        };
        ENDHLSL
        Pass
        {
            Name "Painted skin"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Draw
            #pragma fragment Shade
            #include_with_pragmas "StudyLight.hlsl"

            Varyings Draw(Vertex v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.position);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.paint = SRGBToLinear(v.color.rgb);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            half4 Shade(Varyings i) : SV_Target
            {
                return StudyShade(i.world, i.clip, normalize(i.normal), i.paint, 1.h, _Contour, i.fog);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Cast
            #pragma fragment Mask
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            float4 Cast(Vertex v) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(v.position);
                float3 n = TransformObjectToWorldNormal(v.normal);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 light = SafeNormalize(_LightPosition - p);
            #else
                float3 light = _LightDirection;
            #endif
                float3 offset = ApplyShadowBias(p, n, light);
                return ApplyShadowClamping(TransformWorldToHClip(offset));
            }

            half4 Mask() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DrawDepth
            #pragma fragment WriteDepth

            float4 DrawDepth(Vertex v) : SV_POSITION
            {
                return TransformObjectToHClip(v.position);
            }

            float WriteDepth(float4 screen : SV_POSITION) : SV_Target
            {
                return screen.z;
            }
            ENDHLSL
        }
    }
}
