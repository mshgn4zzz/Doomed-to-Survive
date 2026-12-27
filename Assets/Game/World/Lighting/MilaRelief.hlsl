#ifndef LANDING_MILA_RELIEF_INCLUDED
#define LANDING_MILA_RELIEF_INCLUDED

float BodyDepth(float2 uv)
{
    float2 controlUV = _ControlRect.xy + saturate(uv) * _ControlRect.zw;
    float2 sampleDepth = tex2Dlod(_Control, float4(controlUV, 0, 0)).rg;
    return dot(sampleDepth, float2(1./257., 256./257.)) * .2;
}

// Smooth the silhouette at several scales. The filtered alpha gives local
// thickness even for poses that have no matching anatomical guide.
float4 Paint(float2 uv, float scale)
{
    float mip = max(0, log2(_Pixels * scale));
    float4 ink = tex2Dlod(_MainTex, float4(_Region.xy + uv * _Region.zw, 0, mip));
    if (_Profile.w == 4)
        ink.a = smoothstep(.5, .92, ink.a);
    return ink;
}

float Density(float2 uv, float r)
{
    float2 d = float2(r / _Aspect, r) * .52;
    return .25 * (Paint(uv + d, r).a + Paint(uv - d, r).a +
                  Paint(uv + float2(d.x, -d.y), r).a + Paint(uv + float2(-d.x, d.y), r).a);
}

float Tone(float3 rgb)
{
    return sqrt(max(0, dot(rgb, float3(.38, .5, .12))));
}

float4 DrawingDepth(v2f_img i) : SV_Target
{
    float2 uv = i.uv;
    float4 ink = Paint(uv, .004);
    float4 soft = Paint(uv, .015);
    float border = Density(uv, .014);
    float middle = Density(uv, .038);
    float broad = Density(uv, .08);
    float thickness = .016 * border + .028 * middle + .038 * broad;
    float z = thickness;
    if (_ControlRect.z > 0)
    {
        float guide = BodyDepth(uv);
        z = lerp(guide, thickness, .055);
    }
    z *= .83 + .17 * smoothstep(.3, .92, border);

    // Raised tufts over the face, recessed ink seams and cloth folds. Keep
    // eyes and other high contrast lines from embossing into hard ridges.
    float head = smoothstep(.72, .8, uv.y);
    float skin = smoothstep(.17, .4, soft.g);
    float hair = head * (1 - skin);
    float seam = clamp(Tone(ink.rgb) - Tone(soft.rgb), -.19, .12);
    float detail = (.006 * hair + .010 * seam * (1 - .9 * head * skin)) * smoothstep(.3, .92, ink.a);
    if (_Pupils.x > 0)
    {
        float2 at = float2(uv.x, 1 - uv.y) * _Profile.xy;
        float2 pupil = at.x < (_Pupils.x + _Pupils.z) * .5 ? _Pupils.xy : _Pupils.zw;
        float2 eye = (at - pupil) / _Profile.z;
        float2 mask = 1 - smoothstep(float2(1.48,1.08), float2(2.42,1.9), abs(eye));
        detail *= 1 - min(mask.x, mask.y);
    }
    return float4(z, detail, ink.a, border);
}

float2 DepthAt(float2 uv)
{
    return tex2Dlod(_MainTex, float4(uv, 0, 0)).rg;
}

float4 DrawingNormals(v2f_img i) : SV_Target
{
    float2 uv = i.uv;
    float2 dx = float2(_MainTex_TexelSize.x, 0);
    float2 dy = float2(0, abs(_MainTex_TexelSize.y));
    float4 centre = tex2Dlod(_MainTex, float4(uv, 0, 0));
    float2 x0 = DepthAt(uv - dx * 2), x1 = DepthAt(uv + dx * 2);
    float2 y0 = DepthAt(uv - dy * 2), y1 = DepthAt(uv + dy * 2);
    float2 slope = float2(x0.x - x1.x, y0.x - y1.x) * (.25 / dy.y);
    float2 fine = float2(DepthAt(uv - dx).y - DepthAt(uv + dx).y,
                         DepthAt(uv - dy).y - DepthAt(uv + dy).y) * (.5 / dy.y);
    float3 n = normalize(float3(slope + clamp(fine, -.3, .3), .87));
    float cavity = max(0, (x0.x + x1.x + y0.x + y1.x) * .25 - centre.x);
    float above = DepthAt(uv + dy * 11).x;
    float sides = .5 * (DepthAt(uv - dx * 9).x + DepthAt(uv + dx * 9).x);
    float shelter = max(0, above - centre.x - .008) + max(0, sides - centre.x);
    float ao = 1 - min(.53, cavity * 56 + shelter * 8) - .22 * (1 - centre.w);
    // XY normal, depth in units of .2 frame heights, visibility (zero off the drawing).
    return float4(n.xy * .5 + .5, (centre.r + centre.g) * 5, ao * smoothstep(.15, .63, centre.b));
}
#endif
