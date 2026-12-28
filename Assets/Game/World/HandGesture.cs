using UnityEngine;

namespace Landing.World
{
    public struct HandGesture
    {
        public Vector3 Wrist;
        public Quaternion Rotation;
        public FingerPose Shape;
        public float Elbow;

        public HandGesture(Vector3 wrist, Vector3 toward, Vector3 palm, FingerPose fingers, float elbow = 0)
        {
            Wrist = wrist;
            Rotation = Quaternion.LookRotation(toward, palm);
            Shape = fingers;
            Elbow = elbow;
        }

        public HandGesture Blend(HandGesture next, float amount)
        {
            HandGesture value = this;
            value.Wrist = Vector3.Lerp(Wrist, next.Wrist, amount);
            value.Rotation = Quaternion.Slerp(Rotation, next.Rotation, amount);
            value.Elbow = Mathf.Lerp(Elbow, next.Elbow, amount);

            if (amount >= .46f)
            {
                value.Shape = next.Shape;
            }

            return value;
        }
    }
}
