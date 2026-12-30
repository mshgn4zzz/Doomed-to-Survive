#ifndef LANDING_MILA_WALK_INCLUDED
#define LANDING_MILA_WALK_INCLUDED

struct WalkPaper
{
    float2 axes;
    float2 eye;
    float2 hip;
};

float3 ProjectJoint(float3 joint, WalkPaper paper)
{
    float depth = dot(float2(-paper.axes.y, paper.axes.x), joint.xz);
    float scale = paper.eye.x / max(paper.eye.x - depth, paper.eye.x * .58);
    return float3(dot(paper.axes, joint.xz) * scale, (joint.y - paper.eye.y) * scale + paper.eye.y, scale);
}

float SeatShoe(float4 foot, float3 ankle, WalkPaper paper)
{
    float sine, cosine;
    sincos(foot.w, sine, cosine);
    float3 sole = foot.xyz - float3(0, .083 * cosine, .083 * sine);
    float3 toeAxis = float3(0,-sine,cosine);
    float heel = ProjectJoint(sole - .031 * toeAxis, paper).y;
    float toe = ProjectJoint(sole + .092 * toeAxis, paper).y;
    float roll = foot.w * abs(paper.axes.y);
    float length = .081 * cos(roll) + max(.095 * sin(roll), -.021 * sin(roll));
    float bottom = ankle.y - length * ankle.z;
    return clamp(min(heel, toe) - bottom, -.054 * ankle.z, .006 * ankle.z);
}

float SquatWeight(float2 axes)
{
    if (_MilaStride.y < 2.5 || _MilaStance.w > 0) return 0;
    float facing = smoothstep(.687, .957, axes.x);
    return facing * (1 - smoothstep(.02, .87, _GaitPace.x));
}

void SetTrack(float4 knee, float4 foot, WalkPaper paper, out float4 thigh, out float4 ankle)
{
    float2 socket = paper.hip + float2(knee.w * .054 * paper.axes.x, 0);
    if (_MilaStride.y > 2.5)
    {
        float side = smoothstep(.625, .933, abs(paper.axes.y));
        socket.x -= paper.axes.y * .036 * side;
        socket.y -= .018 * side;
    }
    float3 joint = ProjectJoint(knee.xyz, paper);
    float3 shoe = ProjectJoint(foot.xyz, paper);
    shoe.y += SeatShoe(foot, shoe, paper);
    float headOn = smoothstep(.61, .999, abs(paper.axes.x));
    float extend = _MilaStride.y > 2.5 ? .097 : .109;
    joint.y = lerp(joint.y, max(joint.y, min(socket.y - .056, shoe.y + extend)), headOn);
    float folded = _MilaStride.y > 2.5 ? 1 - _GaitPace.x : 0;
    joint.y = min(joint.y, socket.y + .019 + .068 * folded);
    joint.x = lerp(joint.x, (socket.x + shoe.x) * .5, headOn * .36);
    float seated = SquatWeight(paper.axes);
    float forward = smoothstep(.57, .993, paper.axes.x);
    float2 kneel = float2(knee.w * .041, socket.y - .006);
    kneel.x = lerp(joint.x, kneel.x, forward);
    joint.xy = lerp(joint.xy, kneel, seated);
    socket.x += knee.w * .014 * seated;
    socket.y -= .066 * seated;
    float overlap = knee.w * (-paper.axes.y * .091) + paper.axes.x * (knee.z * .37 + foot.z * .22);
    thigh = float4(socket, joint.xy);
    ankle = float4(shoe, overlap);
}

float2 SetTorso(float2 local, float2 axes, float signX)
{
    float stride = _MilaStride.y;
    float height = (1 - _MilaBelt.y) * _MilaBelt.z;
    float crown = _StepBasis.y * signX;
    float sprint = _GaitPace.y * _GaitPace.x;
    float extension = lerp(.506, .454, sprint);
    float forward = lerp(.012, .158, sprint);
    if (stride > 2.5)
    {
        extension = .437;
        forward = .147;
    }
    if (_MilaStance.w > 0)
    {
        float tuck = stride > 1.5 ? -.023 : 0;
        local.y += tuck * smoothstep(.034, .349, local.y);
        return local;
    }

    float body = max(.16, height - .111);
    float tilt = clamp((forward * axes.y - crown) / body, -.36, .36);
    float2 turn = float2(cos(tilt),sin(tilt));
    float2 position = float2(dot(turn, local), dot(turn, local.yx * float2(1,-1)));
    float head = body * turn.x - crown * turn.y + .111;
    float shift = clamp(extension - head, -.08, .069);
    position.y += shift * smoothstep(-.046, .245, local.y);
    return position;
}

