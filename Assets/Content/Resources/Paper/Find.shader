Shader "Landing/Supply"
{
    Properties
    {
        [PerRendererData] _MainTex("Art", 2D) = "white" {}
        _Ink("Outline",Color)=(1,.76,.31,1)
        _Weight("Width",Float)=0
        _Region("Atlas rect",Vector)=(0,0,1,1)
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest+4" "RenderType"="TransparentCutout" "DisableBatching"="True"
            "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Stamp
            #pragma fragment Paint
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Region;
                half4 _Ink;
                float _Weight;
            CBUFFER_END
            struct Varyings
            {
                float4 position:SV_POSITION;
                float2 uv:TEXCOORD0;
            };
            Varyings Stamp(float3 origin:POSITION, float2 uv:TEXCOORD0)
            {
                Varyings o;
                float2 center = (_Region.xy + _Region.zw)*.5;
                o.uv = center + (uv-center)*1.12;
                o.position = TransformObjectToHClip(origin*1.12);
                return o;
            }
            half4 Sample(float2 p)
            {
                half4 color=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p);
                color.a*= all(p>_Region.xy) && all(p<_Region.zw);
                return color;
            }
            half4 Paint(Varyings i):SV_Target
            {
                half4 ink=Sample(i.uv);
                if (ink.a>.38) return half4(ink.rgb,1);
                clip(_Weight-.001);
                half border=0;
                float w=_Weight*(_Region.w-_Region.y);
                [unroll] for(int j=0;j<12;j++)
                {
                    float angle=j*.5235987;
                    border=max(border,Sample(i.uv+float2(cos(angle),sin(angle))*w).a);
                }
                clip(border-.39);
                return half4(_Ink.rgb*1.8,1);
            }
            ENDHLSL
        }
    }
}
