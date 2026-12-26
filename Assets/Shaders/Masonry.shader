Shader "Landing/Masonry"
{
    Properties
    {
        _Sky("Sky exposure", Range(0,1.5))=1
        _Heat("Late afternoon",Range(0,1))=0
        _Glass("Fixture power",Range(0,1))=1
        _Ink("Focus",Color)=(0.96,0.68,0.22,1)
        _Weight("Rim width",Float)=0
        [NoScaleOffset] _Stucco("Stucco albedo", 2D)="white" {}
        [NoScaleOffset] _StuccoN("Stucco normal", 2D)="bump" {}
        [NoScaleOffset] _StuccoR("Stucco occlusion and roughness", 2D)="white" {}
        [NoScaleOffset] _Peel("Peel albedo", 2D)="white" {}
        [NoScaleOffset] _PeelN("Peel normal", 2D)="bump" {}
        [NoScaleOffset] _PeelR("Peel occlusion and roughness", 2D)="white" {}
        [NoScaleOffset] _Slab("Slab albedo", 2D)="white" {}
        [NoScaleOffset] _SlabN("Slab normal", 2D)="bump" {}
        [NoScaleOffset] _SlabR("Slab occlusion and roughness", 2D)="white" {}
        [NoScaleOffset] _Metal("Metal albedo", 2D)="white" {}
        [NoScaleOffset] _MetalN("Metal normal", 2D)="bump" {}
        [NoScaleOffset] _MetalR("Metal occlusion and roughness", 2D)="white" {}
        [NoScaleOffset] _Tile("Tile albedo", 2D)="white" {}
        [NoScaleOffset] _TileN("Tile normal", 2D)="bump" {}
        [NoScaleOffset] _TileR("Tile occlusion and roughness", 2D)="white" {}
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Ink;
            float _Sky, _Heat, _Glass, _Weight;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Build
            #pragma fragment Paint
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Stucco); TEXTURE2D(_StuccoN); TEXTURE2D(_StuccoR);
            TEXTURE2D(_Peel); TEXTURE2D(_PeelN); TEXTURE2D(_PeelR);
            TEXTURE2D(_Slab); TEXTURE2D(_SlabN); TEXTURE2D(_SlabR);
            TEXTURE2D(_Metal); TEXTURE2D(_MetalN); TEXTURE2D(_MetalR);
            TEXTURE2D(_Tile); TEXTURE2D(_TileN); TEXTURE2D(_TileR);
            SAMPLER(sampler_Stucco);
            #define SCAN(map, coord) SAMPLE_TEXTURE2D(map, sampler_Stucco, coord).rgb
            struct Vertex
            {
                float3 pos:POSITION;
                float3 normal:NORMAL;
                half4 color:COLOR;
                float2 finish:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Data
            {
                float4 clip:SV_POSITION;
                float3 w:TEXCOORD0;
                half3 normal:TEXCOORD1;
                float2 finish:TEXCOORD2;
                half3 color:COLOR;
                float fog:TEXCOORD3;
                float3 center:TEXCOORD4;
            };
            Data Build(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Data o;
                o.w = TransformObjectToWorld(v.pos);
                o.clip = TransformWorldToHClip(o.w);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = SRGBToLinear(v.color.rgb);
                o.finish = v.finish;
                o.fog = ComputeFogFactor(o.clip.z);
                o.center = TransformObjectToWorld(float3(0,0,0));
                return o;
            }
            float Hash(float2 p)
            {
                float3 a = frac(p.xyx * float3(.1031,.1027,.1146));
                a += dot(a, a.yzx + 33.33);
                return frac((a.x + a.y) * a.z);
            }
            float Noise(float2 p)
            {
                float2 k = floor(p);
                float2 f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(k),Hash(k+float2(1,0)),f.x),
                    lerp(Hash(k+float2(0,1)),Hash(k+float2(1,1)),f.x),f.y);
            }
            half3 Response(half3 n, half3 v, half3 albedo, half gloss, half specular, Light lamp)
            {
                half nl = saturate(dot(n,lamp.direction));
                half3 h = SafeNormalize(v + lamp.direction);
                half fr = 1 - saturate(dot(h,v));
                half f0 = specular + (1 - specular)*fr*fr*fr*fr*fr;
                half shape = 4 + 176 * gloss * gloss;
                half highlight = pow(saturate(dot(n,h)),shape) * (shape + 2) * .088;
                half3 energy = lamp.color * min(2.8,lamp.distanceAttenuation) * lamp.shadowAttenuation;
                return (albedo + highlight * f0) * nl * energy;
            }
            half4 Paint(Data i):SV_Target
            {
                half3 n = normalize(i.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(i.w);
                float type = round(i.finish.x);
                half wear = i.finish.y;
                float3 p = i.w;
                float2 st;
                float3 u, v;
                if (abs(n.y)>.68)
                {
                    st = p.xz;
                    u = float3(1,0,0);
                    v = float3(0,0,1);
                }
                else if (abs(n.z)>abs(n.x))
                {
                    st = p.xy;
                    u = float3(1,0,0);
                    v = float3(0,1,0);
                }
                else
                {
                    st = p.zy;
                    u = float3(0,0,1);
                    v = float3(0,1,0);
                }
                float shift = dot(p,n) * .213;
                float2 uv = st * .429 + floor(shift * 1.33)*.171;
                half3 albedo = i.color;
                half3 emission = 0;
                half occlusion = 1;
                half shine = .18;
                half specular = .023;
                half sky = _Sky;
                half2 slope = 0;
                half mottling = Noise(st*.83 + shift);
                half dirt = Noise(st*6.13 + shift);
                if (type==5)
                {
                    half3 opal = albedo * lerp(.013h, wear, _Glass);
                    return half4(lerp(opal,MixFog(opal,i.fog),saturate(sky*2.35)),1);
                }
                else if (type==7)
                {
                    float axis = abs(n.z)>abs(n.x) ? p.x-i.center.x : p.z-i.center.z;
                    float2 bay = float2((axis+9.6)/3.2,(p.y-i.center.y)/2.82);
                    float2 cell = floor(bay) + i.center.xz*1.35 + i.center.y*.815;
                    half seed = Hash(cell);
                    half localX = frac(bay.x);
                    half blind = smoothstep(.34,.89,Noise(float2(localX*18,seed*29)));
                    half lightOn = step(.949 - _Heat*.047,seed);
                    half frost = smoothstep(.31,.91,frac(bay.y));
                    albedo *= .42 + frost*.96 + .8*blind;
                    emission = lerp(half3(.093,.131,.127),half3(.51,.226,.069),step(.31,Hash(cell+83.9)));
                    emission *= lightOn * (.52 + .65 * frost) * (1 - .65*blind);
                    emission += .009 * (.14 + frost) * (1-blind) * sky;
                    shine = .76;
                    specular = .061;
                }
                else if (type==1 || type==10)
                {
                    float2 patch = uv + .04*mottling;
                    half3 mineral = SCAN(_Stucco, patch);
                    half3 flake = SCAN(_Peel, st*.386 + shift);
                    half2 plaster = SCAN(_StuccoN,patch).rg*2-1;
                    half2 flakes = SCAN(_PeelN,st*.386 + shift).rg*2-1;
                    half2 mat = SCAN(_PeelR,st*.386 + shift).rg;
                    half loss = smoothstep(.46,.79,flake.g/(flake.r+.019)+mottling*.21);
                    half damage = saturate(loss + .5*smoothstep(.22,.038,mineral.g) + .09*dirt);
                    float y = p.y-i.center.y;
                    half lower = 1 - smoothstep(1.335,1.34,y + (dirt-.5)*.021 + (mottling-.5)*.031);
                    half3 old = lerp(half3(.043,.112,.094),half3(.061,.107,.099),mottling);
                    if (type==10) old *= half3(.61,.74,.72);
                    half3 original = lerp(albedo,old,lower) * (.49 + 3.38 * flake.g);
                    half3 plasterColor = mineral * half3(.89,.8,.678);
                    albedo = lerp(original,plasterColor,damage*wear) * (.64 + .86*mineral.g);
                    half runs = Noise(float2(st.x*8.12+shift,y*.75)) * .61
                        + Noise(float2(st.x*38+shift,y*1.45))*.39;
                    half mould = smoothstep(.45,.81,runs + .18*mottling) *
                        saturate(.16+smoothstep(1.59,2.88,y) + (1-smoothstep(0,.61,y)));
                    albedo *= (1 - mould*half3(.78,.765,.813)) * (.78+.26*mottling);
                    slope = flakes*.67 + plaster*(.24 + damage*.53);
                    shine = lerp(.12,.48,lower*(1-damage)) * (1-.32*mat.y);
                    occlusion = mat.x * (.48+.52*smoothstep(0,.396,min(y,2.91-y)));
                }
                else if (type==2 || type==8 || type==12)
                {
                    half3 concrete = SCAN(_Slab,st*.202);
                    half water = smoothstep(.56,.648,mottling*.57 + dirt*.17 + .53*concrete.r);
                    if (type==2)
                    {
                        float2 tile = st*.728;
                        half3 glaze = SCAN(_Tile,tile);
                        half2 packed = SCAN(_TileR,tile).rg;
                        slope = (SCAN(_TileN,tile).rg*2-1)*.86;
                        half tone = .90 + .21 * Hash(floor(tile*4));
                        albedo = glaze * half3(2.29,1.939,1.79)*tone*(.68+min(1.22,concrete.g*3.1));
                        occlusion = .63+.37*packed.x;
                        shine = .17 + (1-packed.y)*.57;
                    }
                    else
                    {
                        half2 packed = SCAN(_SlabR,st*.202).rg;
                        slope = (SCAN(_SlabN,st*.202).rg*2-1)*.89;
                        float2 joints = abs(frac((st+float2(.7,.19)) / 3.01)-.5)*3.01;
                        float seam = min(joints.x,joints.y);
                        half seamAO = .57+.43*smoothstep(.004,.032,seam);
                        albedo *= Luminance(concrete)*4.34 * seamAO;
                        albedo *= lerp(half3(.74,.702,.621),half3(1,1,1),mottling);
                        shine = .08 + .36*(1-packed.y);
                        occlusion = packed.x;
                    }
                    water *= .92;
                    albedo *= 1-water*.59;
                    slope *= 1-water*.86;
                    shine = lerp(shine,.94,water);
                    specular += .022*water;
                    half grazing = pow(1-saturate(dot(n,view)),4);
                    emission = half3(.062,.075,.088)*grazing*water*sky;
                }
                else if (type==13)
                {
                    float y = p.y-i.center.y;
                    float2 paper = st*float2(6.7,4.7);
                    float2 cell = frac(paper)-.5;
                    float2 fold = abs(cell);
                    float2 weave = sin(6.283185*cell);
                    half sprig = saturate(1-abs(length(fold*float2(1.47,1))-.298)*24);
                    sprig *= saturate(.3+weave.y*weave.x);
                    half repeatMark = max(sprig,.6*smoothstep(.35,.235,dot(fold,float2(1.4,.64))));
                    half stain = Noise(float2(st.x*8.46,y*1.35));
                    float2 peelUV = st*.491 + shift + float2(.41,.164);
                    half3 peel = SCAN(_Peel,peelUV);
                    half3 glue = SCAN(_Stucco,st*.409+shift);
                    half exposed = smoothstep(.47,.59,.49*mottling+.21*stain+peel.g*.62);
                    half stripe = smoothstep(.004,.012,abs(frac(st.x*1.923)-.5));
                    half mould = saturate(.38*mottling + .63*stain);
                    half edge = saturate(smoothstep(1.78,2.95,y)+1-smoothstep(0,.84,y));
                    albedo *= (1-.358*repeatMark)*(.51+.44*mottling+.27*dirt)*(.63+.37*stripe);
                    albedo = lerp(albedo,glue*half3(.94,.88,.744),exposed*wear);
                    slope = (SCAN(_PeelN,peelUV).rg*2-1)*(.087+.61*exposed);
                    occlusion = (1-0.77*edge*mould) * (.58+.42*smoothstep(.0,.42,min(2.94-y,y)));
                    shine = .151;
                }
                else if (type==14)
                {
                    float2 wood = st;
                    if (abs(n.y)<.64) wood=wood.yx;
                    float strip = floor(wood.y*7.9);
                    float2 joints = abs(frac(float2(wood.x*.635+strip*.371,wood.y*7.9))-.5);
                    float seam = min((.5-joints.x)*12.6,.5-joints.y);
                    half tone = Hash(float2(strip,89.54));
                    half age = Noise(wood*float2(3.21,32.45));
                    half fibre = Noise(wood*float2(5.43,154.84)+age*.57);
                    half scuff = SCAN(_Slab,st*.392).g;
                    albedo *= (.65 + .61*age+.19*fibre) * (.63+.55*tone);
                    albedo *= .44 + .56*smoothstep(.004,.043,seam);
                    albedo = lerp(albedo,half3(.152,.136,.112),smoothstep(.31,.59,scuff)*wear);
                    slope = (SCAN(_SlabN,st*.392).rg*2-1)*.233;
                    slope.y += (fibre-.5)*.045;
                    shine = saturate(.65-.42*wear+.33*fibre);
                    specular = .044;
                }
                else if (type==15)
                {
                    float2 rect = abs((p.xz-i.center.xz)/float2(1.082,1.66));
                    half edge = 1-max(rect.x,rect.y);
                    half band = saturate(1-abs(edge-.121)*18);
                    half border = max(saturate(1-abs(edge-.208)*104),saturate(1-abs(edge-.039)*124));
                    half motif = abs(frac((rect.x+rect.y)*9)-.5);
                    float2 pattern = abs(frac((p.xz-i.center.xz)*3.91+.5)-.5);
                    half thread = abs(length(pattern*float2(1.17,.73))-.302);
                    half ring = abs(rect.x+rect.y*.84-.489);
                    half medallion = abs(rect.x+rect.y*.84-.351);
                    half knot = min(min(thread,.023+ring),medallion);
                    half fill = max(band*smoothstep(.36,.24,motif),border);
                    half threadLine = smoothstep(.048,.019,knot)*step(.209,edge);
                    half3 ochre = half3(.326,.211,.125);
                    albedo = lerp(albedo,half3(.046,.048,.045),smoothstep(.045,.002,edge-.161));
                    albedo = lerp(albedo,ochre,saturate(.91*fill+.62*threadLine));
                    half pressed = SCAN(_Slab,st*.697).r;
                    albedo *= (.41+.61*dirt+.26*mottling)*(.73+.87*pressed);
                    shine = .04;
                    specular = .003;
                }
                else if (type==16)
                {
                    float2 grid = floor(st*float2(413,373));
                    half grain = Hash(grid+fmod(floor(_Time.y*12),79));
                    half row = .74+.26*cos(st.y*862);
                    half scanBand = smoothstep(.051,.0,abs(frac(st.y*1.51+_Time.y*.17)-.5));
                    half halo = saturate(dot(n,view)*1.12);
                    emission = albedo*(.46+grain*.727+.101*scanBand)*row*(.79+.44*halo);
                    albedo *= .19;
                    specular = .078;
                    shine = .78;
                }
                else if (type==3 || type==4 || type==9)
                {
                    float2 iron = st*.792 + shift;
                    half3 rust = SCAN(_Metal,iron);
                    half2 packed = SCAN(_MetalR,iron).rg;
                    half pits = smoothstep(.02,.38,rust.r-rust.b);
                    half blend = saturate(wear * (pits + .12*dirt + smoothstep(.72,.92,mottling)*.49));
                    slope = (SCAN(_MetalN,iron).rg*2-1) * (.214 + .55*blend);
                    if (type==9)
                    {
                        albedo *= .78 + .31*dirt;
                        slope *= .39;
                    }
                    else if (type==4)
                    {
                        albedo *= .55 + .31*dirt + .5*rust.g;
                        half3 reflection = lerp(half3(.061,.093,.13),half3(.417,.173,.069),_Heat);
                        emission = reflection * (.15+.23*dirt+.17*mottling)*sky;
                        shine = .61;
                        specular = .052;
                    }
                    else
                    {
                        albedo = lerp(albedo*(.62 + .59*rust.g + .27*dirt),rust*.79,blend);
                        shine = .55 - .37 * blend;
                        specular = lerp(.072,.025,blend);
                    }
                    occlusion = .65 + .35*packed.x;
                }
                else
                {
                    half3 mineral = SCAN(_Stucco,uv);
                    half2 packed = SCAN(_StuccoR,uv).rg;
                    half3 slab = SCAN(_Slab,st*.231);
                    half stain = saturate(1.45*mineral.g+.27*mottling+.21*slab.r);
                    albedo *= .35+stain*.84;
                    slope = (SCAN(_StuccoN,uv).rg*2-1)*.8;
                    shine = .13 + (1-packed.y)*.31;
                    occlusion = packed.x;
                    if (type==6)
                    {
                        float y = (p.y-i.center.y)/2.82;
                        half drips = Noise(float2(st.x*2.7+shift,y*.86));
                        half grime = (1-smoothstep(.0,.48,frac(y))) * (.25 + .77*drips);
                        albedo *= (.74+.39*mottling)*(1-grime*.72);
                        albedo *= lerp(half3(.69,.735,.77),half3(1,1,1),Hash(floor(y)+i.center.xz));
                    }
                }
                n = normalize(n + u*slope.x + v*slope.y);
                half hemi = saturate(n.y*.52+.48);
                half3 ambient = lerp(half3(.039,.042,.049),half3(.197,.254,.32),hemi);
                ambient = lerp(ambient,lerp(half3(.092,.066,.059),half3(.22,.245,.31),hemi),_Heat);
                ambient *= .16 + .84*sky;
                half3 radiance = albedo * ambient;
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                radiance += Response(n,view,albedo,shine,specular,sun) * saturate(sky) * .843;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    #if USE_CLUSTER_LIGHT_LOOP
                        InputData inputData = (InputData)0;
                        inputData.positionWS = p;
                        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalLight(lightIndex, p, half4(1,1,1,1));
                        radiance += Response(n,view,albedo,shine,specular,lamp) * .718;
                    LIGHT_LOOP_END
                #endif
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip));
                    occlusion *= ao.indirectAmbientOcclusion;
                #endif
                half edge = pow(1-saturate(dot(n,view)),2);
                emission += _Ink.rgb * _Weight * (.023+edge*.49);
                half3 result = radiance * occlusion + emission;
                return half4(lerp(result,MixFog(result,i.fog),saturate(sky*2.35)),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex Depth
            #pragma fragment Mask
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct DepthVertex
            {
                float3 pos:POSITION;
                float3 normal:NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            float4 Depth(DepthVertex v):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p=TransformObjectToWorld(v.pos);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 dir=normalize(_LightPosition-p);
                #else
                    float3 dir=_LightDirection;
                #endif
                float3 q=ApplyShadowBias(p,TransformObjectToWorldNormal(v.normal),dir);
                return ApplyShadowClamping(TransformWorldToHClip(q));
            }
            half4 Mask():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Depth
            #pragma fragment Mask
            #pragma multi_compile_instancing
            struct DepthVertex
            {
                float3 pos:POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            float4 Depth(DepthVertex v):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return TransformObjectToHClip(v.pos);
            }
            half4 Mask():SV_Target {return 0;}
            ENDHLSL
        }
    }
}