float2 FrameLimb(float2 uv, float4 leg, float4 ankle)
{
    float2 low = min(min(leg.xy,leg.zw)-.099, ankle.xy - .169 * ankle.z);
    float2 high = max(max(leg.xy,leg.zw)+.099, ankle.xy + .169 * ankle.z);
    return lerp(low, high, uv);
}

bool LeftOnTop(Varyings o)
{
    return o.leftShoe.w > o.rightShoe.w;
}

float3 PlaceTrack(float2 uv, float3 origin, float3 ray, float2 eye, float height, float mirror,
    bool caster, inout Varyings o)
{
    float2 across = float2(-eye.y, eye.x);
    float2 heading = _MilaTurn.zw;
    WalkPaper paper;
    paper.axes = float2(dot(heading, eye), dot(heading, across));
    paper.eye = float2(length(ray.xz), ray.y) / height;
    if (caster || unity_OrthoParams.w > .5)
        paper.eye = float2(100, 0);
    paper.eye.x = max(.38, paper.eye.x);
    paper.hip = float2(dot(_GaitRoot.xz, paper.axes), _GaitRoot.y);

    SetTrack(_LeftKnee, _LeftAnkle, paper, o.leftThigh, o.leftShoe);
    SetTrack(_RightKnee, _RightAnkle, paper, o.rightThigh, o.rightShoe);

    float2 scale = _MilaBelt.z * float2(_MilaAspects.x * mirror, 1);
    float2 local = (uv - _MilaBelt.xy) * scale;
    if (_MilaPiece.w == 0)
    {
        float floorLine = min(o.leftShoe.y, o.rightShoe.y) - .207;
        float low = 1 - smoothstep(-.154, .161, local.y);
        float spread = max(abs(o.leftShoe.x), abs(o.rightShoe.x)) + .29;
        spread = max(spread, max(abs(o.leftThigh.z), abs(o.rightThigh.z)) + .15);
        spread += abs(_GaitRoot.z);
        local.x = lerp(local.x, (uv.x * 2 - 1) * mirror * spread, low);
        float bottom = -_MilaBelt.y * scale.y;
        local.y -= max(0, bottom + paper.hip.y - floorLine) * (1 - smoothstep(0, .34, uv.y));
    }
    o.frameUV = _MilaBelt.xy + local / scale;
    o.uv = _SpriteRect.xy + o.frameUV * (_SpriteRect.zw - _SpriteRect.xy);

    if (_MilaPiece.w > 0)
    {
        float2 p = float2(uv.x * _MilaAspects.x - _MilaSource.y, uv.y) - _MilaJoint.xy;
        float2 change = p * (_MilaJoint.w - 1) + float2(-p.y,p.x) * _MilaJoint.z + _MilaPiece.xy;
        local += change * float2(mirror, 1) * _MilaBelt.z;
    }
    float2 position = SetTorso(local, paper.axes, mirror) + paper.hip;
    float sit = SquatWeight(paper.axes);
    position.y -= .011 * sit;
    float2 shift = FlinchOffset(o.frameUV.y, _MilaPulse);
    position += shift * _MilaBelt.z;
    o.paper = float4(position, paper.axes);
    if (_MilaPiece.w < 0)
    {
        float2 spread = _MilaPiece.xy;
        if (_MilaPiece.w < -2.5)
            position = paper.hip + (uv - .5) * float2(.32, .22);
        else if (_MilaPiece.w < -1.5)
            position = FrameLimb(uv, o.rightThigh, o.rightShoe);
        else
            position = FrameLimb(uv, o.leftThigh, o.leftShoe);
        if (spread.x != 0)
        {
            float4 leg = _MilaPiece.w > -1.5 ? o.leftThigh : o.rightThigh;
            float4 shoe = _MilaPiece.w > -1.5 ? o.leftShoe : o.rightShoe;
            spread.x -= .46 * (shoe.x-leg.x) + .21 * (leg.z-(shoe.x + leg.x)*.5);
        }
        o.paper.xy = position;
        position += spread;
    }
    float3 plane = float3(position.x * across.x, position.y, position.x * across.y);
    float2 toEye = float2(-paper.axes.y, paper.axes.x);
    float front = max(dot(_LeftAnkle.xz, toEye), dot(_RightAnkle.xz, toEye));
    float bias = max(0, front + .009) * (1 - smoothstep(.074, paper.hip.y, position.y));
    if (_MilaPiece.w == 0 && _MilaBody.w > .5 && !caster)
    {
        float depth = SAMPLE_TEXTURE2D_LOD(_Relief, sampler_Relief, saturate(o.frameUV), 2).b;
        bias += smoothstep(-.022, .17, local.y) * (depth - .275) * .17;
    }
    if (_MilaPiece.w != 0)
        bias *= 1 - smoothstep(-.19, -.04, position.y - paper.hip.y);
    if (!caster)
    {
        float floorBias = max(0, .007 - position.y) * paper.eye.x / max(.06, paper.eye.y - position.y);
        bias = max(bias, min(floorBias, .134 + max(0,front)));
        plane += (ray / height - plane) * min(.614, bias / paper.eye.x);
    }
    if (_MilaPiece.w < 0)
    {
        float order = -.001;
        if (_MilaPiece.w > -2.5)
            order = (LeftOnTop(o) == (_MilaPiece.w > -1.5)) ? -.004 : -.011;
        return origin + plane * height + SafeNormalize(ray - plane * height) * order;
    }
    return origin + plane * height;
}

