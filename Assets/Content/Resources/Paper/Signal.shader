Shader "Landing/Warning ink"
{
    Properties
    {
        _Front("Front", Float) = 0
        _IsWave("Pulse", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Draw
            #pragma fragment Ink
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Front;
                float _IsWave;
            CBUFFER_END

            struct Stroke
            {
                float4 clip : SV_POSITION;
                float2 pos : TEXCOORD0;
            };

            Stroke Draw(float3 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Stroke o;
                o.clip = TransformObjectToHClip(vertex);
                o.pos = lerp(uv, vertex.xz, _IsWave);
                return o;
            }

            float grit(float2 p)
            {
                float3 f = frac(float3(p.xyx) * float3(.1331, .1535, .177));
                f += dot(f, f.yzx+19.19);
                return frac((f.x + f.y) * f.z);
            }

            float dust(float2 p)
            {
                float2 k = floor(p);
                float2 t = frac(p);
                t = t*t*(3-2*t);
                return lerp(lerp(grit(k), grit(k+float2(1,0)), t.x),
                    lerp(grit(k+float2(0,1)), grit(k+1), t.x), t.y);
            }

            half4 Ink(Stroke i) : SV_Target
            {
                float2 p = i.pos;
                float aa = clamp(fwidth(length(p)) * .45, .004, .048);
                float smear = dust(p * 7.5) * .68 + dust(p * 24.9) * .32;
                const half3 stain = half3(.068, .003, .003);
                const half3 rust = half3(.59, .079, .032);
                const half3 cinder = half3(1.73, .514, .166);
                if (_IsWave > .5)
                {
                    float d = _Front - length(p);
                    float edge = d + (smear-.6) * .112;
                    float m = abs(edge-.074);
                    float wake = saturate(1 - abs(edge-.3)*2.12);
                    float smoke = smoothstep(.166, .78, wake * smear * 1.44);
                    float thread = 1 - smoothstep(.005, .044 + aa, m);
                    float wall = 1 - smoothstep(.035, .145 + aa, m);
                    float after = 1 - smoothstep(.007, .063 + aa, abs(d-.465-.14*smear));
                    float intensity = thread + after * smear * .68;
                    half3 col = lerp(stain, rust, saturate(smoke+wall*.87));
                    col = lerp(col, cinder, saturate(intensity*(.63+smear)));
                    float alpha = saturate(smoke*.5 + wall*.82 + after*smear);
                    return half4(col,alpha);
                }

                float progress = saturate(_Front);
                float y = p.y;
                float side = abs(p.x);
                float torn = (dust(float2(p.x*24, y*3))-.57)*.065;
                float edge = abs(side-.913+torn);
                float bristles = dust(float2(p.x*41, y*1.17));
                float core = 1-smoothstep(.008,.045+aa,edge);
                float track = saturate(.8-abs(side-.72)*1.13) * bristles;
                float score = 1-smoothstep(.017,.071+aa,abs(side-.685+.179*smear));
                float glint = saturate(1-abs(y - progress*9.5+smear*.32)*1.2);
                half3 col = lerp(stain,rust,saturate(track*1.42+score*.35+core));
                col = lerp(col,cinder,core*(.41+progress*.21+glint*.38));
                float tail = smoothstep(-.24,.12,y-max(0,_Front-1)*9.1);
                float alpha = (.036+track*.44+score*.22+core*.79) * (.79+.47*progress) * tail;
                return half4(col, saturate(alpha)*(.59+smear*.46));
            }
            ENDHLSL
        }
    }
}
