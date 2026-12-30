#ifndef LANDING_MILA_FEET_INCLUDED
#define LANDING_MILA_FEET_INCLUDED

bool IsBootProfile()
{
    return _Footing.x > 0 && _Footing.y == 0;
}

float ProfileSide(float row)
{
    return row < _LegFit.x * .488 ? 1 : -1;
}

float ProfileHeight(float row)
{
    float grid = row * 96;
    float split = _LegFit.x * 48;
    return saturate(max(1 - grid / (split - 1), grid / split - 1)) * _LegFit.x;
}

float ProfileX(float2 uv)
{
    float local = uv.x * _Ankles.y - _Ankles.x;
    float fit = smoothstep(.169, .321, ProfileHeight(uv.y));
    if (_LegFit.y < 1)
    {
        float level = ProfileHeight(uv.y);
        float lane = smoothstep(.07, .228, level) * (1 - smoothstep(.291, .43, level));
        local = lerp(local, local * .571 + .013, smoothstep(.155, .419, level));
        local -= ProfileSide(uv.y) * .014 * lane;
    }
    else if (_Footing.x > .08)
    {
        float outer = local * .956 + .0102;
        float inner = local - .021;
        local = lerp(local, uv.y < .183 ? inner : outer, fit);
    }
    return local;
}

float2 ProfileUV(float2 uv)
{
    return float2((ProfileX(uv) + _Ankles.z) * _Ankles.w, ProfileHeight(uv.y));
}

float3 ProfileLeg(float2 uv, float2 eye, float2 heading, float3 body)
{
    float2 lateral = float2(-heading.y, heading.x);
    float2 right = float2(-eye.y, eye.x);
    float x = (uv.x * _Ankles.y - _Ankles.x) * _Footing.z;
    x *= _LegFit.y;
    float3 join = float3(right.x * x, uv.y, right.y * x);
    if (uv.y > _LegFit.x + .00001)
        return lerp(join, body, smoothstep(_LegFit.x,_LegFit.x + .082,uv.y));

    float side = ProfileSide(uv.y);
    float2 heel = lateral * (_Footing.x * side * _Footing.z) + heading * _Footing.w;
    float3 boot;
    boot.xz = heel + right * (ProfileX(uv) + _LegFit.z) * _Footing.z;
    boot.y = ProfileHeight(uv.y);
    join.y = boot.y;
    return lerp(boot, join, smoothstep(.118, _LegFit.x, boot.y));
}

float3 StepForward(float2 uv, float2 eye, float2 heading)
{
    float2 lateral = float2(-heading.y, heading.x);
    float2 right = float2(-eye.y, eye.x);
    float x = uv.x * _Footing.y - _Footing.w;
    float support = smoothstep(-.037,.044,x);
    if (_MilaStride.z == 0) support = 1;
    if (_MilaStride.z == 4) support = 0;
    float2 anchor = lerp(_Ankles.xz, _Ankles.yw, support);
    float spread = StepWidthAtBearing(heading, eye, _MilaStride.x);
    float2 travel = -heading * _Footing.x + lateral * spread;
    float3 foot;
    foot.xz = (support * 2 - 1) * travel + right * ((x - anchor.x) * _Footing.z);
    foot.y = uv.y + (.006 - anchor.y) * (1 - smoothstep(.016,.262,uv.y));
    return foot;
}

float3 PlantFeet(float2 local, float2 eye, float2 heading, float relief)
{
    float2 lateral = float2(-heading.y, heading.x);
    float2 right = float2(-eye.y, eye.x);
    float halfSpan = _Footing.x;
    float facing = _Footing.y;
    float mirror = _Footing.z;
    float middle = (_Ankles.x + _Ankles.y) * .5;
    float centre = middle;
    float band = clamp((_Ankles.y - _Ankles.x) * .085, .004, .021);
    float support = 1 - smoothstep(.032, .188, local.y);
    if (facing < -.99 && _Ankles.y < .05)
    {
        centre += .02 * (1 - smoothstep(.051,.12,local.y));
        band = .003;
    }
    if (abs(facing) < 1)
    {
        band = lerp(band, .056, support);
    }
    float join = smoothstep(.142, .282, local.y);
    band = lerp(band, .064, join);
    centre = lerp(centre, middle * .58, join);
    float rightLeg = smoothstep(centre - band, centre + band, local.x);
    float2 anchor = lerp(_Ankles.xz, _Ankles.yw, rightLeg);
    float side = (2 * rightLeg - 1) * sign(facing) * mirror;
    float2 heel = lateral * (halfSpan * side) + heading * _Footing.w;
    float width = local.x - anchor.x;
    float height = anchor.y;
    if (abs(facing) < 1)
    {
        float angle = abs(dot(heading,eye));
        float together = abs(facing) < .6 ? .82 : .48;
        float hold = together * (1 - smoothstep(.087,.223,local.y));
        float2 hinge = heading * _Footing.w - lateral * halfSpan * mirror * (.88 - angle);
        float2 shift = right * (anchor.x - middle) * mirror;
        heel = lerp(heel, hinge + shift, hold);
        height = lerp(height, .004, hold);
    }
    float depth = relief * .19 * smoothstep(.032, .15, local.y);
    float3 foot;
    foot.xz = heel + right * width * mirror + eye * depth;
    foot.y = local.y + (.0035 - height) * (1 - smoothstep(.012,.205,local.y));
    return foot;
}

#endif