float2 ClothUV(float2 uv)
{
    float2 patch = saturate((uv - _MilaSocket.xy) * abs(_MilaSocket.zw));
    return (float2(299, 230) + patch * float2(80, 148)) / 384;
}

half4 ReadTop(Varyings i)
{
    if (_MilaPiece.w < 0) return 0;
    float2 uv = i.frameUV;
    if (_MilaSocket.w < 0) return SAMPLE_TEXTURE2D(_Underlay, sampler_MainTex, ClothUV(uv));
    if (_MilaSocket.w > 0) return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
    float2 cut = SAMPLE_TEXTURE2D_LOD(_MilaHems, sampler_MilaHems, float2(saturate(uv.x), _MilaBelt.w), 0).rg;
    float hem = dot(cut, float2(1./257., 256./257.));
    float2 st = _SpriteRect.xy + saturate(uv) * (_SpriteRect.zw - _SpriteRect.xy);
    half4 ink = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, st, ddx(i.uv), ddy(i.uv));
    if (uv.x < 0 || uv.x > 1 || uv.y < hem || uv.y > 1)
        ink.a = 0;
    return ink;
}

struct WalkLayer
{
    half4 paint;
    half4 relief;
    float edge;
};

float2 RotateInk(float2 p, float2 rotation)
{
    return float2(dot(p,float2(rotation.x,-rotation.y)), dot(p.yx,rotation));
}

float3 BoneDistance(float2 p, float2 a, float2 b, float3 widths, float peak)
{
    float2 axis = b - a;
    float t = saturate(dot(p-a, axis) / max(dot(axis, axis), .00001));
    float width = lerp(widths.x, widths.y, smoothstep(0, peak, t));
    width = lerp(width, widths.z, smoothstep(peak, 1, t));
    float d = length(p - lerp(a, b, t)) - width;
    return float3(d, t, width);
}

float2 CurveNormal(float2 p, float2 a, float2 b, float3 bone)
{
    float2 delta = p - lerp(a, b, bone.y);
    return clamp(delta / bone.z, -.985, .985);
}

