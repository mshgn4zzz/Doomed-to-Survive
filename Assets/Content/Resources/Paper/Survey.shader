Shader "Landing/Folded floor plan"
{
    Properties
    {
        [PerRendererData] _MainTex("Paper fibres", 2D) = "white" {}
        _Ink("Field notes", 2D) = "black" {}
        _Window("Plot origin and scale", Vector) = (0,0,32,1)
        _Survey("Player location and angle", Vector) = (0,0,0,0)
        _Atlas("Sample region", Vector) = (0,0,1,1)
        _Draw("Pen pressure", Range(0,1)) = 1
        _Shadow("Cast edge", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"
               "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest [unity_GUIZTestMode]
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Sheet
            #pragma fragment Sketch
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Window;
                float4 _Survey;
                float4 _Atlas;
                float4 _LeftThumb;
                float4 _RightThumb;
                float _Draw;
                float _Shadow;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_Ink);
            SAMPLER(sampler_Ink);

            struct PrintVertex
            {
                float4 position : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
            };

            struct Fold
            {
                float4 position : SV_POSITION;
                float4 shade : COLOR;
                float2 uv : TEXCOORD0;
                float2 sheet : TEXCOORD1;
            };

            Fold Sheet(PrintVertex input)
            {
                Fold output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.shade = input.color;
                output.uv = input.uv;
                output.sheet = input.local;
                return output;
            }

            float Hash(float2 p)
            {
                float3 n = frac(float3(p.xyx) * float3(.1031, .11369, .13787));
                n += dot(n, n.yzx + 19.19);
                return frac((n.x + n.y) * n.z);
            }

            float Tooth(float2 p)
            {
                float2 tile = floor(p);
                float2 w = smoothstep(0., 1., frac(p));
                float a = lerp(Hash(tile), Hash(tile + float2(1,0)), w.x);
                float b = lerp(Hash(tile + float2(0,1)), Hash(tile + float2(1,1)), w.x);
                return lerp(a, b, w.y);
            }

            float Stroke(float2 p, float2 a, float2 b, float radius)
            {
                float2 v = b - a;
                float2 d = p - a;
                float span = length(d - v * saturate(dot(d,v) / max(.001, dot(v,v))));
                return saturate(radius + .714 - span);
            }

            float Rim(float2 p, float2 extent, float thick)
            {
                float2 d = abs(p) - extent;
                return saturate(thick + .65 - abs(max(d.x, d.y)));
            }

            float GridLine(float2 grid, float scale, float width)
            {
                float2 tent = abs(frac(grid + .5) - .5) * scale;
                return saturate(width + .7 - min(tent.x, tent.y));
            }

            float InkArrow(float2 p, float width)
            {
                float d = max(abs(p.x) - (15.5 - p.y) * .417, -p.y - 5.2 - abs(p.x) * .52);
                return saturate(.72 - d + width);
            }

            float TrailDistance(uint start, uint right, uint top, float2 offset)
            {
                float distance = 4;
                if (start & 1u) distance = offset.y;
                if (start & 2u) distance = min(distance, offset.x);
                if (right & 2u) distance = min(distance, 1 - offset.x);
                if (top & 1u) distance = min(distance, 1 - offset.y);
                if (start & 4u) distance = min(distance, abs(offset.x - offset.y) * .707107);
                if (start & 8u) distance = min(distance, abs(offset.x + offset.y - 1) * .707107);
                return distance;
            }

            float Trail(float2 metres, float2 smear, float scale, float coverage)
            {
                UNITY_BRANCH if (coverage < .00002)
                    return 0;

                float cells = _Atlas.z / _Atlas.w;
                float2 chartPoint = (metres - _Atlas.xy + smear * .63 / scale) * cells - .5;
                int2 slot = int2(floor(chartPoint));
                float2 offset = frac(chartPoint);
                uint start = (uint)round(LOAD_TEXTURE2D(_Ink, slot).a * 255);
                uint right = (uint)round(LOAD_TEXTURE2D(_Ink, slot + int2(1,0)).a * 255);
                uint top = (uint)round(LOAD_TEXTURE2D(_Ink, slot + int2(0,1)).a * 255);
                float pitch = scale / cells;
                float all = TrailDistance(start, right, top, offset) * pitch;
                float recent = TrailDistance(start >> 4, right >> 4, top >> 4, offset) * pitch;
                float pressure = smoothstep(.16, .29, frac(metres.x * 1.16 + metres.y * .892));
                float thin = (1 - smoothstep(.18, 1.21, all)) * .373;
                float fresh = (1 - smoothstep(.54, 1.62, recent)) * .814;
                return max(thin, fresh) * (.44 + .56 * pressure);
            }

            float3 PrintPlan(float3 fibre, float2 p, float2 smear, float grain)
            {
                const float3 Pencil = float3(.018,.062,.066);
                const float3 Blue = float3(.017,.095,.193);
                const float3 Brick = float3(.417,.029,.012);
                float2 field = p - float2(-116, -6);
                float2 paper = field + smear * .31;
                float2 extent = float2(423,282);
                float side = max(abs(field.x) - extent.x, abs(field.y) - extent.y);
                float3 result = fibre;
                float press = .82 + grain * .18;
                float frame = Rim(paper, extent + 6, 1.16) + Rim(paper, extent, .5);
                frame += Rim(p - float2(440,258) + smear * .4, float2(96,44), 1.1);
                frame += Rim(p - float2(440,258) - smear * .24, float2(91,39), .42);
                result = lerp(result, Pencil, saturate(frame) * .746 * press);

                float divider = Stroke(p, float2(-549,309), float2(314,309), .8);
                divider += Stroke(p, float2(347,127), float2(536,127), .65);
                divider += Stroke(p, float2(347,-135), float2(536,-135), .65);
                result = lerp(result, Pencil, saturate(divider) * .72);

                float2 north = p - float2(438,-213);
                float rose = Stroke(north, float2(-37,0), float2(37,0), .73);
                rose += Stroke(north, float2(0,-36), float2(0,37), 1.1);
                rose += saturate(1.37 - abs(length(north) - 25.3));
                rose += saturate(1 - abs(length(north) - 28.7)) * .58;
                rose += Stroke(north, float2(0,-32), float2(7,-7), .86);
                rose += Stroke(north, float2(0,-32), float2(-7,-7), .86);
                result = lerp(result, Pencil, saturate(rose) * press * .9);
                float barb = max(abs(north.x) - (38 - north.y) * .217, -north.y + 6 - abs(north.x) * .73);
                result = lerp(result, Brick, saturate(.72 - barb) * press);

                float2 key = p - float2(365,82);
                result = lerp(result, Brick, InkArrow(key,0) * press);
                float path = abs(key.y + 56 - 2.4*sin(key.x*.245 + .17)) - 1.64;
                float dotted = saturate(.9-path) * step(abs(key.x),13.1) * step(.13,frac(key.x*.13));
                result = lerp(result, Brick, dotted * press);
                float2 block = key + float2(0,111);
                float hatch = step(abs(block.x),13) * step(abs(block.y),7);
                result = lerp(result, Pencil, hatch * press * (.77 + .21*sin(block.x - block.y)));
                block.y += 53;
                float flight = Rim(block,float2(11,10),.73);
                flight += saturate(1.42-abs(frac(block.y*.21+.5)-.5)*4.76)*step(abs(block.x),10.5)*step(abs(block.y),8);
                result = lerp(result, Pencil, saturate(flight) * press);
                if (side > .0)
                    return result;

                float scale = _Window.z;
                float2 metres = _Window.xy + field / scale;
                float2 cell = (metres - _Atlas.xy) * _Atlas.z + (smear * 1.45 + (grain-.5)*.51) * _Atlas.z / scale;
                float4 ink = SAMPLE_TEXTURE2D(_Ink, sampler_Ink, cell);
                float2 delta = _Atlas.ww;
                float4 left = SAMPLE_TEXTURE2D(_Ink,sampler_Ink,cell-float2(delta.x,0));
                float4 right = SAMPLE_TEXTURE2D(_Ink,sampler_Ink,cell+float2(delta.x,0));
                float4 above = SAMPLE_TEXTURE2D(_Ink,sampler_Ink,cell+float2(0,delta.y));
                float4 below = SAMPLE_TEXTURE2D(_Ink,sampler_Ink,cell-float2(0,delta.y));
                float4 neighbourhood = max(max(left, right),max(above,below));
                float2 ruling = (metres + smear * .005);
                float grid = GridLine(ruling, scale, .276);
                float primary = GridLine(ruling / 5, scale * 5, .47);
                result = lerp(result, float3(.029,.186,.224), (grid * .106 + primary*.11) * press);
                float graph = Tooth(ruling * 3.2);
                float4 crisp = (left + right + above + below + ink * 4) * .125;
                float water = smoothstep(.081,.92,crisp.r);
                float y = .18 * graph + .11 * grain;
                result = lerp(result, float3(.239,.486,.46), water * (.35+y));
                float unknown = smoothstep(.01,.76,neighbourhood.r - ink.r);
                result = lerp(result, Blue, unknown * (.19 + .18*y));

                float wall = max(ink.g, crisp.g);
                float exterior = max(neighbourhood.g - ink.g, 0);
                float base = smoothstep(.13,.41,wall);
                float solid = smoothstep(.555,.74,wall);
                float grooves = saturate(.46 + sin((paper.x+paper.y) * 1.13 + 1.2*smear.y));
                result = lerp(result, Pencil, saturate(exterior*1.12 + base*.66) * .78 * press);
                result = lerp(result, Blue, base * (.14 + .37*grooves) * press);
                result = lerp(result, Pencil * .61, solid * (.94 + .046*grooves) * (.8 + .2*press));
                float steps = smoothstep(.39,.72,ink.b);
                float stair = abs(frac((metres.y + .008*smear.y)/.31 + .5) - .5) * scale * .31;
                float stepLine = saturate(1.46 - stair);
                result = lerp(result, Pencil, steps * (.177 + .78*stepLine) * press);

                float trace = Trail(metres, smear, scale, ink.a + neighbourhood.a);
                result = lerp(result, float3(.322, .046, .021), trace * (.82 + press * .18));

                float2 player = (metres - _Survey.xy) * scale + smear * .37;
                float2 oriented = float2(dot(player,float2(_Survey.w,-_Survey.z)), dot(player,_Survey.zw));
                float ring = saturate(1.82 - abs(length(player)-19.3)) * .44;
                result = lerp(result, Brick, ring);
                result = lerp(result, float3(.959,.829,.586), InkArrow(oriented,2.1));
                result = lerp(result, Brick, InkArrow(oriented,.16)*.98);
                return result;
            }

            half HandShade(float2 page, float4 finger)
            {
                float2 axis = finger.zw - finger.xy;
                float2 local = page - finger.xy + float2(-3,9);
                float t = saturate(dot(local,axis) / max(.001, dot(axis,axis)));
                float distance = length(local - axis * t);
                float inner = .24 * (1 - smoothstep(13, 30 + 18*t, distance));
                float soft = .18 * (1 - smoothstep(8, 49 + 21*t, distance));
                return 1 - inner - soft;
            }

            half4 Sketch(Fold i) : SV_Target
            {
                float4 paper = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (_Shadow > .5)
                    return half4(.008,.003,.001,paper.a * .58);
                float2 p = (i.uv - .5) * float2(1240,798);
                float2 smear = float2(Tooth(p*.112), Tooth(p*.121 + 29.7)) - .5;
                float grain = Hash(floor(p*1.24));
                float3 ink = PrintPlan(paper.rgb, p, smear, grain);
                float edge = smoothstep(.26,.66,length((i.uv - .5) * float2(.94,1.19)));
                float aged = 1.03 - edge * .185;
                float3 colour = lerp(paper.rgb, ink, _Draw) * i.shade.rgb * aged;
                colour *= HandShade(i.sheet, _LeftThumb) * HandShade(i.sheet, _RightThumb);
                return half4(colour,paper.a * i.shade.a);
            }
            ENDHLSL
        }
    }
}
