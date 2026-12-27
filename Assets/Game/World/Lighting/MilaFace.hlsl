#ifndef LANDING_MILA_FACE_INCLUDED
#define LANDING_MILA_FACE_INCLUDED

half3 ReadCup(Varyings i, half3 original)
{
    float2 p = (i.frameUV - _MilaCup.xy) / abs(_MilaCup.zw);
    p.y -= .17 * p.x * p.x;
    float2 uv = (float2(141,74) + p * float2(61,36)) / float2(1024,256);
    half3 enamel = SAMPLE_TEXTURE2D(_MilaDetails, sampler_MainTex, uv).rgb;
    float2 inside = 1 - smoothstep(float2(.90,.77), float2(1.05,1.01), abs(p));
    float mask = min(inside.x, inside.y);
    if (_MilaCup.w < 0)
    {
        float blue = smoothstep(.015,.065, original.b - original.r);
        float paper = smoothstep(.3,.55,original.b) * (1 - smoothstep(.08,.2,original.r - original.g));
        mask *= max(blue, paper);
    }
    return lerp(original, enamel * i.tint.rgb, mask);
}

half3 ReadExpression(Varyings i, half3 original)
{
    float2 p = float2(i.frameUV.x, 1 - i.frameUV.y) * _MilaFace.zw - _MilaFace.xy;
    UNITY_BRANCH if (abs(p.x) > 54 || p.y < -75 || p.y > 14)
        return original;

    float2 q = p;
    float dx = abs(p.x + 1);
    float browY = 1 - smoothstep(5, 15, abs(p.y + 56));
    float inner = saturate((36 - dx) * .049) * smoothstep(5, 14, dx);
    q.y += _MilaMood.x * browY * inner * 7;
    float2 eye = float2(dx - 25.5, p.y + 33);
    float2 zone = 1 - smoothstep(float2(15,9), float2(22,16), abs(eye));
    float lid = min(zone.x, zone.y);
    float slant = _MilaMood.w > .9 ? .08 : _MilaMood.w;
    q.y += (eye.y - 7) * slant * lid;

    float2 delta = saturate(float2(1 - abs(p.x) / 22, 1 - abs(p.y) / 12));
    float frown = 1 - smoothstep(0, .7, dot(p * float2(.045,.065), p * float2(.045,.065)));
    q.y += _MilaMood.y * (2.43 - min(9, p.x * p.x * .054)) * frown;

    float2 direction = float2(1, -1) * (_SpriteRect.zw - _SpriteRect.xy) / _MilaFace.zw;
    half3 ink = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + (q - p) * direction).rgb * i.tint.rgb;
    UNITY_BRANCH if (_MilaMood.w > .9 && p.y < -12)
    {
        float2 loc = float2((p.x + 1) * .626, eye.y * .48 - 1.31);
        float2 cover = 1 - smoothstep(float2(17.2,12.5), float2(21,17.4), abs(eye));
        half3 blink = SAMPLE_TEXTURE2D(_MilaDetails, sampler_MainTex, _MilaLids.xy + loc * _MilaLids.zw).rgb;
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
    return ink;
}
#endif
