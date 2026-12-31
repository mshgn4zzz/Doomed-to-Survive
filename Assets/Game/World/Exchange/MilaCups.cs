using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public class MilaCups : InkGesture
    {
        public void Hold(PairCooking cooking, SharedMeal meal, Transform stage, float lift, float crouch)
        {
            float swap = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.394f, .528f, meal.Phase));
            float height = -.054f + .096f * lift - .342f * crouch;
            float depth = -.141f - .046f * lift + .112f * crouch;
            float space = .064f + .009f * (1 - lift);
            Vector3 first = stage.TransformPoint(-space, height, depth - .019f * (1 - swap));
            Vector3 second = stage.TransformPoint(space, height, depth - .019f * swap);
            cooking.Show(meal, first, second);
            Vector3 right = stage.InverseTransformPoint(cooking.First.Cup.TransformPoint(-.077f, 0, 0));
            Vector3 left = stage.InverseTransformPoint(cooking.Second.Cup.TransformPoint(-.077f, 0, 0));
            Right = new WristPose(GripDrawing.Pinch, right, 39, .022f, .281f * crouch);
            Left = new WristPose(GripDrawing.Pinch, left, 39, .022f, .281f * crouch);
            Spread = .25f;
            FollowTools(Vector3.Lerp(right, left, swap), meal.Phase, .9f * lift, lift);
            if (meal.IsMade)
            {
                Feeling = Mood.Grateful;
                Reaction = new Vector4(0, 0, 1, .61f * lift);
            }
            else
            {
                Reaction = Vector4.zero;
            }
        }
    }
}