half3 PaintedSkin(float2 p, float2 hip, float2 joint, float2 cuff, float3 top, float3 calf,
    float blend, bool isLeft)
{
    float2 thigh = joint - hip;
    float2 shin = cuff - joint;
    float2 along = lerp(thigh * rsqrt(max(.00001, dot(thigh,thigh))),
        shin * rsqrt(max(.00001, dot(shin,shin))), blend);
    float2 axis = float2(-along.y, along.x);
    float2 onLeg = lerp(hip + top.y * thigh, joint + calf.y * shin, blend);
    float u = dot(p - onLeg, axis) / lerp(top.z, calf.z, blend);
    float mirror = _FootSpan.w;
    if ((_MilaStride.z < .5 || _MilaStride.z > 3.5) && !isLeft)
        mirror = -mirror;
    float y = lerp(lerp(279, 346, top.y), lerp(346, 425, calf.y), blend);
    float3 t = saturate((y - float3(279,346,376)) / float3(67,30,39));
    float pivot = _LegPaint.x + dot(t, _LegPaint.yzw - _LegPaint.xyz);
    float radius = 16 + dot(t,float3(-5,4,-5));
    float2 paper = float2(pivot + radius * clamp(u,-1,1) * mirror, 500 - min(y,415));
    float2 tex = _Patch.xy + paper * _StepBasis.zw;
    return SAMPLE_TEXTURE2D_LOD(_Underlay, sampler_MainTex, tex, 0).rgb;
}

