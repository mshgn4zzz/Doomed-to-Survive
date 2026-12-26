Shader "Landing/Etching"
{
    Properties
    {
        _Outline("Selected", Color) = (.97,.75,.22,1)
        _Weight("Width", Float) = .00135
        _Exposure("Exposure", Float) = 1
        _IsHand("Foreground", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Outline;
            float _Weight;
            float _Exposure;
            float _IsHand;
        CBUFFER_END
        struct Props
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            half4 color : COLOR;
        };
        struct Paint
        {
            float4 screen : SV_POSITION;
            float3 world : TEXCOORD0;
            float3 normal : TEXCOORD1;
            half4 tint : COLOR;
        };
        Paint Stamp(Props v)
        {
            Paint o;
            o.world = TransformObjectToWorld(v.position.xyz);
            o.screen = TransformWorldToHClip(o.world);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.tint = half4(SRGBToLinear(v.color.rgb), v.color.a);
            return o;
        }
        Paint Outline(Props v)
        {
            v.position.xyz += v.normal * _Weight;
            Paint o = Stamp(v);
            o.screen.z -= o.screen.w * .000023;
            return o;
        }
        half4 Edge(Paint i) : SV_Target
        {
            return _Outline;
        }
        half4 Shade(Paint i) : SV_Target
        {
            float3 n = normalize(i.normal);
            float3 v = normalize(GetCameraPositionWS() - i.world);
            Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
            float3 l = normalize(lerp(sun.direction, float3(-.37,.79,-.49), _IsHand));
            half lit = saturate(dot(n,l)*.5+.5) * lerp(.35+.65*sun.shadowAttenuation,1,_IsHand);
            half3 key = lerp(sun.color,half3(1,.86,.75),_IsHand);
            half tone = .18 + .4*smoothstep(.35,.47,lit) + .58*smoothstep(.73,.85,lit);
            half3 ink = i.tint.rgb * (half3(.33,.395,.5) + key*tone);
            float3 h=normalize(l+v);
            half spec = pow(saturate(dot(n,h)), 34);
            half rim = pow(saturate(1-dot(n,v)), 3.5);
            half stripe = smoothstep(.5,.8,saturate(dot(n,normalize(float3(.45,.19,.77)))));
            half brush = frac(sin(dot(floor(i.screen.xy/2),float2(12.99,76.11))) * 4321.346);
            ink += i.tint.a * (spec*.58 + rim*.135 + stripe*.093) * half3(.88,.9,1);
            ink *= 1 + .079*(brush-.5);
            return half4(ink*_Exposure,1);
        }
        ENDHLSL
        Pass
        {
            Name "Print"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Stamp
            #pragma fragment Shade
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            ENDHLSL
        }
        Pass
        {
            Name "Keyline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Outline
            #pragma fragment Edge
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull Back
            HLSLPROGRAM
            #pragma vertex Stamp
            #pragma fragment Edge
            ENDHLSL
        }
    }
}
