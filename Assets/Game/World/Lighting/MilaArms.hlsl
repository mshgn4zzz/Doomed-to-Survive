#ifndef LANDING_MILA_ARMS_INCLUDED
#define LANDING_MILA_ARMS_INCLUDED

struct InkContour
{
    half4 pigment;
    half4 relief;
    float edge;
};

bool IsOutsideBody(Varyings i, float2 rim)
{
    float3 right = i.rightAndFrame.xyz;
    float3 normal = float3(-right.z, 0, right.x);
    float3 ray = i.world - GetCameraPositionWS();
    float3 from = GetCameraPositionWS() - _InkSheet.xyz;
    float3 at = from - ray * (dot(from,normal) / max(.001, dot(ray,normal)));
    float2 p = float2(dot(at,right), at.y) / max(.01, _InkSheet.w) + rim * .013;
    float2 uv = float2(p.x * _InkPrint.x + _InkPrint.y, p.y);
    if (any(uv < 0) || any(uv > 1)) return true;
    return SAMPLE_TEXTURE2D_LOD(_Relief, sampler_Relief, uv, 0).a < .459;
}

half4 HandRelief(Varyings i)
{
    if (_CasterOptions.x == 0) return half4(.5, .5, 1, 0);
    float2 at = i.frameUV - _MilaJoint.xy;
    float2 bend = clamp(at * _MilaJoint.zw, -1, 1) * float2(.29,.64);
    float3 world = TransformObjectToWorldDir(float3(bend,0), false);
    world *= length(bend) * rsqrt(max(dot(world,world),.00001));
    half2 slope = half2(dot(i.rightAndFrame.xyz, world), world.y);
    return half4(slope * .5 + .5, .49, .928);
}

bool IsHandRim(Varyings i, half alpha)
{
    float2 right = ddx(i.uv) * 1.945;
    float2 up = ddy(i.uv) * 1.945;
    if (length(_InkPrint.zw-i.frameUV) < 6.7) return false;
    half border = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv + right, 0).a;
    border = min(border, SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv - right, 0).a);
    border = min(border, SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv + up, 0).a);
    border = min(border, SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv - up, 0).a);
    return border < alpha && IsOutsideBody(i,0);
}

