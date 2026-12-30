Shader "Landing/Contact"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        [PerRendererData] _Rect("UV", Vector) = (0,0,1,1)
        [PerRendererData] _MilaBend("Turn guides", 2D) = "gray" {}
        [PerRendererData] _MilaGrid("Control grid", Vector) = (0,0,0,0)
        [PerRendererData] _FootView("Bearing", Vector) = (0,0,0,0)
        [PerRendererData] _MilaStride("Step", Vector) = (0,0,0,0)
        [PerRendererData] _Travel("Heading", Vector) = (0,0,0,0)
        [PerRendererData] _Steps("Walking legs", 2D) = "white" {}
        [PerRendererData] _StepRect("Step UV", Vector) = (0,0,0,0)
        [PerRendererData] _Footing("Standing feet", Vector) = (0,0,0,0)
        [PerRendererData] _FootSpan("Shoe placement", Vector) = (0,0,0,0)
        [PerRendererData] _SoleWeight("Sole contact", Float) = 0
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent-50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"
            "CanUseSpriteAtlas"="True" "DisableBatching"="True"
        }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Flatten
            #pragma fragment Ink
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            TEXTURE2D(_Steps);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Rect, _MilaGrid, _FootView, _MilaStride, _Travel;
                float _SoleWeight;
                float4 _StepRect, _FootSpan, _Footing;
            CBUFFER_END
            #include "Assets/Game/World/Lighting/MilaTurn.hlsl"
            #include "Assets/Game/World/Lighting/MilaStride.hlsl"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                half lift : TEXCOORD1;
            };

            Varyings Flatten(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 foot = TransformObjectToWorld(float3(0,0,0));
                float2 eye = GetWorldSpaceViewDir(foot).xz;
                float2 facing = eye * rsqrt(max(.00001, dot(eye,eye)));
                float2 right = float2(-facing.y,facing.x);
                float scale = length(TransformObjectToWorldDir(float3(1,0,0), false));
                o.uv = (uv - _Rect.xy) / _Rect.zw;
                UNITY_BRANCH if (_Footing.x > 0)
                {
                    float2 local = o.uv * 2 - 1;
                    float2 heading = _Travel.xy;
                    float2 lateral = float2(-heading.y, heading.x);
                    foot.xz += scale * (lateral * local.x * (_Footing.x + .114) + heading * (.016 + local.y * .17));
                    foot.y += .008;
                    o.clip = TransformWorldToHClip(foot);
                    o.lift = 0;
                    return o;
                }
                UNITY_BRANCH if (_Footing.x < 0)
                {
                    float2 local = o.uv * 2 - 1;
                    float2 heading = _Travel.xy;
                    float2 lateral = float2(-heading.y, heading.x);
                    float spread = StepWidthAtBearing(heading, facing, _MilaStride.x);
                    float track = clamp(local.y * (1 - .128 / _Footing.x), -1, 1);
                    float2 offset = lateral * (local.x * .146 + track * spread);
                    float side = sign(dot(heading, right));
                    float3 step = StrideOffset(float3(track * side * .17, .031, 0), _MilaStride, heading, right, false);
                    offset += heading * (local.y * (.128 - _Footing.x) + .015);
                    foot.xz += scale * (offset + step.xz);
                    foot.y += .008;
                    o.clip = TransformWorldToHClip(foot);
                    o.lift = saturate(step.y * 19);
                    return o;
                }
                float x = position.x * unity_SpriteProps.x;
                UNITY_BRANCH if (_FootSpan.z != 0)
                    x += (_FootSpan.x + o.uv.x * _FootSpan.y) * sign(_FootSpan.w);
                UNITY_BRANCH if (_MilaGrid.z > 0)
                {
                    float yaw = dot(_FootView.xy, right);
                    x += TurnOffset(float2(o.uv.x, .048), yaw, _FootView.z).x;
                }
                float2 across = right * x;
                float2 depth = facing * (.5 - o.uv.y) * .331;
                o.lift = 0;
                UNITY_BRANCH if (_MilaStride.y > .5)
                {
                    float3 step = StrideOffset(float3(x, .031, 0), _MilaStride, _Travel.xy, right, false);
                    across += step.xz;
                    o.lift = saturate(step.y * 14);
                }
                foot.xz += scale * (across + depth);
                foot.y += .008;
                o.clip = TransformWorldToHClip(foot);
                return o;
            }

            half4 Ink(Varyings i) : SV_Target
            {
                float2 p = (i.uv - .5) * 2;
                float density = saturate(1 - dot(p,p));
                half3 tint = half3(.018,.012,.014);
                UNITY_BRANCH if (_Footing.x != 0)
                {
                    float2 shoe = float2(abs(p.x) * (_Footing.x + .114) - _Footing.x, p.y * .17);
                    if (_Footing.x < 0)
                        shoe = float2(p.x * .146, abs(p.y) * (.128 - _Footing.x) + _Footing.x);
                    float2 blur = shoe * float2(12, 7);
                    float2 sole = shoe * float2(21, 12);
                    float shadow = .28 * exp2(-dot(blur,blur)) + .51 * exp2(-dot(sole,sole));
                    shadow *= 1 - i.lift * .81;
                    return half4(tint, shadow * (1 - smoothstep(.75, 1, max(abs(p.x),abs(p.y)))));
                }
                float u = _MilaStride.w > .5 ? 1 - i.uv.x : i.uv.x;
                float2 strip = _Rect.xy + float2(u, .028 + abs(p.y)*.055) * _Rect.zw;
                float bias = _SoleWeight * (1.5 + 4 * saturate(abs(p.y)));
                half contact = SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, strip, bias).a;
                UNITY_BRANCH if (_FootSpan.z != 0)
                {
                    if (_FootSpan.z < 0) u = 1 - u;
                    float2 at = float2(u, (.028 + abs(p.y)*.055) * abs(_FootSpan.w));
                    strip = _StepRect.xy + at * _StepRect.zw;
                    contact = SAMPLE_TEXTURE2D_BIAS(_Steps, sampler_MainTex, strip, bias).a;
                }
                half shade = density * .26 + contact * .37 * (1 - smoothstep(.08,.38,abs(p.y)));
                half sole = .34 * density + .57 * contact * exp2(-28 * p.y * p.y);
                shade = lerp(shade, sole, _SoleWeight);
                return half4(tint, shade * (1 - i.lift * .81));
            }
            ENDHLSL
        }
    }
}