WalkLayer TraceLeg(float2 p, float2 axes, float4 leg, float4 shoe, float pitch, float shadow,
    float outline, bool isLeft)
{
    WalkLayer layer;
    layer.paint = 0;
    layer.relief = half4(.5,.5,.5,1);
    layer.edge = 0;
    float front = abs(axes.x);
    float flip = _FootSpan.w;
    float theta = pitch * abs(axes.y);
    float2 rotation = float2(cos(theta), sin(theta));
    float2 ankleLocal = (p - shoe.xy) * float2(flip,1) / shoe.z;
    float2 sole = RotateInk(ankleLocal, rotation);
    float2 boot = float2(_FootSpan.x + sole.x * _StepBasis.x, sole.y + .088);
    float2 cuff = shoe.xy + float2(flip * rotation.y, rotation.x) * (.011 * shoe.z);
    float2 joint = leg.zw;
    float2 hip = leg.xy;
    float profile = 1 - front;
    float lowSide = _MilaStride.y > 2.5 ? smoothstep(.67, .968, abs(axes.y)) : 0;
    float3 widths = float3(.051, .056 + profile*.005, .034) + float3(.012, .007, 0) * lowSide;
    float seated = SquatWeight(axes);
    widths += float3(-.002, -.009, .008) * seated;
    float3 top = BoneDistance(p,hip,joint,widths,.299);
    float3 calfSize = float3(.034,.038,.0245) + float3(.004, .002, .004) * seated;
    float3 calf = BoneDistance(p,joint,cuff,calfSize*lerp(1,shoe.z,.53),.36);
    float blend = saturate(.5 + .5 * (top.x - calf.x) / .026);
    float distance = lerp(top.x,calf.x,blend) - .026 * blend * (1 - blend);
    float2 normal = lerp(CurveNormal(p,hip,joint,top),CurveNormal(p,joint,cuff,calf),blend);
    if (_MilaStride.y < 2.5)
    {
        float2 root = float2(dot(_GaitRoot.xz, axes),_GaitRoot.y);
        float2 at = p - root;
        float inner = .077 + .022 * smoothstep(.7,.972,front);
        float side = sign(joint.x - hip.x);
        float shift = abs(joint.x - hip.x);
        float under = smoothstep(.002,.056,-at.y);
        float span = inner + .058 * under + .262 * smoothstep(.041,.183,-at.y);
        float outer = abs(at.x) - span;
        float lift = smoothstep(.007,.088,shift) * step(0,at.x * side);
        float cap = .004 + lift * .097 * smoothstep(.09,.63,top.y);
        float cut = max(outer - shift * 1.94 * lift, at.y - cap);
        float softness = saturate(.5 + .5 * (cut - distance) / .025);
        distance = lerp(distance,cut,softness) + .025 * softness * (1 - softness);
    }
    if (lowSide > .65)
    {
        float2 at = p - hip;
        float limit = .043 + .018 * smoothstep(.001, .035, -at.y);
        float mask = -at.x * sign(axes.y) - limit;
        distance = max(distance, mask - max(0, -at.y - .062) * 2.4);
    }
    float width = max(.0018, .83 * fwidth(distance));
    float stroke = smoothstep(-.0029 - width * .31, -.0029 + width * .46, distance);
    half3 skin = PaintedSkin(p,hip,joint,cuff,top,calf,blend,isLeft);
    half3 dark = half3(.009, .004, .005);
    half occlusion = .17 * (1 - smoothstep(.04,.081,length(p-hip)));
    skin *= 1 - occlusion;
    float3 knee = isLeft ? _LeftKnee.xyz : _RightKnee.xyz;
    float3 ankle = isLeft ? _LeftAnkle.xyz : _RightAnkle.xyz;
    float2 towards = float2(-axes.y, axes.x);
    float upper = dot(knee.xz - _GaitRoot.xz, towards);
    float lower = dot(knee.xz - ankle.xz, towards);
    float lead = smoothstep(.042,.194,upper);
    float trail = smoothstep(.03,.176,lower);
    float fold = saturate(.66 * (trail + lead)) * smoothstep(.46,.93,axes.x);
    float rear = smoothstep(.26,.9,-axes.x) * smoothstep(.064,.168, max(-upper,-lower));
    float2 delta = p - joint;
    float2 pad = delta / float2(.041,.045);
    float headCap = 1 - smoothstep(.56,1.12,dot(pad,pad));
    float shinShade = smoothstep(.007,.062,-delta.y);
    float turn = 1 - smoothstep(.019,.046,abs(delta.x));
    float ridge = delta.y + .023 - .011 * pad.x * pad.x;
    float roll = (1 - smoothstep(.002,.016,abs(ridge))) * turn;
    float hollow = (1 - smoothstep(.002,.012, abs(delta.y + .004 - .008*abs(pad.x)))) * turn;
    float shade = fold * (.16 * roll + .266 * shinShade * (1-smoothstep(.04,.152,-delta.y)));
    shade += rear * .26 * hollow;
    skin *= 1 + .063 * headCap * fold - shade;
    normal = lerp(normal, clamp(normal * .578 + pad * .369, -.97,.97), headCap * fold);
    normal.y += clamp(ridge * 11,-.16,.16) * roll * fold;
    normal.y += hollow * rear * .138;
    UNITY_BRANCH if (seated > .008 && _MilaStride.z < .5)
    {
        float2 shift = leg.zw - float2(isLeft ? .041 : -.041, .218);
        float2 source = p - shift;
        float artY = clamp(source.y / .646, .192, .371);
        float2 at = float2(.493 + source.x / _MilaAspects.x / .646, artY);
        float2 art = lerp(_SpriteRect.xy,_SpriteRect.zw, saturate(at));
        half4 original = SAMPLE_TEXTURE2D_LOD(_FoldedKnees,sampler_MainTex,art,0);
        float mask = smoothstep(.081,.138,source.y) * (1-smoothstep(.221,.244,source.y));
        mask *= 1 - smoothstep(.097,.107,abs(source.x));
        skin = lerp(skin, original.rgb, seated * mask * original.a);
    }

    layer.paint = half4(lerp(skin,dark,stroke) * shadow, step(distance, 0));
    layer.edge = 1 - smoothstep(outline * .73,outline, -distance);
    layer.relief = half4(normal * .411 + .5, .352 + .214 * saturate(-distance * 31), .956);
    float2 shank = (joint - cuff) * rsqrt(max(.0000001, dot(joint - cuff,joint - cuff)));
    float2 shaft = p-cuff;
    float high = dot(shaft,shank) / shoe.z;
    float sock = max(.002, min(.038, length(joint-cuff)*.52));
    if (high > -.001 && high < sock && calf.x < .0001 && blend > .32)
    {
        float v = high / sock;
        float band = abs(frac(v * 2.3 + .08)-.5);
        half3 thread = lerp(half3(.81,.021,.015),half3(.958,.857,.708),1-smoothstep(.103,.202,band));
        if (v > .926) thread = dark;
        layer.paint.rgb = lerp(thread,dark,stroke) * shadow;
    }
    float cap = .104;
    half4 toe = SAMPLE_TEXTURE2D_GRAD(_Steps, sampler_MainTex, _StepRect.xy + boot * _StepRect.zw,
        ddx(boot) * _StepRect.zw, ddy(boot) * _StepRect.zw);
    if (boot.x >= _FootSpan.y && boot.x <= _FootSpan.z && boot.y >= 0 && boot.y <= cap && toe.a > .45)
    {
        float tucked = smoothstep(.49, .92, axes.x) * (1-smoothstep(.079,.15,joint.y-shoe.y));
        if (tucked > .12 && top.x < 0 && p.y > joint.y - .036) return layer;
        layer.paint = half4(toe.rgb * shadow, 1);
        layer.relief = SAMPLE_TEXTURE2D_GRAD(_StepSurface, sampler_Relief, boot, ddx(boot), ddy(boot));
        float2 n = RotateInk(layer.relief.xy * 2 - 1, rotation * float2(1,-1));
        layer.relief.xy = n * float2(.5*flip,.5) + .5;
        float2 rad = float2(_StepBasis.x,1) * outline * .89 * _StepRect.zw;
        float2 st = _StepRect.xy + boot * _StepRect.zw;
        half a = min(SAMPLE_TEXTURE2D_LOD(_Steps, sampler_MainTex, st+float2(rad.x,0), 0).a,
            SAMPLE_TEXTURE2D_LOD(_Steps, sampler_MainTex, st-float2(rad.x,0), 0).a);
        half b = min(SAMPLE_TEXTURE2D_LOD(_Steps, sampler_MainTex, st+float2(0,rad.y), 0).a,
            SAMPLE_TEXTURE2D_LOD(_Steps, sampler_MainTex, st-float2(0,rad.y), 0).a);
        layer.edge = (1 - smoothstep(.38,.57,min(a,b))) * smoothstep(-outline,0,distance);
    }
    return layer;
}

