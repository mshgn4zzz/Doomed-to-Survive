#ifndef LANDING_THREAT_PULSE_INCLUDED
#define LANDING_THREAT_PULSE_INCLUDED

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

#endif
