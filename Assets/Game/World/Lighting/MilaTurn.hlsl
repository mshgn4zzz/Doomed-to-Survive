#ifndef LANDING_MILA_TURN_INCLUDED
#define LANDING_MILA_TURN_INCLUDED

TEXTURE2D(_MilaBend);
SAMPLER(sampler_MilaBend);

float2 TurnOffset(float2 p, float sine, float frequency)
{
    float flipX = _MilaGrid.w < 0 ? -1 : 1;
    float angle = clamp(asin(clamp(sine, -.53, .53)) * frequency * flipX, -.585, .585);
    float2 uv = _MilaGrid.xy + saturate(p) * abs(_MilaGrid.zw);
    float4 grid = SAMPLE_TEXTURE2D_LOD(_MilaBend, sampler_MilaBend, uv, 0) * 255 - 128;
    float2 step = angle < 0 ? grid.rg : grid.ba;
    return step * float2(.001 * flipX, .0005) * abs(angle);
}

#endif
