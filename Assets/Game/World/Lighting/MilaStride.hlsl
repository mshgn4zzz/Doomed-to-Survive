#ifndef LANDING_MILA_STRIDE_INCLUDED
#define LANDING_MILA_STRIDE_INCLUDED

// Work in units of standing height. The same displacement drives the art,
// the shoe contact on the floor and the mesh seen only by shadow cameras.
float2 FlinchOffset(float y, float4 pulse)
{
    float spine = smoothstep(.19,.727,y);
    float head = smoothstep(.66,.911,y);
    float chest = spine * (1 - .5 * head);
    float2 shift = pulse.xy * (spine + head * .56);
    shift.y += pulse.z * chest;
    shift.x -= pulse.w * (head - chest * .36);
    return shift;
}

float3 StanceOffset(float2 p, float4 stance, float2 heading)
{
    float y = p.y;
    float low = stance.w < .86 || (stance.w > 2.5 && stance.w < 3.5) ? 1 : 0;
    float shoulder = smoothstep(.474 - .18 * low, .704 - .13 * low, y);
    if (stance.w > 3.5)
    {
        float reach = saturate((p.x - .151) / .139) * smoothstep(.489, .639, y);
        float2 sway = heading * (stance.x * shoulder);
        return float3(sway.x, stance.y * shoulder + stance.z * reach, sway.y);
    }
    float face = smoothstep(.725 - .137 * low, .89 - .076 * low, y);
    float2 offset = heading * (stance.x * shoulder + stance.z * face);
    return float3(offset.x, stance.y * shoulder - stance.z * face * .52, offset.y);
}

float StepWidthAtBearing(float2 heading, float2 eye, float frame)
{
    float front = smoothstep(.64, .998, abs(dot(heading, eye)));
    return (frame < 2 ? .027 : -.027) * front;
}

float SlideFoot(float4 stride)
{
    return (.5 - frac(stride.x)) * (stride.y > 1.5 ? .178 : .149);
}

float3 StrideOffset(float3 p, float4 stride, float2 heading, float2 right, bool volume)
{
    float frame = floor(stride.x);
    float beat = (stride.x - .5) * 1.57079633;
    float sway = sin(beat);
    float phase = cos(beat);
    float bounce = sway * sway;
    bool low = stride.y > 2.5;
    bool run = stride.y > 1.5 && !low;
    float profile = dot(heading, right);
    float across = dot(float2(-heading.y, heading.x), right);
    float2 lateral = float2(-heading.y, heading.x);
    float upper = smoothstep(.34,.72,p.y);
    float hair = smoothstep(.77, .98, p.y);
    float ankle = 1 - smoothstep(.103,.352,p.y);
    float knee = 1 - smoothstep(.19,.475,p.y);
    float2 offset = lateral * ((low ? .022 : .008) * sway * smoothstep(.20,.42,p.y));
    float lift = (.012 * bounce - .004) * upper;
    offset += lateral * (hair * (.009 * phase + .004 * sway));
    float side = sign(volume ? 1 : across);
    float contact = SlideFoot(stride);
    float skip = 0;
    float toe = 0;

    if (low && (volume || stride.z != 2))
    {
        float lead = side * (2 * smoothstep(-.097, .097, p.x) - 1);
        float reach = volume ? .073 : lerp(.018,.056,pow(saturate(abs(across)),7));
        float boot = 1 - smoothstep(.079,.264,p.y);
        toe = lead * phase * reach * boot;
        skip = max(0,lead * sway) * .036 * ankle;
        offset += heading * ((.072 + .009 * sway) * upper - .012 * knee);
        lift += .022 * smoothstep(.151,.43,p.y) + .008 * bounce * upper;
        lift -= .007 * lead * phase * (knee - ankle);
    }
    else
    {
        float leg = 1;
        if (volume)
        {
            leg = p.z < -.068 || p.y < .13 ? 1 : .24;
        }
        else if (stride.z == 2 || stride.z == 1 || stride.z == 3)
        {
            float reach = p.x * sign(profile);
            leg = lerp(.28, 1, smoothstep(-.133, .091,reach));
            if (fmod(frame, 2) > .5)
                leg = 1;
        }
        toe = knee * contact * leg;
        lift += .009 * bounce * (knee-ankle);

        if (run)
        {
            if (volume || stride.z != 2)
            {
                offset += heading * (.133 * smoothstep(.32,.91,p.y));
                lift -= upper * .027;
            }
            float flight = max(0, 1 - bounce * 1.67);
            lift += flight * .027 - .009 * upper * bounce;
        }
    }

    offset += heading * toe;
    return float3(offset.x, lift + skip, offset.y);
}
#endif