InkContour TraceArm(float2 vertex)
{
    float2 cuff = _InkHinge.xy;
    float2 wrist = _InkHinge.zw;
    bool behind = _MilaInkArm < 2.5;
    float2 pixel = vertex + (behind ? cuff : float2(0,0));
    float upperLength = max(.01, _InkCuff.z);
    float lowerLength = max(.01, _InkCuff.w);
    float2 up = cuff / upperLength;
    float2 outwards = wrist / lowerLength;
    float2 side = float2(up.y, -up.x) * _InkCuff.x;
    float2 across = float2(-outwards.y, outwards.x);
    float at = saturate(dot(pixel,up) / upperLength);
    float along = saturate(dot(pixel,outwards) / lowerLength);
    float arch = 4 * at * (1 - at);
    float flex = 4 * along * (1 - along);
    float2 top = pixel - cuff * at + side * (.71 * arch);
    float2 fore = pixel - wrist * along + across * (.84 * flex * _InkCuff.x);
    float reach = saturate(lowerLength * .021);
    float inner = dot(up,across);
    float span = 8.83 + 1.13 * at - .49 * arch + 1.37 * at * at;
    float wide = 8.4 + 1.82 * smoothstep(.005,.374,along) * (.62 + .38 * reach);
    float end = 6.39 * _InkCuff.y;
    wide = lerp(wide, end, smoothstep(.218, .99, along));
    float2 tip = up + outwards;
    float2 norm = tip * rsqrt(max(.036, dot(tip,tip)));
    float2 local = float2(dot(pixel,norm), dot(pixel,float2(-norm.y,norm.x)));
    float roll = saturate(.5 + .5 * dot(up,outwards));
    float flatten = saturate((-local.x - 3.2) / 5.3) * smoothstep(.08,.592,roll) *
        (1 - smoothstep(7.7,11.3,abs(local.y))) * (1 - smoothstep(8.9,14,-local.x));
    float a = length(top) - span + flatten * 1.43;
    float b = length(fore) - wide + flatten * 1.62;
    float ramp = smoothstep(-5.4, 4.1, a - b);
    float distance = min(a,b) - .937 * max(0,1 - abs(a-b) * .194) * max(0,1 - abs(a-b) * .194);
    float2 normal = lerp(top/span, fore/wide, ramp);
    float exposed = dot(pixel - cuff, float2(.188 * _InkCuff.x, -1));
    exposed = lerp(exposed, dot(cuff - pixel, up), 1 - smoothstep(.124,.639,up.y));
    float edge = smoothstep(-2.01,-.79,distance);
    float light = dot(normal, float2(-.37,.78));
    float shadow = 1 - smoothstep(-.545,-.426,light);
    float socket = (1 - smoothstep(3.1,6.9,exposed)) * (1-ramp);
    float fold = roll;
    float2 inside = norm;
    float2 notch = pixel - inside * (8.82 + .84 * fold);
    float2 crease = float2(dot(notch,inside), dot(notch,float2(-inside.y,inside.x)));
    float accent = 1 - smoothstep(.19, .82, abs(crease.x + .081 * crease.y * crease.y));
    accent *= (1 - smoothstep(1,3.8,abs(crease.y))) * smoothstep(.17,.398,fold) * (1-smoothstep(.35,.761,fold));
    float lengthways = dot(pixel, outwards);
    float crosswise = dot(pixel, across);
    float occlusion = smoothstep(1,5,at * upperLength) * (1-smoothstep(8.56,15.2,abs(crosswise)));
    float seam = abs(crosswise - sign(inner) * (.66 + .034 * lengthways - .00092 * lengthways*lengthways) * wide);
    float creaseLine = 1 - smoothstep(.21,1.02,seam);
    creaseLine *= smoothstep(1.43,6.8,lengthways) * smoothstep(.29,.689,fold);
    float sleeve = (1 - smoothstep(13,17 + 27 * fold,lengthways)) * creaseLine * occlusion;
    sleeve *= smoothstep(.041,.186,abs(inner));
    half3 paper = half3(.993,.551,.393) * (1 + light * .042);
    half3 shade = half3(.827,.366,.247);
    paper = lerp(paper, shade, saturate(.59 * shadow + .88 * socket + accent + .62 * occlusion * (1 - ramp)));
    paper = lerp(paper, half3(.13,.041,.018), saturate(accent * .74 + sleeve * 1.47));
    paper += half3(.026,.037,.023) * smoothstep(.504,.736,light) * flex;
    half3 ink = half3(.009,.005,.006);
    InkContour result;
    result.pigment = half4(lerp(paper, ink, edge), 1 - smoothstep(-.26,.32,distance));
    if (behind && (a > 1.48 || exposed < -5.9)) result.pigment.a = 0;
    float behindLoad = lerp(upperLength + 11, .38, _InkWrap);
    if (!behind && b > 1.48 && (a > 1.48 || exposed < behindLoad)) result.pigment.a = 0;
    float join = smoothstep(-.49, .19, dot(pixel-wrist,outwards)/max(1,end));
    result.pigment.rgb = lerp(result.pigment.rgb,paper,join*(1-smoothstep(.57,.98,abs(dot(pixel-wrist,across))/end)));
    float cap = smoothstep(.47, .83, length(pixel - wrist) / max(end, 1.0));
    result.edge = distance - 4.0 * (1 - cap);
    result.relief = half4(.5 + normal * .294,.49,.966 - .135 * socket);
    return result;
}

Varyings CastInkSegment(Vertex v, float3 light)
{
    Varyings o = (Varyings)0;
    float3 from = _CastRoot.xyz;
    float3 to = _CastTip.xyz;
    float3 ray = to - from;
    float3 axis = ray - light * dot(light, ray);
    float span = length(axis);
    float3 pole = float3(step(.84,abs(light.z)),0,1);
    float3 tangent = cross(pole,light);
    float3 along = SafeNormalize(lerp(tangent, axis, step(.00004,span)));
    float3 lateral = cross(light, along);
    float width = max(_CastRoot.w, _CastTip.w) * 1.35;
    float across = (step(0,v.position.x) * 2 - 1) * width;
    float beyond = (step(0,v.position.y) * 2 - 1) * width;
    float end = step(0, v.position.y);
    o.world = lerp(from, to, end) + lateral * across + along * beyond;
    o.frameUV = float2(across, span * end + beyond);
    o.rightAndFrame = float4(span, _CastRoot.w, _CastTip.w, 0);
    return o;
}

void TrimInkShadow(Varyings i)
{
    float span = i.rightAndFrame.x;
    float across = i.frameUV.x;
    float along = clamp(i.frameUV.y, 0, span);
    float t = along / max(span, .0001);
    float width = lerp(i.rightAndFrame.y, i.rightAndFrame.z, t);
    if (_MilaInkArm > 2.5)
        width += i.rightAndFrame.y * (1 - smoothstep(.18,.95,t)) * t * .592;
    float2 edge = float2(across, i.frameUV.y - along);
    clip(width * width - dot(edge, edge));
}

#endif
