Shader "Evening/Paper Light"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        [PerRendererData] _Relief("Relief", 2D) = "black" {}
        [PerRendererData] _View45("45", 2D) = "black" {}
        [PerRendererData] _View90("90", 2D) = "black" {}
        [PerRendererData] _View135("135", 2D) = "black" {}
        [PerRendererData] _View180("180", 2D) = "black" {}
        [PerRendererData] _Relief45("Relief 45", 2D) = "black" {}
        [PerRendererData] _Relief90("Relief 90", 2D) = "black" {}
        [PerRendererData] _Relief135("Relief 135", 2D) = "black" {}
        [PerRendererData] _Relief180("Relief 180", 2D) = "black" {}
        [PerRendererData] _CasterOptions("Shading / views / relief / cutoff", Vector) = (1,0,0,.48)
        [PerRendererData] _SpriteRect("Sprite UV", Vector) = (0,0,1,1)
        [PerRendererData] _Highlight("Interaction", Color) = (0,0,0,0)
        [PerRendererData] _Wound("Vocal sac", Vector) = (0,0,0,0)
        [PerRendererData] _MilaBody("Drawing profile", Vector) = (0,0,0,0)
        [PerRendererData] _MilaFace("Eye and mouth space", Vector) = (0,0,0,0)
        [PerRendererData] _MilaMood("Brows, mouth, opening, lids", Vector) = (0,0,0,0)
        [PerRendererData] _MilaEars("Left, right, forelock, flick", Vector) = (0,0,0,0)
        [PerRendererData] _MilaPupils("Iris centres", Vector) = (0,0,0,0)
        [PerRendererData] _MilaGlance("Gaze", Vector) = (0,0,0,0)
        [PerRendererData] _MilaSpeechPlane("Mouth axis, height and rest", Vector) = (0,0,0,0)
        [PerRendererData] _MilaLips("Vowel drawing", Vector) = (0,0,0,0)
        [PerRendererData] _MilaLids("Eyelid drawing", Vector) = (0,0,0,0)
        [PerRendererData] _MilaDetails("Expression atlas", 2D) = "white" {}
        [PerRendererData] _MilaTurn("Drawing and body axes", Vector) = (0,0,0,0)
        [PerRendererData] _MilaEnamel("Mess cup", 2D) = "white" {}
        [PerRendererData] _MilaCup("Enamel label", Vector) = (0,0,0,0)
        [PerRendererData] _Parcel("Exchange drawing", Vector) = (0,0,0,0)
        [PerRendererData] _MilaReach("Pickup depth and height", Vector) = (0,0,0,0)
        [PerRendererData] _MilaStance("Brace", Vector) = (0,0,0,0)
        [PerRendererData] _MilaPulse("Hit response", Vector) = (0,0,0,0)
        [PerRendererData] _MilaIntent("Focus landmarks", Vector) = (0,0,0,0)
        [PerRendererData] _MilaBend("Turn guides", 2D) = "gray" {}
        [PerRendererData] _MilaGrid("Control grid", Vector) = (0,0,0,0)
        [PerRendererData] _MilaStride("Step, gait and bearing", Vector) = (0,0,0,0)
        [PerRendererData] _Steps("Walking legs", 2D) = "white" {}
        [PerRendererData] _StepSurface("Step relief", 2D) = "bump" {}
        [PerRendererData] _StepRect("Step UV", Vector) = (0,0,0,0)
        [PerRendererData] _StepBasis("Leg art size and pivot", Vector) = (0,0,0,0)
        [PerRendererData] _StepFit("Stride width", Vector) = (0,0,0,0)
        [PerRendererData] _StepCut("Shorts and muzzle", Vector) = (0,0,0,0)
        [PerRendererData] _Footing("Standing feet", Vector) = (0,0,0,0)
        [PerRendererData] _LegFit("Profile seam, scale, heel and knee", Vector) = (.375,1,.024,.37)
        [PerRendererData] _Ankles("Drawing anchors", Vector) = (0,0,0,0)
        [PerRendererData] _FootSpan("Shoe placement", Vector) = (0,0,0,0)
        [PerRendererData] _MilaRadius("Cast radius", Float) = 0
        [PerRendererData] _MilaSectors("Turn sectors per radian", Float) = 0
        [PerRendererData] _MilaAspects("Drawing aspects", Vector) = (0,0,0,0)
        _Fill("Twilight", Color) = (.57,.57,.75,1)
    }
    SubShader
    {
        Tags
        {
            "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline"
            "CanUseSpriteAtlas"="True" "DisableBatching"="True"
        }
        Cull Off
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
        TEXTURE2D(_MilaDetails);
        TEXTURE2D(_MilaEnamel);
        TEXTURE2D(_Steps);
        TEXTURE2D(_StepSurface);
        TEXTURE2D(_View45);
        TEXTURE2D(_View90);
        TEXTURE2D(_View135);
        TEXTURE2D(_View180);
        TEXTURE2D(_Relief45);
        TEXTURE2D(_Relief90);
        TEXTURE2D(_Relief135);
        TEXTURE2D(_Relief180);
        CBUFFER_START(UnityPerMaterial)
            float4 _CasterOptions;
            float4 _SpriteRect;
            half4 _Highlight;
            float4 _Wound;
            float4 _MilaBody, _MilaTurn, _MilaStance, _MilaCup, _MilaPulse, _Parcel;
            float4 _MilaFace, _MilaMood, _MilaLips, _MilaLids, _MilaEars;
            float4 _MilaPupils, _MilaGlance, _MilaSpeechPlane, _MilaIntent;
            float _MilaSectors, _MilaRadius;
            float4 _MilaAspects, _MilaGrid, _MilaStride, _MilaReach;
            float4 _StepRect, _StepFit, _StepCut, _StepBasis, _FootSpan;
            float4 _Footing, _Ankles, _LegFit;
            half4 _Fill;
        CBUFFER_END

        #include "MilaTurn.hlsl"
        #include "MilaStride.hlsl"
        #include "MilaFeet.hlsl"

        struct Vertex
        {
            float3 position : POSITION;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
        };

        struct Varyings
        {
            float4 clipPos : SV_POSITION;
            float3 world : TEXCOORD0;
            float2 uv : TEXCOORD1;
            nointerpolation float4 rightAndFrame : TEXCOORD2;
            nointerpolation float2 normalSign : TEXCOORD3;
            float2 frameUV : TEXCOORD4;
            half4 tint : COLOR;
        };

        float2 Horizontal(float3 ray)
        {
            float lengthSq = dot(ray.xz, ray.xz);
            return lengthSq > 1e-8 ? ray.xz * rsqrt(lengthSq) : float2(0, -1);
        }

        bool IsBelowBelt(float2 uv)
        {
            return (IsBootProfile() && uv.y < _LegFit.x) ||
                (_StepCut.x > 0 && uv.y < _StepCut.x && (uv.y < .36 || uv.x < _StepCut.y));
        }

        float StepWidth(float y)
        {
            return 1 - smoothstep(.184, .361, y);
        }

        float2 StepUV(float2 uv)
        {
            if (IsBootProfile())
                return ProfileUV(uv);
            float correction = (_StepFit.x + _StepFit.y * uv.x) * _StepFit.z;
            float x = uv.x - correction * (1 - StepWidth(uv.y));
            if (_FootSpan.z < 0) x = 1 - x;
            float scale = _StepFit.w;
            if (scale < .945)
                scale = lerp(1, scale, smoothstep(.123, .413, uv.y));
            return float2(x, uv.y * scale);
        }

        float ElbowHeight()
        {
            return _MilaStride.w > 1 ? .610 : .602;
        }

        bool SwapSupport(float2 coord)
        {
            return _MilaStride.w > .5 && coord.y < ElbowHeight();
        }

        float2 SupportUV(float2 coord)
        {
            float axis = lerp(1, _MilaStride.w, smoothstep(.34, .592, coord.y));
            return float2(saturate(axis - coord.x), coord.y);
        }

        Varyings PlaceLegs(Varyings i)
        {
            UNITY_BRANCH if (SwapSupport(i.frameUV))
            {
                i.frameUV = SupportUV(i.frameUV);
                i.normalSign.x *= -1;
            }
            return i;
        }

        float ReachWeight(float2 uv)
        {
            if (_MilaStance.w > 3.5)
                return smoothstep(.468,.785,uv.x) * smoothstep(.44,.636,uv.y);
            if (_Parcel.z > 1.5)
                return smoothstep(.562,.826,uv.x) * (1 - smoothstep(.154,.424,uv.y));
            if (_Parcel.z > .5)
            {
                float2 delta = (uv - float2(.39,.622)) * float2(_MilaAspects.x,1);
                float forearm = (1 - smoothstep(.045,.157,length(delta))) * (1 - smoothstep(.65,.711,uv.y));
                return forearm * (1 - smoothstep(.49,.665,uv.x));
            }
            return (1 - smoothstep(.174,.394,uv.x)) * smoothstep(.534,.724,uv.y);
        }

        Varyings Face(Vertex v, float3 origin, float3 ray, bool caster)
        {
            Varyings o;
            float2 direction = Horizontal(ray);
            bool directional = dot(_MilaTurn.xy, _MilaTurn.xy) > .5;
            if (directional && !caster)
                direction = _MilaTurn.xy;
            float3 right = float3(-direction.y, 0, direction.x);
            float2 forward = Horizontal(TransformObjectToWorldDir(float3(0, 0, 1)));
            float cosine = dot(forward, direction);
            float sine = dot(float2(forward.y, -forward.x), direction);
            float sector = dot(step(cosine.xxxx, float4(.92387953, .38268343, -.38268343, -.92387953)), float4(1,1,1,1));
            sector *= _CasterOptions.y;
            float mirror = (sector > 0 && sector < 4 && sine < 0) ? -1 : 1;
            float3 up = TransformObjectToWorldDir(float3(0,1,0), false);
            float signY = up.y < 0 ? -1 : 1;
            float2 flip = unity_SpriteProps.xy * float2(GetOddNegativeScale() * signY, signY);
            float2 size = float2(length(TransformObjectToWorldDir(float3(1,0,0), false)), length(up));
            float2 offset = v.position.xy * size * flip;
            float2 frameUV = (v.uv - _SpriteRect.xy) / max(1e-6, _SpriteRect.zw - _SpriteRect.xy);
            o.uv = v.uv;
            if (mirror < 0)
                o.uv.x = _SpriteRect.x + _SpriteRect.z - v.uv.x;
            UNITY_BRANCH if (_StepCut.x > 0)
                offset.x += size.x * sign(_FootSpan.w) * (_FootSpan.x + _FootSpan.y * frameUV.x) * StepWidth(frameUV.y);
            offset += size * FlinchOffset(frameUV.y, _MilaPulse);
            UNITY_BRANCH if (_MilaFace.z > 0)
            {
                float breath = sin(_Time.y * 2.93);
                float head = smoothstep(.72, .8, frameUV.y);
                float lean = head * (.045 * _MilaMood.x + .011 * sin(_Time.y * 1.92));
                float shoulder = smoothstep(.52, .736, frameUV.y);
                offset += float2((.761 - frameUV.y) * size.y, offset.x) * lean;
                offset.y += size.y * shoulder * (.0021 * breath - .0013 * _MilaMood.z);
                offset.x += .0031 * size.x * shoulder * breath;
                UNITY_BRANCH if (abs(_MilaSpeechPlane.z) < .01 && frameUV.y > .784)
                {
                    float2 p = float2(frameUV.x, 1-frameUV.y) * _MilaFace.zw - _MilaFace.xy;
                    float ear = 1-smoothstep(12,40,abs(abs(p.x)-69));
                    ear *= (1-smoothstep(20,48,abs(p.y+86))) * smoothstep(-132,-85,p.y);
                    float lock = (1-smoothstep(21,51,abs(p.x))) * (1-smoothstep(-159,-121,p.y));
                    float bound = p.x < 0 ? _MilaEars.x : _MilaEars.y;
                    float2 move = float2(sign(p.x)*bound*.437+_MilaEars.w,bound) * ear;
                    move += float2(_MilaEars.z, -_MilaEars.w)*lock;
                    offset += move * (size.y/_MilaFace.w);
                }
            }
            o.world = origin + right * offset.x + float3(0, offset.y, 0);
            o.frameUV = frameUV;
            UNITY_BRANCH if (!caster && _MilaBody.w > .5)
            {
                float2 surface = SwapSupport(frameUV) ? SupportUV(frameUV) : frameUV;
                float depth = SAMPLE_TEXTURE2D_LOD(_Relief, sampler_Relief, surface, 2).b * .2;
                UNITY_BRANCH if (IsBelowBelt(frameUV))
                    depth = SAMPLE_TEXTURE2D_LOD(_StepSurface, sampler_Relief, StepUV(frameUV), 2).b * .2;
                float displacement = (depth - .055) * smoothstep(0, .085, frameUV.y);
                o.world.xz += direction * displacement * size.y;

                UNITY_BRANCH if (directional && _MilaGrid.z > 0)
                {
                    float2 eye = Horizontal(ray);
                    float2 across = float2(-eye.y, eye.x);
                    float yaw = dot(direction, across);
                    float2 delta = TurnOffset(frameUV, yaw, _MilaSectors);
                    if (_StepCut.x > 0) delta *= smoothstep(.225, .449, frameUV.y);
                    float parallax = displacement * size.y * yaw;
                    float foreshortening = offset.x * (dot(eye, direction) - 1);
                    o.world.xz += across * (delta.x * size.x - .86 * (parallax + foreshortening));
                    o.world.y += delta.y * size.y;
                    right.xz = normalize(lerp(right.xz, across, .72));
                    flip.x = _MilaGrid.w < 0 ? -1 : 1;
                }

                UNITY_BRANCH if (IsBootProfile())
                {
                    UNITY_BRANCH if (frameUV.y < _LegFit.x + .082)
                    {
                        float3 seam = (o.world - origin) / size.y;
                        o.world = origin + ProfileLeg(frameUV, Horizontal(ray), _MilaTurn.zw, seam) * size.y;
                    }
                }
                else if (_Footing.x > 0 && frameUV.y < .39)
                {
                    float2 eye = Horizontal(ray);
                    float2 paper = float2(offset.x * _Footing.z / size.x, frameUV.y);
                    if (_StepCut.x > 0)
                        paper.x = frameUV.x * _StepBasis.x - _StepBasis.y;
                    float3 foot = PlantFeet(paper, eye, _MilaTurn.zw, displacement);
                    float influence = 1 - smoothstep(.34 * _LegFit.w, _LegFit.w, frameUV.y);
                    o.world = lerp(o.world, origin + foot * size.y, influence);
                }

                UNITY_BRANCH if (_MilaStride.y > .5)
                {
                    if (_Footing.x < 0 && frameUV.y < .38)
                    {
                        float3 foot = StepForward(frameUV, Horizontal(ray), _MilaTurn.zw);
                        float weight = 1 - smoothstep(.089, .38, frameUV.y);
                        o.world = lerp(o.world, origin + foot * size.y, weight);
                    }
                    float3 p = float3(offset.xy / max(.001, size.y), 0);
                    o.world += size.y * StrideOffset(p, _MilaStride, _MilaTurn.zw, right.xz, false);
                }
            }
            UNITY_BRANCH if (_MilaStance.w > 0)
            {
                float2 heading = _MilaTurn.zw;
                if (dot(heading, heading) < .5) heading = forward;
                float2 local = v.position.xy;
                if (_MilaStance.w > 3.5) local.x = (frameUV.x - .5) * _MilaAspects.x;
                o.world += size.y * StanceOffset(local, _MilaStance, heading);
            }
            UNITY_BRANCH if (!caster && _MilaBody.w > .5)
            {
                float2 sight = _WorldSpaceCameraPos.xz - origin.xz;
                float distance = length(sight);
                float close = 1 - smoothstep(.91,2.38,distance);
                float head = smoothstep(.63,.775,frameUV.y);
                UNITY_BRANCH if (close * head > .0001)
                {
                    float2 towards = sight / max(.002,distance);
                    float plane = min(distance*.51, size.y * (.054 + .7 * _MilaStance.x));
                    float delta = dot(o.world.xz-origin.xz,towards) - plane;
                    float2 across = float2(-towards.y,towards.x);
                    float3 compensate = float3(0,_WorldSpaceCameraPos.y-o.world.y,0);
                    compensate.xz = -across * dot(o.world.xz-origin.xz,across);
                    o.world += compensate * (.861*close*head*delta / max(distance-plane,.193));
                }
            }
            UNITY_BRANCH if (_MilaReach.z > .5 && !caster)
            {
                float2 move = ReachWeight(frameUV) * _MilaReach.xy;
                o.world.xz += direction * move.x;
                o.world.y += move.y;
            }
            o.clipPos = TransformWorldToHClip(o.world);
            o.rightAndFrame = float4(right, sector);
            o.normalSign = flip * float2(mirror, 1);
            o.tint = v.color * unity_SpriteColor;
            return o;
        }

        Varyings Draw(Vertex v)
        {
            float3 origin = TransformObjectToWorld(float3(0,0,0));
            return Face(v, origin, GetWorldSpaceViewDir(origin), false);
        }

        half4 SampleStride(Varyings i)
        {
            float2 span = max(.00001, _SpriteRect.zw - _SpriteRect.xy);
            float2 xy = (i.uv - _SpriteRect.xy) / span;
            float2 ax = ddx(i.uv);
            float2 ay = ddy(i.uv);
            float delta = xy.y - ElbowHeight();
            float2 uv = _SpriteRect.xy + SupportUV(xy) * span;
            half4 raised = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, ax, ay);
            half4 planted = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, i.uv, ax, ay);
            half4 ink = delta > 0 ? planted : raised;
            if (abs(delta) < .023 && min(planted.a,raised.a) > .84)
                ink.rgb = lerp(raised.rgb, planted.rgb, smoothstep(-.023,.023,delta));
            return ink;
        }

        half4 ExchangeRoll(Varyings i, half4 paint)
        {
            float2 at = float2(i.frameUV.x, 1-i.frameUV.y) * _Parcel.xy;
            if (_Parcel.z < 1.5)
            {
                if (at.x < 55.5 || at.x > 97.5 || at.y < 177 || at.y > 205.5)
                    return paint;
                float bottom = 201.3 + 4.1 * smoothstep(70, 81, at.x);
                float inside = 1 - smoothstep(bottom - .7, bottom + .1, at.y);
                half cloth = 1 - smoothstep(.102h, .198h, paint.r - paint.g);
                half gauze = inside * cloth * smoothstep(.023h, .133h, paint.b);
                float2 uv = _SpriteRect.xy + float2(.606, 1 - at.y / _Parcel.y) * (_SpriteRect.zw - _SpriteRect.xy);
                half3 shirt = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb;
                paint.rgb = lerp(paint.rgb, shirt * .87, gauze);
                return paint;
            }

            if (at.x < 241 || at.y < 367)
                return paint;
            float2 dx = at.x - float2(263.2, 291.7);
            float2 edge = float2(378, 383.1) - dx * dx * float2(.437, .24);
            float fold = max(max(edge.x, edge.y), 367.5 + smoothstep(258, 284, at.x) * 5.2);
            paint.a *= 1 - smoothstep(fold - .47, fold + .47, at.y);
            return paint;
        }

        half4 SamplePaint(Varyings i)
        {
            UNITY_BRANCH if (IsBelowBelt(i.frameUV))
            {
                float2 leg = StepUV(i.frameUV);
                float2 uv = _StepRect.xy + leg * _StepRect.zw;
                half4 paint = SAMPLE_TEXTURE2D(_Steps, sampler_MainTex, uv);
                UNITY_BRANCH if (IsBootProfile() && leg.y > .272)
                {
                    float2 hip = float2(i.frameUV.x, leg.y);
                    float2 sampleUV = _SpriteRect.xy + hip * (_SpriteRect.zw - _SpriteRect.xy);
                    half4 upper = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sampleUV);
                    half blend = smoothstep(.272, _LegFit.x - .002, leg.y);
                    paint.rgb = lerp(paint.rgb, upper.rgb, blend * upper.a);
                }
                if (_Footing.x > 0 && _StepCut.x > 0)
                    paint.a = smoothstep(.66h, .7h, paint.a);
                bool cut = _StepCut.z < 0 ? leg.x > -_StepCut.z : leg.x < _StepCut.z;
                if (leg.x < 0 || leg.x > 1 || (leg.y > _StepCut.w && cut) ||
                    (IsBootProfile() && leg.y < .001))
                    paint.a = 0;
                return paint;
            }
            UNITY_BRANCH if (_MilaStride.w > .5)
                return SampleStride(i);
            float sector = i.rightAndFrame.w;
            UNITY_BRANCH if (sector == 0)
            {
                half4 paint = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                UNITY_BRANCH if (_Parcel.z > 0 && _MilaStance.w > 0)
                    return ExchangeRoll(i, paint);
                return paint;
            }
            if (sector == 1) return SAMPLE_TEXTURE2D(_View45, sampler_MainTex, i.uv);
            if (sector == 2) return SAMPLE_TEXTURE2D(_View90, sampler_MainTex, i.uv);
            if (sector == 3) return SAMPLE_TEXTURE2D(_View135, sampler_MainTex, i.uv);
            return SAMPLE_TEXTURE2D(_View180, sampler_MainTex, i.uv);
        }

        half InkCutoff()
        {
            // Low-contrast pixels around the guard poses belong to the paper, not the silhouette.
            return _MilaBody.w == 4 ? .68h : _CasterOptions.w;
        }

        half4 Cutout(Varyings i)
        {
            half4 paint = SamplePaint(i) * i.tint;
            clip(paint.a - InkCutoff());
            return paint;
        }
        ENDHLSL
        Pass
        {
            Name "Cel"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Draw
            #pragma fragment Shade
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "MilaFace.hlsl"

            half3 ReadCup(Varyings i, half3 original)
            {
                float2 p = (i.frameUV - _MilaCup.xy) / abs(_MilaCup.zw);
                p.y -= .17 * p.x * p.x;
                float2 uv = (float2(141,74) + p * float2(61,36)) / float2(1024,256);
                half3 enamel = SAMPLE_TEXTURE2D(_MilaEnamel, sampler_MainTex, uv).rgb;
                float2 inside = 1 - smoothstep(float2(.90,.77), float2(1.05,1.01), abs(p));
                float mask = min(inside.x, inside.y);
                if (_MilaCup.w < 0)
                {
                    float blue = smoothstep(.015,.065, original.b - original.r);
                    float paper = smoothstep(.3,.55,original.b) * (1 - smoothstep(.08,.2,original.r - original.g));
                    mask *= max(blue, paper);
                }
                return lerp(original, enamel * i.tint.rgb, mask);
            }

            half4 SampleRelief(Varyings i)
            {
                if (_CasterOptions.x == 0)
                    return half4(.5, .5, 1, 0);
                UNITY_BRANCH if (_MilaBody.w > .5)
                {
                    UNITY_BRANCH if (IsBelowBelt(i.frameUV))
                    {
                        float2 leg = StepUV(i.frameUV);
                        half4 map = SAMPLE_TEXTURE2D(_StepSurface, sampler_Relief, leg);
                        UNITY_BRANCH if (IsBootProfile() && leg.y > .272)
                        {
                            float2 hip = float2(i.frameUV.x, leg.y);
                            half4 upper = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, hip);
                            map = lerp(map, upper, smoothstep(.272, _LegFit.x - .002, leg.y));
                        }
                        if (_FootSpan.z < 0) map.x = 1 - map.x;
                        return map;
                    }
                    if (_MilaStride.w > .5)
                    {
                        float2 baseUV = i.uv / (_SpriteRect.zw - _SpriteRect.xy);
                        return SAMPLE_TEXTURE2D_GRAD(_Relief, sampler_Relief, i.frameUV, ddx(baseUV), ddy(baseUV));
                    }
                    return SAMPLE_TEXTURE2D(_Relief, sampler_Relief, i.frameUV);
                }
                if (_MilaAspects.x > 0)
                    return half4(.5, .5, 1, 0);
                if (_CasterOptions.z == 0)
                {
                    float2 uv = (i.uv - _SpriteRect.xy) / max(1e-5, _SpriteRect.zw - _SpriteRect.xy);
                    half2 tilt = (uv - .5) * half2(.98, .46);
                    return half4(tilt * .5 + .5, sqrt(saturate(1 - dot(tilt, tilt))), 0);
                }

                float sector = i.rightAndFrame.w;
                UNITY_BRANCH if (sector == 0) return SAMPLE_TEXTURE2D(_Relief, sampler_MainTex, i.uv);
                if (sector == 1) return SAMPLE_TEXTURE2D(_Relief45, sampler_MainTex, i.uv);
                if (sector == 2) return SAMPLE_TEXTURE2D(_Relief90, sampler_MainTex, i.uv);
                if (sector == 3) return SAMPLE_TEXTURE2D(_Relief135, sampler_MainTex, i.uv);
                return SAMPLE_TEXTURE2D(_Relief180, sampler_MainTex, i.uv);
            }

            // Trace in the drawing's local coordinates so hair, sleeves and
            // the chin cast short moving shadows on the layers behind them.
            half Visibility(Varyings i, half3 direction, half depth)
            {
                if (IsBootProfile() && i.frameUV.y < _LegFit.x)
                    return 1;
                float3 right = i.rightAndFrame.xyz;
                float front = dot(direction.xz, float2(right.z, -right.x));
                float2 ray = float2(dot(direction, right) / _MilaAspects.x, direction.y) * i.normalSign;
                half occlusion = 0;
                [unroll] for (int k = 1; k <= 6; k++)
                {
                    float t = .003 * k + .0021 * k * k;
                    float2 uv = i.frameUV + ray * t;
                    half2 layer = SAMPLE_TEXTURE2D_LOD(_Relief, sampler_Relief, uv, 1).ba;
                    UNITY_BRANCH if (IsBelowBelt(uv))
                        layer = SAMPLE_TEXTURE2D_LOD(_StepSurface, sampler_Relief, StepUV(uv), 1).ba;
                    half gap = (layer.x - depth) * .2 - t * max(.08, front);
                    half inside = all(abs(uv - .5) < .5) ? layer.y : 0;
                    occlusion = max(occlusion, inside * smoothstep(.003, .009 + t * .24, gap));
                }
                return 1 - .63 * occlusion;
            }

            half3 Illuminate(Light source, half3 albedo, half3 n, half3 view, half4 map, Varyings i)
            {
                #if defined(_LIGHT_LAYERS)
                if (!IsMatchingLightLayer(source.layerMask, GetMeshRenderingLayer()))
                    return 0;
                #endif
                half incidence = dot(n, source.direction);
                half wrap = saturate((incidence + .22) / 1.22);
                half3 radiance = source.color * source.distanceAttenuation * source.shadowAttenuation;
                UNITY_BRANCH if (_MilaBody.w > .5)
                {
                    if (incidence < -.24 || max(radiance.r, max(radiance.g, radiance.b)) < .003)
                        return 0;

                    half form = lerp(wrap, smoothstep(.04, 1, wrap), .38);
                    form *= (.72 + .28 * map.a) * (.73 + .27 * saturate(dot(n, view)));
                    half3 halfway = SafeNormalize(view + source.direction);
                    half hair = smoothstep(.71h,.82h,i.frameUV.y) * (1 - smoothstep(.16h,.35h, albedo.g));
                    half skin = smoothstep(.24h,.56h,albedo.r) * smoothstep(.044h,.18h,albedo.r - albedo.b);
                    half hard = max(hair * .76, .52 * (1 - skin));
                    half gloss = pow(saturate(dot(halfway, n)), lerp(21.0,41.0,hard));
                    half edge = pow(1 - saturate(dot(n, view)), 2.0) * saturate(incidence * 2);
                    half3 pigment = sqrt(albedo);
                    half sheen = lerp(.063h, .184h, hard) * gloss;
                    half3 lit = albedo * form + pigment * (sheen + (.31 + .076 * hair) * edge);
                    lit += IrisLight(i, halfway, incidence);
                    return lit * radiance * Visibility(i, source.direction, map.b);
                }
                half cel = .27 * smoothstep(.03, .14, wrap) + .38 * smoothstep(.28, .42, wrap)
                         + .35 * smoothstep(.61, .8, wrap);
                half crest = pow(saturate(1 - dot(n,view)), 2.0);
                half fringe = saturate(map.a + .23 * crest) * saturate(incidence + .65) * _CasterOptions.x;
                half3 diffuse = albedo * lerp(wrap, cel, .88);
                return (diffuse + fringe * (.105 + .98 * sqrt(albedo))) * radiance;
            }

            float3 Receiver(float3 p, float3 direction)
            {
                float3 delta = TransformObjectToWorld(float3(0,0,0)) - p;
                UNITY_BRANCH if (_MilaBody.w > .5)
                {
                    float height = length(TransformObjectToWorldDir(float3(0,1,0), false));
                    float gait = step(.5, _MilaStride.y);
                    float r = (_MilaRadius + gait * .126) * height;
                    float a = max(.0001, dot(direction.xz, direction.xz));
                    float b = dot(delta.xz, direction.xz);
                    float c = r * r - dot(delta.xz, delta.xz);
                    float radial = (b + sqrt(max(0, b*b + a*c))) / a;
                    float lid = direction.y > 0 ? height * (1 + gait * .055) + delta.y : -delta.y;
                    float axial = lid / max(.0001, abs(direction.y));
                    float exit = abs(direction.y) > .9999 ? axial : min(radial, axial);
                    return p + direction * (max(0, exit) + .014);
                }
                float offset = dot(delta.xz, direction.xz) / max(.08, dot(direction.xz, direction.xz));
                return p + direction * (max(0, offset) + .018);
            }

            Light LocalLight(uint index, float3 position)
            {
                Light lamp = GetAdditionalLight(index, position);
                #if USE_CLUSTER_LIGHT_LOOP
                    int shadowIndex = index;
                #else
                    int shadowIndex = GetPerObjectLightIndex(index);
                #endif
                #if defined(_ADDITIONAL_LIGHT_SHADOWS)
                    float3 samplePoint = Receiver(position, lamp.direction);
                    half visibility = AdditionalLightRealtimeShadow(shadowIndex, samplePoint, lamp.direction);
                    half fade = GetAdditionalLightShadowFade(position);
                    half weight = _MilaBody.w > .5 ? 1 : smoothstep(.08, .42, length(lamp.direction.xz));
                    lamp.shadowAttenuation = lerp(1, visibility, (1 - fade) * weight);
                #endif
                #if defined(_LIGHT_COOKIES)
                    lamp.color *= SampleAdditionalLightCookie(shadowIndex, position);
                #endif
                float energy = lamp.distanceAttenuation * max(lamp.color.r, max(lamp.color.g, lamp.color.b));
                lamp.distanceAttenuation *= rsqrt(1 + energy * energy / 7.84);
                return lamp;
            }

            half4 Shade(Varyings i) : SV_Target
            {
                i = PlaceLegs(i);
                UNITY_BRANCH if (_Highlight.a > .01)
                {
                    half alpha = SamplePaint(i).a;
                    float distance = clamp(length(i.world-GetCameraPositionWS())*.002,.0028,.009);
                    float radius = (_SpriteRect.w-_SpriteRect.y)*distance;
                    half inner = 1;
                    [unroll] for (int k = 0; k < 10; k++)
                    {
                        Varyings edge = i;
                        float theta = .628319*k;
                        float2 stepUV = float2(cos(theta),sin(theta))*radius;
                        edge.uv += stepUV;
                        edge.frameUV += stepUV / max(.0001,_SpriteRect.zw-_SpriteRect.xy);
                        inner = min(inner,SamplePaint(edge).a);
                    }
                    if (alpha >= InkCutoff() && inner < InkCutoff())
                        return half4(_Highlight.rgb*1.72,1);
                }
                half3 albedo = Cutout(i).rgb;
                UNITY_BRANCH if (_MilaFace.z > 0)
                    albedo = ReadExpression(i, albedo);
                UNITY_BRANCH if (_MilaStance.w > 0 && _MilaStance.w <= 1 && _MilaIntent.z > 0 &&
                    i.frameUV.y > .74 && _MilaBody.w > .5 &&
                    (_MilaFace.z <= 0 || (_MilaMood.z <= 0 && _MilaMood.w <= .9)))
                    albedo = ReadFocus(i, albedo);
                UNITY_BRANCH if (_MilaCup.z > 0)
                    albedo = ReadCup(i, albedo);
                half4 map = SampleRelief(i);
                half2 tilt = (map.xy * 2 - 1) * i.normalSign;
                float3 right = i.rightAndFrame.xyz;
                half front = _MilaBody.w > .5 ? sqrt(saturate(1 - dot(tilt, tilt))) : map.z;
                float3 normal = right * tilt.x + float3(0, tilt.y, 0) + float3(right.z, 0, -right.x) * front;
                half3 n = SafeNormalize(normal);
                half3 eye = GetWorldSpaceNormalizeViewDir(i.world);
                half3 result = albedo * _Fill.rgb * (.99 + .13 * n.y) + half3(.003,.001,.005);
                UNITY_BRANCH if (_MilaBody.w > .5)
                {
                    // Sky bounce and grazing reflection stay visible outside the study scene.
                    half sky = saturate(.5 + .5 * n.y);
                    half rim = pow(1 - saturate(dot(n, eye)), 2.0);
                    half3 tint = lerp(half3(.66,.53,.58), half3(.97,1.12,1.37), sky);
                    result *= tint * lerp(.41, 1, map.a) * (.55 + .45 * front);
                    result += sqrt(albedo) * half3(.15,.23,.33) * rim * (.24 + sky);
                }
                float3 sunPoint = Receiver(i.world, GetMainLight().direction);
                Light sun = GetMainLight(TransformWorldToShadowCoord(sunPoint), sunPoint, half4(1,1,1,1));
                result += Illuminate(sun, albedo, n, eye, map, i) * .81;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    #if USE_CLUSTER_LIGHT_LOOP
                        InputData inputData = (InputData)0;
                        inputData.positionWS = i.world;
                        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clipPos);
                        [loop] for (uint j = 0; j < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); j++)
                            result += Illuminate(GetAdditionalLight(j, i.world), albedo, n, eye, map, i);
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        result += Illuminate(LocalLight(lightIndex, i.world), albedo, n, eye, map, i) * .82;
                    LIGHT_LOOP_END
                #endif
                UNITY_BRANCH if (_Wound.w > .001)
                {
                    float3 offset = (i.world - _Wound.xyz) * float3(1,.79,1);
                    half local = 1 - smoothstep(.034,.191,length(offset));
                    half exposed = saturate((albedo.r - albedo.g * 1.07) * 7.5);
                    half tissue = saturate(.16 + exposed*.95 - .16*saturate(albedo.g*7));
                    result += half3(1.43,.116,.032) * local * tissue * _Wound.w;
                }
                return half4(result,1);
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
            #pragma vertex Project
            #pragma fragment Silhouette
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;

            Varyings Project(Vertex v)
            {
                float3 origin = TransformObjectToWorld(float3(0,0,0));
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 light = SafeNormalize(_LightPosition - origin);
                #else
                    float3 light = _LightDirection;
                #endif

                Varyings o = Face(v, origin, light, true);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    light = SafeNormalize(_LightPosition - o.world);
                #endif
                float3 shifted = ApplyShadowBias(o.world, light, light);
                o.clipPos = ApplyShadowClamping(TransformWorldToHClip(shifted));
                return o;
            }

            half4 Silhouette(Varyings i) : SV_Target
            {
                Cutout(PlaceLegs(i));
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
            #pragma fragment Depth
            half4 Depth(Varyings i) : SV_Target
            {
                Cutout(PlaceLegs(i));
                return i.clipPos.z;
            }
            ENDHLSL
        }
    }
}
