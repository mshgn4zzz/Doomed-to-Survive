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
    bool animated = _MilaFace.z > 0;
    float energy = 0;
    UNITY_BRANCH if (_MilaPupils.x > 0 && i.frameUV.y >= .74 && (!animated || _MilaMood.w <= .9))
    {
        float2 delta = ToIris(i);
        if (animated)
        {
            delta -= _MilaGlance.xy;
            delta.y -= 2.4 * _MilaMood.w;
        }

        delta /= max(_MilaBody.z, .001);
        float2 local = float2(dot(halfway, i.rightAndFrame.xyz) * i.normalSign.x, -halfway.y);
        float2 fleck = delta - local * .83;
        energy = 1 - smoothstep(.012,.097,dot(fleck,fleck));
        energy *= saturate((incidence + .06)*1.8);
        if (animated)
            energy *= 1 - .9 * max(0, _MilaMood.w);
    }
    return half3(.39,.335,.283) * energy;
}

half3 ReadFocus(Varyings i, half3 original)
{
    float2 at = float2(i.frameUV.x, 1 - i.frameUV.y) * _MilaBody.xy;
    float2 p = (at - _MilaIntent.xy) / _MilaIntent.z;
    float2 iris = ToIris(i) / _MilaBody.z;
    float lids = 1 - smoothstep(.95,1.67,abs(iris.y+.7));
    float inner = iris.x * (at.x > _MilaIntent.x ? -1 : 1);
    float browY = 1 - smoothstep(.53,1.33,abs(iris.y + 2.67));
    float brow = .39 * browY * smoothstep(-1.32,.93,inner);
    float pinch = .19 * lids * saturate(.4-iris.y);
    float eye = (brow + pinch) * (1-smoothstep(1.47,2.52,abs(iris.x)));
    float lip = clamp(.24 - .56 * p.x * p.x,-.4,.24);
    float region = 1-smoothstep(1.07,1.52,abs(p.x));
    if (_MilaIntent.w > .5)
    {
        region = smoothstep(-.61,-.12,p.x) * (1-smoothstep(.72,1.02,p.x));
        lip = .38 - .55 * p.x;
    }
    float shift = region * lip * (1-smoothstep(.42,.9,abs(p.y))) * _MilaIntent.z - eye * _MilaBody.z;
    if (abs(shift) < .02) return original;
    float stepY = shift * (_SpriteRect.w - _SpriteRect.y) / _MilaBody.y;
    return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv - float2(0,stepY)).rgb * i.tint.rgb;
}

half3 ReadReaction(Varyings i, float2 p)
{
    // These are drawings at an angle with an already open mouth. Preserve
    // the artist's lip line, the shape of the teeth and the head tilt.
    float2 axis = _MilaSpeechPlane.xy;
    float2 down = float2(-axis.y,axis.x);
    float h = _MilaSpeechPlane.z;
    float opening = lerp(_MilaSpeechPlane.w, 1.14, _MilaMood.z);
    float x = dot(p,axis);
    float y = dot(p,down);
    float edge = 1 - smoothstep(7.6,11.9,abs(x));
    if (h > 7)
        edge = 1 - smoothstep(10.3,15.2,abs(x));
    float inner = min(abs(y) / opening,h);
    float outer = saturate((abs(y)-h*opening)/(h*(1.85-opening)));
    float src = (inner + outer*h*.85) * sign(y);
    float2 uv = down * ((src-y)*edge*(1-smoothstep(1.84,1.93,abs(y)/h)));
    float2 eye = ToIris(i) / float2(9.4,8.35);
    uv -= _MilaGlance.xy * (1-smoothstep(.35,1.26,dot(eye,eye))) * .49;
    UNITY_BRANCH if (_MilaStance.w > 2.5)
    {
        float cheek = abs(p.x+1);
        float worry = smoothstep(4,13,cheek) * (1-smoothstep(18,38,cheek));
        float brow = (1-smoothstep(5,14,abs(p.y+61))) * smoothstep(-75,-68,p.y);
        uv.y += _MilaMood.x * worry * brow * 8.8;
        uv.y -= 2.3 * (1-smoothstep(.31,1.74,dot(eye,eye)));
    }
    uv *= float2(1,-1) * (_SpriteRect.zw - _SpriteRect.xy) / _MilaFace.zw;
    return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv+uv).rgb * i.tint.rgb;
}

