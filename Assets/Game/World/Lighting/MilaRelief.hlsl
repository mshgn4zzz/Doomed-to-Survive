#ifndef LANDING_MILA_RELIEF_INCLUDED
#define LANDING_MILA_RELIEF_INCLUDED

// All dimensions are fractions of the frame height. A rounded section has
// a broad centre and steeper sides without an infinite slope at its edge.
float Cap(float2 delta, float2 radius)
{
    float2 q = delta / radius;
    float h = saturate(1 - dot(q, q));
    return h * rsqrt(.12 + .88 * h);
}

float JoinDepth(float a, float b, float width)
{
    float t = saturate(.5 + .5 * (b - a) / width);
    return lerp(a, b, t) + width * t * (1 - t);
}

float BodyDepth(float2 uv)
{
    float y = uv.y;
    float x = (uv.x - _Profile.y) * _Aspect;
    float headX = (uv.x - _Profile.x) * _Aspect;
    float split = _Profile.z;
    if (_Profile.w == 5)
        return 0; // For irregular poses use only the painted contour.

    if (_Profile.w == 2)
    {
        float head = .128 * Cap(float2(headX, y - .785), float2(.235, .207));
        float shoulders = .081 * Cap(float2(x, y - .515), float2(.23, .19));
        float knees = .119 * Cap(float2(abs(x) - split, y - .304), float2(.141, .157));
        float shoes = .065 * Cap(float2(abs(x) - split, y - .083), float2(.118, .096));
        return JoinDepth(max(head, shoes), JoinDepth(shoulders, knees, .05), .025);
    }

    float head = .103 * Cap(float2(headX, y - .846), float2(.15, .12));
    float face = .013 * Cap(float2(headX, y - .823), float2(.075, .068));
    float ears = .021 * Cap(float2(abs(headX) - .069, y - .904), float2(.044, .058));
    float collar = .044 * Cap(float2(x, y - .74), float2(.042, .07));
    float shirt = .072 * Cap(float2(x, y - .657), float2(.105, .135));
    float waist = .055 * Cap(float2(x, y - .54), float2(.091, .164));
    float hip = .067 * Cap(float2(x, y - .49), float2(.113, .09));
    float torso = JoinDepth(JoinDepth(shirt, waist, .035), hip, .026);

    // Keep the forearm separate from the sleeve. The near arm crosses
    // the torso in profile. The feet move farther apart during a stride.
    float sleeveX = .075 + .021 * saturate((.754 - y) / .123);
    float armX = .084 + .038 * saturate((.632 - y) / .185);
    float sleeve = .049 * Cap(float2(abs(x) - sleeveX, y - .678), float2(.037, .105));
    float arm = .035 * Cap(float2(abs(x) - armX, y - .536), float2(.026, .15));
    float hands = _Profile.w == 4 ? .088 * Cap(float2(x - .026, y - .57), float2(.099, .067)) : 0;
    float armDepth = JoinDepth(sleeve, arm, .018);
    if (split < .025)
        armDepth = .094 * Cap(float2(x + .032, y - .59), float2(.052, .207));
    torso = JoinDepth(torso, max(armDepth, hands), .012);

    float stance = lerp(split, min(split, .052), smoothstep(.035, .46, y));
    float knee = 1 - smoothstep(.0, .14, abs(y - .31));
    float legX = abs(x) - stance * (1 - .2 * knee);
    float thigh = .051 * Cap(float2(legX, y - .422), float2(.057, .195));
    float calf = .042 * Cap(float2(legX, y - .222), float2(.043, .143));
    float shoe = .056 * Cap(float2(legX, y - .057), float2(.044, .085));
    float leg = JoinDepth(JoinDepth(thigh, calf, .033), shoe, .027);
    float body = JoinDepth(torso, leg, .031);
    return JoinDepth(head + face + ears, max(collar, body), .014);
}

// Smooth the silhouette at several scales. The filtered alpha gives local
// thickness even for poses that have no matching anatomical guide.
float4 Paint(float2 uv, float scale)
{
    float mip = max(0, log2(_Pixels * scale));
    return tex2Dlod(_MainTex, float4(_Region.xy + uv * _Region.zw, 0, mip));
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
    float guide = BodyDepth(uv);
    float weight = _Profile.w == 5 ? 0 : (_Profile.w == 3 || _Profile.w == 4 ? .49 : .84);
    float z = lerp(thickness, guide + .024 * middle, weight);
    z *= .62 + .38 * smoothstep(.42, .99, border);

    // Raised tufts over the face, recessed ink seams and cloth folds. Keep
    // eyes and other high contrast lines from embossing into hard ridges.
    float head = smoothstep(.72, .8, uv.y);
    float skin = smoothstep(.17, .4, soft.g);
    float hair = head * (1 - skin);
    float seam = clamp(Tone(ink.rgb) - Tone(soft.rgb), -.19, .12);
    float detail = (.005 * hair + .011 * seam * (1 - .9 * head * skin)) * smoothstep(.3, .92, ink.a);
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
