Shader "Hidden/Landing/Mila Caster"
{
    Properties
    {
        [PerRendererData] _HandsFree("Exchange arms", Vector) = (0,0,0,0)
        [PerRendererData] _MilaStride("Step", Vector) = (0,0,0,0)
        [PerRendererData] _GaitPace("Step intensity and run", Vector) = (1,0,0,0)
        [PerRendererData] _GaitRoot("Stride centre", Vector) = (0,0,0,1)
        [PerRendererData] _LeftAnkle("Left ankle", Vector) = (0,0,0,0)
        [PerRendererData] _RightAnkle("Right ankle", Vector) = (0,0,0,0)
        [PerRendererData] _LeftKnee("Left knee", Vector) = (0,0,0,0)
        [PerRendererData] _RightKnee("Right knee", Vector) = (0,0,0,0)
        [PerRendererData] _MilaCollar("Portrait registration", Vector) = (0,0,0,0)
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
                float4 _GaitRoot, _GaitPace, _LeftAnkle, _RightAnkle, _LeftKnee, _RightKnee;
                float4 _MilaCollar;
                float4 _MilaStride, _MilaStance, _MilaPulse, _Footing;
                float4 _HandsFree;
            CBUFFER_END
            float3 _LightDirection;
            float3 _LightPosition;

            float3 GaitShadow(float3 local, float2 joint)
            {
                float3 source;
                float3 end;
                float4 foot = joint.x > 0 ? _LeftAnkle : _RightAnkle;
                float3 knee = joint.x > 0 ? _LeftKnee.xyz : _RightKnee.xyz;
                if (abs(joint.x) < 1.5)
                {
                    source = _GaitRoot.xyz + float3(sign(joint.x) * .054, 0, 0);
                    end = knee;
                }
                else if (abs(joint.x) < 2.5)
                {
                    source = knee;
                    end = foot.xyz;
                }
                else
                {
                    float sine, cosine;
                    sincos(foot.w, sine, cosine);
                    source = foot.xyz - float3(0, .036 * cosine, .036 * sine);
                    end = foot.xyz + float3(0, -.048 * cosine - .079 * sine,
                        -.048 * sine + .079 * cosine);
                }
                source.z *= -1;
                end.z *= -1;
                float3 along = SafeNormalize(end - source);
                float3 normal = SafeNormalize(cross(float3(1,0,0), along));
                float3 side = cross(along, normal);
                float3 vertex = lerp(source, end, joint.y) + side * local.x + along * local.y + normal * local.z;
                return vertex * _GaitRoot.w;
            }

            float3 MoveBody(float3 p)
            {
                bool low = _MilaStride.y > 2.5;
                float sprint = _GaitPace.y * _GaitPace.x;
                float belt = .439;
                float scale = .983;
                float3 q = float3(p.x, max(0, p.y - belt), p.z) * scale;
                if (p.y < belt)
                    q.xz *= smoothstep(belt - .033, belt, p.y);
                q.y -= .044;
                float transfer = smoothstep(.015, .35, q.y);
                if (low)
                    q.y -= .023 * transfer;
                else
                    q.y -= .042 * transfer * sprint;
                return (q + _GaitRoot.xyz * float3(1,1,-1)) * _GaitRoot.w;
            }

            float4 Cast(float3 vertex : POSITION, float2 joint : TEXCOORD0) : SV_POSITION
            {
                UNITY_BRANCH if (joint.x != 0)
                {
                    if (_MilaStride.y < .5)
                        return float4(0, 0, 0, 1);
                    vertex = GaitShadow(vertex, joint);
                }
                else
                {
                    vertex = PortraitPoint(vertex, _MilaCollar);
                    UNITY_BRANCH if (max(_HandsFree.x, _HandsFree.y) > .5)
                    {
                        float mask = smoothstep(.389,.48,vertex.y) * (1-smoothstep(.606,.646,vertex.y));
                        float width = .104 - .037 * smoothstep(.45,.56,vertex.y);
                        float side = lerp(_HandsFree.x, _HandsFree.y, step(0, vertex.x));
                        vertex.x = lerp(vertex.x, clamp(vertex.x,-width,width), side * mask);
                    }
                    UNITY_BRANCH if (_Footing.z > 0)
                    {
                        float axis = .5 * (_Footing.x + _Footing.y);
                        float leg = 1 - smoothstep(.124, .433, vertex.y);
                        float side = smoothstep(axis - .021, axis + .021, vertex.x);
                        float source = lerp(_Footing.x, _Footing.y, side);
                        vertex.xz += leg * float2((side * 2 - 1) * _Footing.z - source, _Footing.w);
                    }
                    UNITY_BRANCH if (_MilaStride.y > .5)
                        vertex = MoveBody(vertex);
                    UNITY_BRANCH if (_MilaStance.w > 0)
                        vertex += StanceOffset(vertex.xy, _MilaStance, float2(0,-1));
                    vertex.xy += FlinchOffset(vertex.y, _MilaPulse);
                }
                float3 p = TransformObjectToWorld(vertex);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 light = SafeNormalize(_LightPosition - p);
                #else
                    float3 light = _LightDirection;
                #endif
                float3 shifted = ApplyShadowBias(p, light, light);
                shifted += light * (.027 * (1 - smoothstep(.004, .056, vertex.y)));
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
