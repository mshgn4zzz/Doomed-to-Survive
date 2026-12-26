Shader "Evening/Veil"
{
    Properties
    {
        _Color("Tint", Color) = (0,0,0,0.5)
        _Halo("Halo", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Draw
            #pragma fragment Shade
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Halo;
            CBUFFER_END
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 offsetUV : TEXCOORD0;
            };
            Varyings Draw(float3 vertex:POSITION, float2 uv:TEXCOORD0)
            {
                Varyings o;
                float3 origin = TransformObjectToWorld(float3(0,0,0));
                float3 floorPosition = TransformObjectToWorld(vertex);
                float3 facing = origin + mul((float3x3)UNITY_MATRIX_I_V, vertex * 1.65);
                o.position = TransformWorldToHClip(lerp(floorPosition, facing, _Halo));
                o.offsetUV = (uv - .5) * 2;
                return o;
            }
            half4 Shade(Varyings i):SV_Target
            {
                float r = length(i.offsetUV);
                float soft = pow(saturate(1-r*r), 3);
                float halo = pow(saturate(1-r),4);
                return half4(_Color.rgb, _Color.a * lerp(soft, halo, _Halo));
            }
            ENDHLSL
        }
    }
}
