#ifndef LANDING_MILA_STRIDE_INCLUDED
#define LANDING_MILA_STRIDE_INCLUDED

float3 PortraitPoint(float3 position, float4 collar)
{
    if (collar.z == 0 || position.y <= collar.w) return position;
    float scale = collar.z * smoothstep(collar.w, collar.y, position.y);
    return position + (position - float3(collar.xy,0)) * scale;
}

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
    float face = smoothstep(.562 - .118 * low, .752 - .132 * low, y);
    float2 offset = heading * (stance.x * shoulder + stance.z * face);
    return float3(offset.x, stance.y * shoulder - stance.z * face * .52, offset.y);
}

#endif
