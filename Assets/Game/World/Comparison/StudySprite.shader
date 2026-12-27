Shader "Landing/Mila Study/Directional sprite"
{
    Properties
    {
        _Paint("Albedo and coverage", 2D) = "white" {}
        _Surface("Normal, occlusion and depth", 2D) = "gray" {}
        _LegCentres("Leg centres", Vector) = (0,0,0,0)
        _ArmCentres("Arm centres", Vector) = (0,0,0,0)
        _Span("Vertical span in metres", Float) = 2.10
        _Frame("View sector", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="AlphaTest"
            "RenderType"="TransparentCutout"
            "RenderPipeline"="UniversalPipeline"
            "DisableBatching"="True"
        }
        Cull Off
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Paint);
        SAMPLER(sampler_Paint);
        TEXTURE2D(_Surface);
        SAMPLER(sampler_Surface);
        CBUFFER_START(UnityPerMaterial)
            float4 _Surface_TexelSize;
            float4 _LegCentres;
            float4 _ArmCentres;
            float _Span;
            float _Frame;
        CBUFFER_END

        struct Vertex
        {
            float3 position : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 clip : SV_POSITION;
            float3 world : TEXCOORD0;
            float2 uv : TEXCOORD1;
            nointerpolation float3 across : TEXCOORD2;
            nointerpolation float3 toward : TEXCOORD3;
            float3 plane : TEXCOORD4;
            half fog : TEXCOORD5;
            float3 sourceRay : TEXCOORD6;
            float4 portrait : TEXCOORD7;
        };

        float GetView(float3 ray)
        {
            float3 d = TransformWorldToObjectDir(ray, false);
            float a = atan2(-d.x, d.z) / TWO_PI;
            return floor(frac(a + 1.0 / 128.0) * 64.0);
        }

        Varyings Place(Vertex v, float sector, bool caster)
        {
            Varyings o;
            float s;
            float c;
            sincos(sector * (TWO_PI / 64.0), s, c);
            float3 facing = float3(-s, 0, c);
            float3 right = float3(-c, 0, -s);
            float2 origin = float2(fmod(sector, 8), 7 - floor(sector / 8));
            o.uv = (origin + v.uv) / 8;
            o.portrait = 0;
            if (_Surface_TexelSize.w > _Surface_TexelSize.z * 2.5)
            {
                o.uv.y = (origin.y + v.uv.y * (2. / 3.)) / 8;
                float2 focus = (v.uv - float2(.25, .75)) * float2(2, 4);
                float2 address = float2(focus.x, (2 + focus.y) / 3.);
                o.portrait = float4((origin + address) / 8, focus);
            }
            float mip = max(0, log2(_Surface_TexelSize.z / 1024));
            float depth = SAMPLE_TEXTURE2D_LOD(_Surface, sampler_Surface, o.uv, mip).a;
            bool arm = abs(v.position.z) > 1.5;
            float4 centres = arm ? _ArmCentres : _LegCentres;
            float2 anchor = v.position.z < 0 ? centres.xy : centres.zw;
            float lateral = v.position.x * .5 * _Span + dot(anchor, float2(c, s)) * saturate(abs(v.position.z));
            float3 base = right * lateral + float3(0, (v.position.y - .125) * _Span, 0);
            o.plane = TransformObjectToWorld(base);
            o.toward = TransformObjectToWorldDir(facing, false);
            o.across = TransformObjectToWorldDir(right);
            float relief = (depth - .5) * _Span * .5;
            float3 originWS = TransformObjectToWorld(float3(0, 0, 0));
            float3 sourceEye = originWS + float3(0, 1.53, 0) + o.toward * 3.2;
            o.sourceRay = (sourceEye - o.plane) / 3.2;
            o.world = o.plane + o.sourceRay * relief;
            if (!caster)
            {
                float3 eye = GetCameraPositionWS();
                float distance = max(.16, dot(eye - originWS, o.toward));
                float3 radial = originWS + o.toward * distance;
                radial.y = eye.y;
                float3 eyeRay = (radial - o.plane) / distance;
                float3 change = eyeRay - o.sourceRay;
                float delta = max(.13, length(change));
                float parallax = clamp(.125 / delta, .34, .94);
                float blend = smoothstep(.16, .40, v.position.y);
                if (any(_ArmCentres != 0))
                {
                    parallax = clamp(.175 / delta, .63, .94);
                    blend = smoothstep(.27, .395, v.position.y);
                }
                float weight = lerp(1, parallax, blend);
                float offset = (1 - weight) * relief;
                if (arm)
                {
                    float reach = dot(o.world - originWS, TransformObjectToWorldDir(float3(0, 0, 1)));
                    float palm = dot(anchor * float2(1, 1.24), float2(s, -c));
                    float hand = smoothstep(.305, .422, reach);
                    offset = lerp(offset, .76 * (relief - palm), hand);
                }
                o.world += change * offset;
            }
            o.clip = TransformWorldToHClip(o.world);
            o.fog = ComputeFogFactor(o.clip.z);
            return o;
        }

        Varyings Draw(Vertex v)
        {
            return Place(v, _Frame, false);
        }

        half Detail(Varyings i)
        {
            float2 edge = min(i.portrait.zw, 1 - i.portrait.zw);
            return smoothstep(.015h, .080h, min(edge.x, edge.y));
        }

        half4 ReadPaint(Varyings i)
        {
            half4 color = SAMPLE_TEXTURE2D_BIAS(_Paint, sampler_Paint, i.uv, -.35);
            half detail = Detail(i);
            if (detail > 0)
            {
                half4 face = SAMPLE_TEXTURE2D_BIAS(_Paint, sampler_Paint, i.portrait.xy, -.35);
                color = lerp(color, face, detail);
            }

            clip(color.a - .46h);
            return color;
        }
        ENDHLSL

        Pass
        {
            Name "Directional ink"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Draw
            #pragma fragment Shade
            #include_with_pragmas "StudyLight.hlsl"

            half4 Shade(Varyings i) : SV_Target
            {
                half4 paint = ReadPaint(i);
                float4 data = SAMPLE_TEXTURE2D(_Surface, sampler_Surface, i.uv);
                half detail = Detail(i);
                if (detail > 0)
                {
                    float4 face = SAMPLE_TEXTURE2D(_Surface, sampler_Surface, i.portrait.xy);
                    data = lerp(data, face, detail);
                }
                float2 encoded = 2 * data.rg - 1;
                float r2 = min(1., dot(encoded, encoded));
                float2 xy = encoded * sqrt(2. - r2);
                float3 facing = normalize(i.toward);
                float3 normal = i.across * xy.x + float3(0, xy.y, 0) + facing * (1. - r2);
                float3 world = i.plane + i.sourceRay * ((data.a - .5) * _Span * .5);
                half ao = lerp(.57h, 1.h, data.b);
                half contour = 1.h - smoothstep(.015h, .22h, data.b);
                half edge = saturate((1.h - paint.a) * 1.65h);
                half lines = saturate((.89h - data.b) * 1.65h);
                half weight = saturate(.61h * edge + .46h * lines * lines);
                half3 ink = paint.rgb * (1.h - weight);
                return StudyShade(world + normal * .026, i.clip, SafeNormalize(normal), ink, ao, contour, i.fog);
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

            Varyings Cast(Vertex v)
            {
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 ray = _LightPosition - TransformObjectToWorld(float3(0, 0, 0));
            #else
                float3 ray = _LightDirection;
            #endif
                float sector = 0;

                if (dot(ray.xz, ray.xz) > 1e-6)
                    sector = GetView(ray);

                Varyings o = Place(v, sector, true);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                ray = SafeNormalize(_LightPosition - o.world);
            #endif
                float3 shifted = ApplyShadowBias(o.world, normalize(o.toward), ray);
                o.clip = ApplyShadowClamping(TransformWorldToHClip(shifted));
                return o;
            }

            half4 Mask(Varyings i) : SV_Target
            {
                ReadPaint(i);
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
            #pragma vertex Draw
            #pragma fragment WriteDepth

            float WriteDepth(Varyings i) : SV_Target
            {
                ReadPaint(i);
                return i.clip.z;
            }
            ENDHLSL
        }
    }
}
