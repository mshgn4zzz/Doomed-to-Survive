using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public abstract class InkGesture
    {
        public WristPose Right { get; protected set; }
        public WristPose Left { get; protected set; }
        public float Spread { get; protected set; }
        public Vector4 Reaction { get; protected set; }
        public Vector4 Gaze { get; protected set; }
        public Vector4 Ears { get; protected set; }
        public Vector3 Head { get; protected set; }
        public float Tail { get; protected set; }
        public Mood Feeling { get; protected set; }
        public bool IsBlinking { get; protected set; }
        public virtual float SleeveLift => 0;
        public virtual float Reach => 1;
        public virtual float Support => 1;

        public virtual float GetArmRoom(float side)
        {
            return 0;
        }

        public virtual float GetWrap(float side)
        {
            return 0;
        }

        protected WristPose GetRest(float side)
        {
            float x = .211f;
            if (side < 0)
            {
                x = -.207f;
            }

            return new WristPose(GripDrawing.Rest, new Vector3(x, -.298f, 0), -88, .003f);
        }

        protected Vector3 GetPocketPosition(Vector3 start, float side, float time)
        {
            float shift = Ramp(time, .123f, .673f);
            float lower = Ramp(time, 0, .621f);
            float around = Ramp(time, .405f, .943f);
            float store = Ramp(time, .814f, .997f);
            float radius = .267f;
            float depth = .264f;
            if (side < 0)
            {
                radius = .363f;
                depth = .455f;
            }

            float distance = Mathf.Min(start.z, -.205f);
            float front = Mathf.Lerp(start.z, distance, Ramp(time, 0, .292f));
            var position = new Vector3(Mathf.Lerp(start.x, side * radius, shift),
                Mathf.Lerp(start.y, -.23f, lower) + .043f * Ramp(time, .381f, .574f), Mathf.Lerp(front, depth, around));
            var pocket = new Vector3(side * .062f, -.253f, depth);
            return TuckToBelt(Vector3.Lerp(position, pocket, store));
        }

        protected Vector3 TuckToBelt(Vector3 position)
        {
            position.y -= .451f * Mathf.Max(0, position.z);
            return position;
        }

        protected WristPose GetPocketGrip(WristPose grip, float side, float time)
        {
            float bend = Mathf.LerpAngle(grip.Angle, -62, Ramp(time, 0, .588f));
            var grasp = new WristPose(grip.Drawing, grip.Contact, bend, grip.Radius);
            var rest = new WristPose(GripDrawing.Rest, new Vector3(.18f * side, -.268f, .013f), -77, .017f);
            return grasp.MoveTo(rest, Ramp(time, .829f, .994f));
        }

        protected float Ramp(float time, float start, float end)
        {
            float phase = Mathf.InverseLerp(start, end, time);
            return Mathf.SmoothStep(0, 1, phase);
        }

        protected void FollowTools(Vector3 centre, float phase, float focus, float nod)
        {
            float turn = Mathf.Clamp(centre.x * 17, -3.1f, 3.1f);
            float down = Mathf.Clamp(4.14f - 10.4f * centre.y, -1.4f, 3.65f);
            Gaze = new Vector4(turn * focus, down * focus, 0, 0);
            Head = new Vector3(turn * .0014f, -.009f * nod, turn * .019f - .023f * nod);
            Ears = new Vector4(.81f - turn * .22f, .714f + turn * .213f, .56f, -turn * .408f);
            Tail = Mathf.Sin(phase * 11.6f - .76f) * .066f;
            Feeling = Mood.Listening;
            IsBlinking = phase > .735f && phase < .781f;
        }
    }
}
