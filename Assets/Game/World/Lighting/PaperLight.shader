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
        TEXTURE2D(_Relief);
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
            half4 _Fill;
        CBUFFER_END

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
            half4 tint : COLOR;
        };

        float2 Horizontal(float3 ray)
        {
            float lengthSq = dot(ray.xz, ray.xz);
            return lengthSq > 1e-8 ? ray.xz * rsqrt(lengthSq) : float2(0, -1);
        }

        Varyings Face(Vertex v, float3 origin, float3 ray)
        {
            Varyings o;
            float2 direction = Horizontal(ray);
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
            o.world = origin + right * offset.x + float3(0, offset.y, 0);
            o.clipPos = TransformWorldToHClip(o.world);
            o.uv = v.uv;
            if (mirror < 0)
                o.uv.x = _SpriteRect.x + _SpriteRect.z - v.uv.x;
            o.rightAndFrame = float4(right, sector);
            o.normalSign = flip * float2(mirror, 1);
            o.tint = v.color * unity_SpriteColor;
            return o;
        }

        Varyings Draw(Vertex v)
        {
            float3 origin = TransformObjectToWorld(float3(0,0,0));
            return Face(v, origin, GetWorldSpaceViewDir(origin));
        }

        half4 SamplePaint(Varyings i)
        {
            float sector = i.rightAndFrame.w;
            UNITY_BRANCH if (sector == 0) return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            if (sector == 1) return SAMPLE_TEXTURE2D(_View45, sampler_MainTex, i.uv);
            if (sector == 2) return SAMPLE_TEXTURE2D(_View90, sampler_MainTex, i.uv);
            if (sector == 3) return SAMPLE_TEXTURE2D(_View135, sampler_MainTex, i.uv);
            return SAMPLE_TEXTURE2D(_View180, sampler_MainTex, i.uv);
        }

        half4 Cutout(Varyings i)
        {
            half4 paint = SamplePaint(i) * i.tint;
            clip(paint.a - _CasterOptions.w);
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

            half4 SampleRelief(Varyings i)
            {
                if (_CasterOptions.x == 0)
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

            half3 Illuminate(Light source, half3 albedo, half3 n, half3 view, half edge)
            {
                #if defined(_LIGHT_LAYERS)
                if (!IsMatchingLightLayer(source.layerMask, GetMeshRenderingLayer()))
                    return 0;
                #endif
                half incidence = dot(n, source.direction);
                half wrap = saturate((incidence + .22) / 1.22);
                half cel = .27 * smoothstep(.03, .14, wrap) + .38 * smoothstep(.28, .42, wrap)
                         + .35 * smoothstep(.61, .8, wrap);
                half crest = pow(saturate(1 - dot(n,view)), 2.0);
                half fringe = saturate(edge + .23 * crest) * saturate(incidence + .65) * _CasterOptions.x;
                half3 diffuse = albedo * lerp(wrap, cel, .88);
                half3 radiance = source.color * source.distanceAttenuation * source.shadowAttenuation;
                return (diffuse + fringe * (.105 + .98 * sqrt(albedo))) * radiance;
            }

            float3 Receiver(float3 p, float3 direction)
            {
                float3 delta = TransformObjectToWorld(float3(0,0,0)) - p;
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
                    half weight = smoothstep(.08, .42, length(lamp.direction.xz));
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
                        edge.uv += float2(cos(theta),sin(theta))*radius;
                        inner = min(inner,SamplePaint(edge).a);
                    }
                    if (alpha >= _CasterOptions.w && inner < _CasterOptions.w)
                        return half4(_Highlight.rgb*1.72,1);
                }
                half3 albedo = Cutout(i).rgb;
                half4 map = SampleRelief(i);
                half2 tilt = (map.xy * 2 - 1) * i.normalSign;
                float3 right = i.rightAndFrame.xyz;
                float3 normal = right * tilt.x + float3(0, tilt.y, 0) + float3(right.z, 0, -right.x) * map.z;
                half3 n = SafeNormalize(normal);
                half3 eye = GetWorldSpaceNormalizeViewDir(i.world);
                half3 result = albedo * _Fill.rgb * (.99 + .13 * n.y) + half3(.003,.001,.005);
                float3 sunPoint = Receiver(i.world, GetMainLight().direction);
                Light sun = GetMainLight(TransformWorldToShadowCoord(sunPoint), sunPoint, half4(1,1,1,1));
                result += Illuminate(sun, albedo, n, eye, map.a) * .81;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    #if USE_CLUSTER_LIGHT_LOOP
                        InputData inputData = (InputData)0;
                        inputData.positionWS = i.world;
                        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clipPos);
                        [loop] for (uint j = 0; j < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); j++)
                            result += Illuminate(GetAdditionalLight(j, i.world), albedo, n, eye, map.a);
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        result += Illuminate(LocalLight(lightIndex, i.world), albedo, n, eye, map.a) * .82;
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

                Varyings o = Face(v, origin, light);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    light = SafeNormalize(_LightPosition - o.world);
                #endif
                float3 shifted = ApplyShadowBias(o.world, light, light);
                o.clipPos = ApplyShadowClamping(TransformWorldToHClip(shifted));
                return o;
            }

            half4 Silhouette(Varyings i) : SV_Target
            {
                Cutout(i);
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
                Cutout(i);
                return i.clipPos.z;
            }
            ENDHLSL
        }
    }
}
