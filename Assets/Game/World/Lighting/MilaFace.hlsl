#ifndef LANDING_MILA_FACE_INCLUDED
#define LANDING_MILA_FACE_INCLUDED

float2 ToIris(Varyings i)
{
    float2 at = float2(i.frameUV.x, 1 - i.frameUV.y) * _MilaBody.xy;
    float2 pupil = at.x < (_MilaPupils.x + _MilaPupils.z) * .5 ? _MilaPupils.xy : _MilaPupils.zw;
    return at - pupil;
}

half3 IrisLight(Varyings i, half3 halfway, half incidence)
{
    float energy = 0;
    UNITY_BRANCH if (_MilaPupils.x > 0 && i.frameUV.y >= .74)
    {
        float2 delta = ToIris(i);

        delta /= max(_MilaBody.z, .001);
        float2 local = float2(dot(halfway, i.rightAndFrame.xyz) * i.normalSign.x, -halfway.y);
        float2 fleck = delta - local * .83;
        energy = 1 - smoothstep(.012,.097,dot(fleck,fleck));
        energy *= saturate((incidence + .06)*1.8);
    }
    return half3(.39,.335,.283) * energy;
}

#endif