half3 ReadProfile(Varyings i, half3 original, float2 p)
{
    float2 direction = float2(1,-1) * (_SpriteRect.zw - _SpriteRect.xy) / _MilaFace.zw;
    float turn = -_MilaSpeechPlane.z;
    bool single = turn > 1.5;
    float size = _MilaSpeechPlane.w;
    float2 coord = ToIris(i)/size;
    float2 delta = coord / float2(13.45,12.7);
    float eye = saturate(1.71 - dot(delta,delta));
    if (eye > 0)
    {
        float2 offset = _MilaGlance.xy * float2(.56,.64);
        offset.y += _MilaMood.w * 2;
        original = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv - offset * eye * direction).rgb * i.tint.rgb;
    }

    UNITY_BRANCH if (_MilaMood.w > .9 && p.y < -10)
    {
        float side = single || p.x < 0 ? -1 : 1;
        float width = single ? 13.6 : (side < 0 ? 15.1 : 12.41);
        float shift = side * (single ? 5.3 : 1.3);
        float2 eyeSpace = float2(coord.x - shift,coord.y+2);
        float2 cover = 1-smoothstep(float2(width,12.3),float2(width+3.4,15.3),abs(eyeSpace));
        if (single)
            cover.x *= 1-smoothstep(6.78,8.52,coord.x);
        float2 loc = float2(side*15.3 + eyeSpace.x * 9.56/width,clamp(eyeSpace.y*.55,-5.3,5.5));
        half3 shut = SAMPLE_TEXTURE2D(_MilaDetails,sampler_MainTex,_MilaLids.xy+loc*_MilaLids.zw).rgb;
        float2 cheek = float2(-6.8,-12.1) * size;
        half3 fur = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv+(cheek-p)*direction,0).rgb;
        float fringe = smoothstep(-16,-13,eyeSpace.y - 2*abs(.034*eyeSpace.x));
        half3 blink = lerp(fur*.979,shut,1-smoothstep(.04,.51,shut.r));
        original = lerp(original, blink*i.tint.rgb, min(cover.x,cover.y)*fringe);
    }
    UNITY_BRANCH if (_MilaMood.z > 0 && p.y >= -10)
    {
        float2 axis = _MilaSpeechPlane.xy;
        float2 local = float2(dot(p,axis),dot(p,float2(-axis.y,axis.x))) / size;
        if (single)
            local.x -= 2.9;
        float2 loc = local * float2(single ? 1.09 : .72, .6/max(.427,_MilaMood.z));
        loc.y = clamp(loc.y,-6,5.96);
        half3 mouth = SAMPLE_TEXTURE2D(_MilaDetails,sampler_MainTex,_MilaLips.xy+loc*_MilaLips.zw).rgb;
        float2 mask = 1-smoothstep(float2(5.93,2.1),float2(9.3,6.6),abs(loc));
        original = lerp(original, mouth*i.tint.rgb, min(mask.x,mask.y)*smoothstep(.01,.514,_MilaMood.z));
    }
    return original;
}