bool ReadShorts(float2 p, float2 axes, float2 knee, float outline, out WalkLayer cloth)
{
    float2 hip = float2(dot(_GaitRoot.xz, axes), _GaitRoot.y);
    float2 at = p - hip;
    at.x *= _FootSpan.w;
    float turn = smoothstep(.19, .77, abs(axes.y));
    float lean = saturate((hip.y - knee.y) * 5);
    float leanForward = 1 - lean;
    at.x -= turn * (.006 - at.y * .203);
    bool isCrouched = _MilaStride.y > 2.5 && _MilaStance.w == 0 && _MilaStride.z < 1.5;
    bool isFront = _MilaStride.y <= 2.5 && _MilaStance.w == 0 && _MilaStride.z < .5;
    float halfWidth = isCrouched ? lerp(.119,.104,turn) : lerp(.101,.084,turn);
    if (isFront) halfWidth = .109;
    float diagonal = smoothstep(.25,.645,abs(axes.y)) * (1-smoothstep(.74,.97,abs(axes.y)));
    if (_MilaStride.y < 2.5)
    {
        halfWidth += .013 * diagonal;
        at.x += .012 * diagonal;
    }
    float arc = saturate(abs(at.x) / halfWidth);
    float rise = arc * arc;
    float seam = lerp(.008, .041,turn);
    float edge = (at.x - seam) / halfWidth;
    float dip = smoothstep(-.05, .06, edge) * turn;
    float bottom = -.042 + .011 * rise - .011 * exp(-abs(edge) * 11);
    bottom += turn * (leanForward * .022 * edge + .014 * dip);
    if (!isCrouched)
    {
        float cuff = .011 * diagonal;
        bottom = -.034 - cuff * (1 - rise * .49) + .008 * rise - .006 * exp(-abs(edge) * 11);
        bottom += .014 * diagonal * at.x / halfWidth;
    }
    if (isFront)
    {
        float curve = abs(edge) * 2 - 1;
        float kneeLift = lerp(_RightKnee.y, _LeftKnee.y, smoothstep(-.044,.044,at.x));
        float hem = 1 - curve * curve;
        float lift = smoothstep(.245,.39,kneeLift) * smoothstep(.002,.047,abs(at.x));
        bottom = -.058 + .005 * hem + .014 * lift;
        halfWidth -= .009 * smoothstep(-.036,.048,at.y);
    }
    float rounding = isFront ? .009 : lerp(.031,.041,turn);
    float top = isCrouched ? .089 : .06;
    float2 q = float2(abs(at.x) - halfWidth + .012 * smoothstep(.01,.064,at.y),
        max(bottom-at.y, at.y - top + .021 * rise)) + rounding;
    float d = length(max(q,0)) + min(max(q.x,q.y),0) - rounding;
    cloth = (WalkLayer)0;
    if (d > 0) return false;
    float sit = SquatWeight(axes);
    if (sit > .001)
    {
        float2 delta = float2(abs(at.x), at.y);
        float2 centre = float2(.046, -.159 + .116 * sit);
        float2 span = float2(.0444, .078) * (.9 + .1 * sit);
        float2 kneePoint = (delta - centre) / span;
        if (dot(kneePoint,kneePoint) < 1) return false;
    }

    float u = saturate(at.x / halfWidth * .5 + .5);
    float v = saturate((at.y - bottom) / (.088 - bottom));
    if (isFront) v = saturate((at.y - bottom) / .062);
    if (_FootSpan.w < 0) u = 1-u;
    float2 tex = lerp(_ClothBand.xy, _ClothBand.zw, float2(u,v));
    half3 ink = SAMPLE_TEXTURE2D_LOD(_Underlay, sampler_MainTex, _Patch.xy + tex * _StepBasis.zw, 0).rgb;
    float stitch = 1 - smoothstep(.0012,.0027, abs(at.y - bottom - .012));
    float rim = smoothstep(.0013,.0035, -d);
    half3 dye = min(ink,half3(.047,.036,.048)) * (1 - stitch * .43);
    cloth.paint = half4(lerp(half3(.006,.004,.006),dye, rim),1);
    cloth.relief = half4(.5 + at.x * 2.67 * _FootSpan.w,.5 - .15*saturate(-at.y*25), .47, .83);
    cloth.edge = 1 - smoothstep(outline*.73,outline,-d);
    return true;
}

