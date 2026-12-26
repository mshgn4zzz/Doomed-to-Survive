Shader "Evening/Vespers"
{
    Properties
    {
        _MainTex("Horizon",2D) = "white" {}
        _Azimuth("Bearing",Float) = 18
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Sky
            #pragma fragment Sunset
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float _Azimuth;
            struct Varyings { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
            Varyings Sky(float4 position:POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(position.xyz);
                o.ray = position.xyz;
                return o;
            }
            half4 Sunset(Varyings i):SV_Target
            {
                float3 d = normalize(i.ray);
                float angle = atan2(d.x, d.z + 1e-7) - radians(_Azimuth);
                angle = atan2(sin(angle),cos(angle));
                float2 uv = float2(.5 + angle / 2.48, .337 + asin(d.y) / 1.24 + pow(max(0, asin(d.y) - .11), 1.45) * 2.95);
                uv.x = 1 - abs(frac(uv.x * .5) * 2 - 1);
                float fade = smoothstep(.68,1.02,uv.y);
                uv.y = clamp(uv.y,.002,.998);
                float edge = .5 * smoothstep(2.49, PI, abs(angle));
                float2 dx = ddx(uv);
                float2 dy = ddy(uv);
                dx.x = clamp(dx.x, -.017, .017);
                dy.x = clamp(dy.x, -.017, .017);
                half3 c = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, dx, dy).rgb;
                float2 mirror = float2(1 - uv.x, uv.y);
                half3 back = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, mirror, dx, dy).rgb;
                c = lerp(c, back, edge);
                c = lerp(c, half3(.012,.025,.089), fade);
                float radius = length(float2(angle,asin(d.y) - .088));
                c *= 1.22 + .59 * exp(-radius*7) + 2.5 * (1-smoothstep(.014,.019,radius));
                c *= lerp(half3(.81,.8,1.04),half3(1,.93,1),smoothstep(.15,.55,uv.y));
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
