#ifndef LANDING_DRAWING_VIEW_INCLUDED
#define LANDING_DRAWING_VIEW_INCLUDED

float2 DrawingRight(float2 right, float strength)
{
    if (strength == 0 || unity_OrthoParams.w > .5) return right;
    float2 forward = -UNITY_MATRIX_V[2].xz;
    float lengthSq = dot(forward, forward);
    if (lengthSq < .0001) return right;
    float2 tangent = float2(forward.y, -forward.x) * rsqrt(lengthSq);
    tangent *= dot(right, tangent) < 0 ? -1 : 1;
    float amount = smoothstep(.136, .6, abs(dot(right, forward))) * strength;
    return normalize(lerp(right, tangent, amount));
}

#endif
