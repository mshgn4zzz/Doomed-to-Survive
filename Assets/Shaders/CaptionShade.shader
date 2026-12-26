Shader "Landing/Caption falloff"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest [unity_GUIZTestMode]
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Draw
            #pragma fragment Shade
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                half alpha : TEXCOORD1;
            };

            Varyings Draw(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(position);
                o.uv = uv;
                o.alpha = color.a;
                return o;
            }

            half4 Shade(Varyings i) : SV_Target
            {
                float center = 1 - smoothstep(.21,.5,abs(i.uv.x - .5));
                float backing = 1 - smoothstep(.163,.969,i.uv.y);
                return half4(.008,.009,.021, i.alpha * center * backing);
            }
            ENDHLSL
        }
    }
}
