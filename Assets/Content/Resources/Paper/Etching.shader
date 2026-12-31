Shader "Landing/Etching"
{
    Properties
    {
        _Outline("Selected", Color) = (.97,.75,.22,1)
        _Weight("Width", Float) = .00135
        _Exposure("Exposure", Float) = 1
        _IsHand("Foreground", Float) = 0
        [NoScaleOffset] _MilaPrint("Mila hand atlas", 2D) = "black" {}
        [PerRendererData] _LoadCount("Provisions", Float) = 0
        [PerRendererData] _Gesture("Hand articulation", Vector) = (0,0,0,0)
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
            float4 _Gesture;
            float4x4 _ShadeRight;
            float4x4 _ShadeLeft;
            float _LoadCount;
            float4 _LoadShades[6];
        CBUFFER_END
        TEXTURE2D(_MilaPrint);
        SAMPLER(sampler_MilaPrint);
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
            float2 grain : TEXCOORD2;
        };
        void LiftThumb(inout Props v)
        {
            float3 p = v.position.xyz;
            float weight = smoothstep(.009,.015,-p.z) * smoothstep(-.024,-.011,p.x);
            weight *= smoothstep(-.049,-.015,p.y) * (1 - smoothstep(.024,.051,p.x));
            float2 joint = float2(.046,-.024);
            float2 d = p.xy - joint;
            float s,c;
            sincos(-.894 * weight * _Gesture.x, s,c);
            float2x2 bend = float2x2(c,-s,s,c);
            v.position.xy = joint + mul(bend,d);
            v.position.z += weight * .0032 * _Gesture.x;
            v.normal.xy = mul(bend,v.normal.xy);
        }
        Paint Stamp(Props v)
        {
            if (_Gesture.x > 0) LiftThumb(v);
            Paint o;
            o.world = TransformObjectToWorld(v.position.xyz);
            o.screen = TransformWorldToHClip(o.world);
            o.normal = TransformObjectToWorldNormal(v.normal);
            float3 p = v.position.xyz;
            float3 axis = abs(v.normal);
            float2 grain = p.yz;
            if (axis.y > axis.x) grain = p.xz;
            if (axis.z > max(axis.x,axis.y)) grain = p.xy;
            o.grain = grain;
            half3 ink = SRGBToLinear(v.color.rgb);
            half metal = smoothstep(.34,.79,v.color.a);
            half lacquer = step(.06,v.color.g - v.color.r) * step(.18,v.color.g);
            half luma = dot(ink, half3(.28,.65,.07));
            ink = lerp(ink, luma * half3(.986,.971,.976), .15 + metal*.418 + lacquer*.268);
            ink *= 1 - metal*.37 - lacquer*.137;
            o.tint = half4(ink,v.color.a);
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
        float speck(float2 p)
        {
            float3 f = frac(float3(p.xyx)*float3(.165,.157,.102));
            f += dot(f, f.yzx + 18.931);
            return frac((f.x + f.z)*f.y);
        }
        float grit(float2 p)
        {
            float2 a = floor(p);
            float2 t = frac(p);
            t = t*t*(3-2*t);
            return lerp(lerp(speck(a),speck(a+float2(1,0)),t.x),
                lerp(speck(a+float2(0,1)),speck(a+1),t.x),t.y);
        }
        half3 Reflection(Light lamp, half3 n, half3 v, half3 pigment, half shine)
        {
            half frosted = saturate(dot(n,lamp.direction));
            half3 h = SafeNormalize(v + lamp.direction);
            half glint = pow(saturate(dot(h,n)),39) * shine;
            half3 radiance = lamp.color * min(2,lamp.distanceAttenuation) * lamp.shadowAttenuation;
            return (pigment + glint*.32) * radiance * frosted;
        }
        half3 LocalLights(Paint i, half3 n, half3 v, half3 pigment, half shine, half scale)
        {
            half3 bounced = 0;
            #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                #if USE_CLUSTER_LIGHT_LOOP
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.world;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.screen);
                    [loop] for (uint j=0; j<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); j++)
                        bounced += Reflection(GetAdditionalLight(j,i.world),n,v,pigment,shine);
                #endif
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
                    bounced += Reflection(lamp,n,v,pigment,shine) * scale;
                LIGHT_LOOP_END
            #endif
            return bounced;
        }
        half PrintDensity(float2 uv)
        {
            return SAMPLE_TEXTURE2D_LOD(_MilaPrint, sampler_MilaPrint, uv, 0).a;
        }
        half FingerShadow(float4x4 grip, float3 world, float3 key)
        {
            if (grip[3].z <= 0) return 0;
            float3 local = mul(grip, float4(world,1)).xyz;
            if (local.z < -.003 || local.z > .306) return 0;
            float3 eye = mul(grip, float4(GetCameraPositionWS(),1)).xyz;
            float2 projected = lerp(local.xy, eye.xy, local.z / max(.002,local.z-eye.z));
            float2 toward = mul((float3x3)grip,key).xy;
            float2 shift = toward * (.007 + .066*saturate(local.z));
            float2 uv = grip[3].xy + (projected + shift)*(500./256.);
            float2 border = abs(uv-grip[3].zw);
            if (any(border > float2(.122,.079))) return 0;
            float soften = .002 + min(.003,local.z*.034);
            float2 tap = float2(soften, -soften);
            half occlusion = .4*PrintDensity(uv);
            occlusion += .2*(PrintDensity(uv + tap) + PrintDensity(uv - tap) + PrintDensity(uv + tap.xx));
            return occlusion * (1-smoothstep(.082,.304,local.z));
        }
        half ShadeLining(float3 world, half3 tint)
        {
            float3 p = TransformWorldToObject(world);
            if (p.y < -.071 || tint.r > .14) return 1;
            float2 thread = p.xz + p.y * float2(.164,.231);
            half folds = grit(thread*float2(72,41)) - .5;
            half dim = .065 + .077*folds;
            half rim = smoothstep(.71,1.,length(p.xz / float2(.167,.081)));
            dim += .185*rim;
            [unroll] for (int k = 0; k < 6; k++)
            {
                if (k >= _LoadCount) break;
                float4 base = _LoadShades[k];
                float2 off = (p.xz - base.xz) / max(.01,base.w);
                float y = abs(p.y - base.y);
                half density = 1 - smoothstep(.011,.09,y);
                half direct = (1 - smoothstep(.56,1.42,length(off))) * density;
                half side = 1 - smoothstep(.52,1.74,length(off - float2(.43,.29)));
                dim = max(dim,direct * .76 + side*.16);
                dim += .155*side*(.4 + density*.6);
            }
            return 1-min(.83,dim);
        }
        half4 Shade(Paint i) : SV_Target
        {
            float3 n = normalize(i.normal);
            float3 v = normalize(GetCameraPositionWS() - i.world);
            float2 grain = i.grain;
            half weather = grit(grain * 113);
            half pores = grit(grain * 425);
            half3 base = i.tint.rgb;
            half metal = smoothstep(.24,.68,i.tint.a);
            half uncut = smoothstep(.11,.29,i.tint.a);
            float2 grainDir = float2(grain.x+grain.y*.033,grain.y-grain.x*.033);
            half streak = grit(grainDir*float2(784,46));
            half mark = smoothstep(.76,.815,streak) * (.44+weather*.64);
            half wear = saturate(.72*weather+.28*pores);
            base *= lerp(1, .61 + .55*wear + .13*pores,uncut);
            base += metal * (.028*mark + .008*smoothstep(.71,.74,pores));
            half rim = pow(1-saturate(dot(n,v)),4);
            half shine = i.tint.a * (.56 + .48*wear + .21*mark);
            half3 ink;
            if (_IsHand > .5)
            {
                float3 l = normalize(mul((float3x3)UNITY_MATRIX_I_V, float3(-.37,.79,.49)));
                half key = dot(n,l);
                half brushed = smoothstep(.386,.546,key+wear*.052);
                half mid = smoothstep(-.32,-.17,key);
                half3 lamp = half3(1,.928,.853);
                ink = base * (half3(.318,.319,.342) + lamp * (.414*mid+.536*brushed));
                half focus = saturate(dot(n,normalize(l+v)));
                half gleam = pow(focus,42)*.156+smoothstep(.969,.987,focus)*.053;
                ink += half3(.912,.929,1) * shine * (gleam+rim*.08);
                UNITY_BRANCH if (unity_OrthoParams.w < .5)
                {
                    Light sun = GetMainLight();
                    if (_IsHand > 1.5) sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                    half3 reflected = Reflection(sun,n,v,base,shine) * .48;
                    reflected += LocalLights(i, n, v, base, shine, .51);
                    reflected /= 1 + .83 * max(reflected.r, max(reflected.g, reflected.b));
                    ink = ink * .74 + reflected * .84;
                    if (_IsHand > 1.5)
                    {
                        half plane = dot(n,normalize(float3(-.78,.44,.28)));
                        half reflectedSky = saturate(n.y * .83 + .34);
                        ink += base * half3(.08,.106,.157) * (reflectedSky + .45 * plane);
                        ink += shine * half3(.049,.064,.08) * rim;
                        half grip = max(FingerShadow(_ShadeRight,i.world,l), FingerShadow(_ShadeLeft,i.world,l));
                        ink *= 1 - half3(.487,.543,.498) * grip;
                        if (_LoadCount > .5) ink *= ShadeLining(i.world, i.tint.rgb);
                    }
                }
            }
            else
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                ink = base*half3(.221,.254,.293)+Reflection(sun,n,v,base,shine)*.61;
                ink += LocalLights(i, n, v, base, shine, .75);
                ink += half3(.038,.041,.045) * shine * rim;
                half peak = max(ink.r, max(ink.g, ink.b));
                half bright = max(0, peak - .55);
                half compressed = min(peak, .55) + bright / (1 + 2.4 * bright);
                ink *= compressed / max(.0001, peak);
            }
            if (_Gesture.y > 0 && i.tint.a < .001 && i.tint.r > .4)
                ink += half3(1.64,.079,.01) * (1 + .21 * sin(_Time.y * 11) + .1 * pores);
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
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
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