WalkLayer ReadTrack(Varyings i, float outline)
{
    bool first = LeftOnTop(i);
    WalkLayer cloth = (WalkLayer)0;
    bool covered = false;
    bool separate = _MilaPiece.w < 0;
    UNITY_BRANCH if (separate && _Highlight.a <= .01)
    {
        if (_MilaPiece.w < -2.5)
        {
            ReadShorts(i.paper.xy, i.paper.zw, first ? i.leftThigh.zw : i.rightThigh.zw, outline, cloth);
            return cloth;
        }
        bool left = _MilaPiece.w > -1.5;
        return TraceLeg(i.paper.xy, i.paper.zw, left ? i.leftThigh : i.rightThigh,
            left ? i.leftShoe : i.rightShoe, left ? _LeftAnkle.w : _RightAnkle.w, left == first ? 1 : .846, outline, left);
    }
    if (abs(i.paper.y - _GaitRoot.y) < .104)
    {
        covered = ReadShorts(i.paper.xy, i.paper.zw, first ? i.leftThigh.zw : i.rightThigh.zw, outline, cloth);
        if (covered && !separate && (_Highlight.a <= .01 || cloth.edge <= .01)) return cloth;
    }
    WalkLayer nearLayer = TraceLeg(i.paper.xy, i.paper.zw, first ? i.leftThigh : i.rightThigh,
        first ? i.leftShoe : i.rightShoe, first ? _LeftAnkle.w : _RightAnkle.w, 1, outline, first);
    WalkLayer farLayer = TraceLeg(i.paper.xy, i.paper.zw, first ? i.rightThigh : i.leftThigh,
        first ? i.rightShoe : i.leftShoe, first ? _RightAnkle.w : _LeftAnkle.w, .846, outline, !first);
    if (separate)
    {
        if (_MilaPiece.w < -2.5)
        {
            cloth.edge *= 1 - max(nearLayer.paint.a,farLayer.paint.a);
            return cloth;
        }
        bool onTop = (_MilaPiece.w > -1.5) == first;
        WalkLayer result = nearLayer;
        if (!onTop) result = farLayer;
        float other = onTop ? farLayer.paint.a : nearLayer.paint.a;
        result.edge *= 1 - max(cloth.paint.a, other);
        return result;
    }
    if (covered)
    {
        cloth.edge *= 1 - max(nearLayer.paint.a,farLayer.paint.a);
        return cloth;
    }
    if (nearLayer.paint.a > .5)
    {
        nearLayer.edge *= 1 - farLayer.paint.a;
        return nearLayer;
    }
    return farLayer;
}
#endif
