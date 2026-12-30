#ifndef LANDING_MILA_FEET_INCLUDED
#define LANDING_MILA_FEET_INCLUDED

bool IsBootProfile()
{
    return _Footing.x > 0 && abs(_Footing.y) < .6;
}

bool IsObliqueSquat()
{
    return _LegFit.x < .25 && _Footing.y != 0;
}

float ProfileBlend()
{
    return _LegFit.x < .25 ? .143 : .272;
}

float BootCoverage(float2 uv)
{
    float2 pixel = uv * float2(_Ankles.y, 1) * 500;
    float x = pixel.x;
    float y = pixel.y;
    if (_Footing.y > 0)
    {
        float toe = 160 - 28.5 * smoothstep(16, 51, y);
        float ridge = toe + 13.5 * smoothstep(55, 85, y);
        return 1 - smoothstep(ridge - .7, ridge + .7, x);
    }
    float back = 89 + .248 * max(0,y-18) + 10 * smoothstep(65,84,y);
    return smoothstep(back-.76,back+.76,x);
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
    if (IsObliqueSquat())
    {
        if (ProfileSide(uv.y) > 0)
            local -= sign(_Footing.y) * .114;
    }
    else if (_Footing.y != 0)
    {
        float rear = _Footing.y < 0 ? 1 : 0;
        float level = ProfileHeight(uv.y);
        float lane = .023 + .006 * rear + .007 * smoothstep(.282,.364,level);
        float centre = .005 - .016 * rear;
        local -= (lane * ProfileSide(uv.y) * sign(_Footing.y) + centre) * smoothstep(.123,.236,level);
    }
    else if (_LegFit.y < 1)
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
    float2 blend = IsObliqueSquat() ? float2(.075,.176) : float2(.118,_LegFit.x);
    return lerp(boot, join, smoothstep(blend.x, blend.y, boot.y));
}

bool IsRearGuard()
{
    return _Footing.x > .087 && _Footing.y < -.9 && _Ankles.y < .05;
}

float3 PlantFeet(float2 local, float2 eye, float2 heading, float relief, out float laneSide)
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
    if (abs(facing) < 1)
    {
        band = lerp(band, .056, support);
    }
    float join = smoothstep(.142, .282, local.y);
    band = lerp(band, .064, join);
    centre = lerp(centre, middle * .58, join);
    if (halfSpan > .087)
    {
        float notch = smoothstep(.162,.314,local.y);
        float lane = middle;
        if (IsRearGuard())
        {
            lane += .0215 * (1-smoothstep(.06,.099,local.y));
            lane += .029 * notch;
        }
        else
        {
            lane = lerp(middle,middle*.516,notch);
        }
        centre = lane;
        band = lerp(.003,.058,smoothstep(.161,.38,local.y));
    }
    laneSide = local.x < centre ? -1 : 1;
    float rightLeg = smoothstep(centre - band, centre + band, local.x);
    if (IsRearGuard())
        rightLeg = lerp(laneSide * .5 + .5, rightLeg, smoothstep(.123,.217,local.y));
    float2 anchor = lerp(_Ankles.xz, _Ankles.yw, rightLeg);
    float side = (2 * rightLeg - 1) * sign(facing) * mirror;
    float2 heel = lateral * (halfSpan * side) + heading * _Footing.w;
    float width = local.x - anchor.x;
    float height = anchor.y;
    if (abs(facing) < 1)
    {
        float angle = abs(dot(heading,eye));
        float hold = .48 * (1 - smoothstep(.087,.223,local.y));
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