half3 ReadFront(Varyings i, float2 p)
{
    float2 q = p;
    float dx = abs(p.x + 1);
    float browY = 1 - smoothstep(5, 15, abs(p.y + 56));
    float inner = saturate((36 - dx) * .049) * smoothstep(5, 14, dx);
    q.y += _MilaMood.x * browY * inner * 7;
    float2 eye = float2(dx - 25.5, p.y + 33);
    float2 zone = 1 - smoothstep(float2(15,9), float2(22,16), abs(eye));
    float lid = min(zone.x, zone.y);
    bool wink = _MilaReaction.y > .5 && p.x > 0;
    float slant = _MilaMood.w > .9 || wink ? .08 : _MilaMood.w;
    float open = _MilaReaction.x;
    q.y += open * (browY * 4.1 - eye.y * lid * .196);
    q.y += (eye.y - 7) * slant * lid;
    float2 iris = ToIris(i) / float2(14.8,11.2);
    float focus = 1 - smoothstep(.43, 1.24, dot(iris,iris));
    q -= _MilaGlance.xy * focus;

    float2 delta = saturate(float2(1 - abs(p.x) / 22, 1 - abs(p.y) / 12));
    float frown = (1-smoothstep(11,17,abs(p.x))) * (1-smoothstep(5,11,abs(p.y)));
    q.y += _MilaMood.y * (2.19 - min(6.6, p.x * p.x * .053)) * frown;

    float2 direction = float2(1, -1) * (_SpriteRect.zw - _SpriteRect.xy) / _MilaFace.zw;
    half3 ink = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + (q - p) * direction).rgb * i.tint.rgb;
    UNITY_BRANCH if ((_MilaMood.w > .9 || wink) && p.y < -12)
    {
        float2 loc = float2((p.x + 1) * .626, eye.y * .65 - 1.65);
        loc.y = clamp(loc.y, -5.3, 5.5);
        float2 cover = 1 - smoothstep(float2(17.9,12.8), float2(21.3,17.4), abs(eye));
        half3 blink = SAMPLE_TEXTURE2D(_MilaDetails, sampler_MainTex, _MilaLids.xy + loc * _MilaLids.zw).rgb;
        float2 cheek = float2(sign(p.x)*15.2, -17.9);
        half3 skin = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv + (cheek-p)*direction, 0).rgb;
        float lash = 1 - smoothstep(.032, .42, blink.r);
        blink = lerp(skin * (.927 + .065 * smoothstep(-10,6,eye.y)), blink, lash);
        float fringe = smoothstep(-18, -13, eye.y - saturate((22 - dx) * .11) * 7.8);
        fringe *= smoothstep(5, 11, dx) * (1 - smoothstep(42, 48, dx));
        ink = lerp(ink, blink * i.tint.rgb, min(cover.x, cover.y) * fringe);
    }

    UNITY_BRANCH if (_MilaMood.z > 0 && p.y >= -12 && abs(p.x) < 20)
    {
        float2 loc = p * float2(.62, .60 / max(.44, _MilaMood.z));
        loc.y += _MilaMood.y * (1.14 - min(6, p.x * p.x * .026));
        loc.y = clamp(loc.y, -6.2, 5.95);
        float2 cover = smoothstep(float2(.06,.08), float2(.34,.43), delta);
        half3 mouth = SAMPLE_TEXTURE2D(_MilaDetails, sampler_MainTex, _MilaLips.xy + loc * _MilaLips.zw).rgb;
        float edge = 1 - smoothstep(13, 17.5, abs(p.x) + max(0, p.y) * .78);
        ink = lerp(ink, mouth * i.tint.rgb, min(cover.x, cover.y) * edge);
    }
    UNITY_BRANCH if (_MilaReaction.w > .01 && p.y >= -13 && abs(p.x) < 21)
    {
        float2 centre = float2(224,147);
        float2 samplePx = p;
        if (_MilaReaction.z > 3.5)
            centre = float2(160,147);
        else if (_MilaReaction.z > 2.5)
        {
            centre = float2(32,191);
            samplePx.x -= _MilaGlance.z * smoothstep(0,7,-p.y);
        }
        else if (_MilaReaction.z > 1.5)
            centre = float2(96,191);
        samplePx.y *= 1 + .39 * (1 - _MilaReaction.w);
        float2 uv = (centre + samplePx) / 256;
        half4 accent = SAMPLE_TEXTURE2D(_MilaGestures,sampler_MainTex,float2(uv.x,1-uv.y));
        float patch = (1 - smoothstep(12,18,abs(p.x))) * (1 - smoothstep(5,9,abs(p.y)));
        float2 cheek = float2(sign(p.x + .01)*16.8, -6.9);
        half3 skin = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv + (cheek-p)*direction, 0).rgb;
        half3 clean = lerp(ink,skin*i.tint.rgb,patch);
        ink = lerp(ink, lerp(clean,accent.rgb*i.tint.rgb,accent.a),_MilaReaction.w);
    }
    return ink;
}

half3 ReadExpression(Varyings i, half3 original)
{
    float2 p = float2(i.frameUV.x, 1 - i.frameUV.y) * _MilaFace.zw - _MilaFace.xy;
    UNITY_BRANCH if (abs(p.x) <= 54 && p.y >= -75 && p.y <= 14)
    {
        UNITY_BRANCH if (_MilaSpeechPlane.z > 0)
            original = ReadReaction(i,p);
        else if (_MilaSpeechPlane.z < 0)
            original = ReadProfile(i,original,p);
        else
            original = ReadFront(i,p);
    }
    return original;
}
#endif
