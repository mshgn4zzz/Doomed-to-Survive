Shader "Landing/Yard enamel"
{
    Properties
    {
        _BaseColor("Paint",Color)=(.92,.93,.92,1)
        _BaseMap("Surface",2D)="white" {}
        _Grid("Grid",Float)=0
        _Course("Band",Float)=0
        _Scale("Scale",Float)=1
        _Trim("Band color",Color)=(.15,.42,.39,1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Plaster"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Base
            #pragma fragment Finish
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Trim;
                float _Grid, _Course, _Scale;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float fog : TEXCOORD2;
            };
            Varyings Base(float3 pos:POSITION, float3 n:NORMAL)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(n);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Finish(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                float2 st = abs(n.y)>.65 ? i.world.xz : float2(abs(n.z)>.66 ? i.world.x:i.world.z, i.world.y);
                half3 worn = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,st*_Scale).rgb;
                float h = i.world.y+0.026*(worn.r-.5);
                float stripe = max(1-step(1.33,h),step(1.37,h)-step(1.402,h)) * _Course;
                half3 paint = lerp(_BaseColor.rgb,_Trim.rgb,stripe);
                half kick = (1-step(.129,h))*_Course;
                paint = lerp(paint,half3(.023,.037,.048),kick*.83);
                paint *= .84 + worn*.46;
                if (_Grid>.01)
                {
                    float2 f = abs(frac(st+.5)-.5);
                    float2 p = max(.001,fwidth(st));
                    half2 gridline = 1-smoothstep(.002,.006+p,f);
                    half mark = max(gridline.x,gridline.y)*saturate(1-max(p.x,p.y)*4);
                    float dark = frac(sin(dot(floor(st),float2(3.146,67.1)))*8233.345);
                    paint *= .96 + dark*.064 - mark*.35;
                    half cross = (1-smoothstep(.016,.052,max(f.x,f.y))) * mark;
                    paint *= (1-cross*.5);
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 ambient = lerp(half3(.37,.34,.39),half3(.51,.58,.71),saturate(n.y*.52+.48));
                half3 light = ambient + sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation*.76;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    #if USE_CLUSTER_LIGHT_LOOP
                        InputData inputData = (InputData)0;
                        inputData.positionWS = i.world;
                        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
                        light += lamp.color * min(2,lamp.distanceAttenuation) *
                            lamp.shadowAttenuation*saturate(dot(n,lamp.direction));
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(paint*light,i.fog),1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            Cull Back
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Depth
            #pragma fragment Mask
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 Depth(float3 pos:POSITION,float3 n:NORMAL):SV_POSITION
            {
                float3 p=TransformObjectToWorld(pos);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 dir=normalize(_LightPosition-p);
                #else
                    float3 dir=_LightDirection;
                #endif
                float3 q=ApplyShadowBias(p,TransformObjectToWorldNormal(n),dir);
                return TransformWorldToHClip(q);
            }
            half4 Mask():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Depth
            #pragma fragment Mask
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Depth(float3 pos:POSITION):SV_POSITION {return TransformObjectToHClip(pos);}
            half4 Mask():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
