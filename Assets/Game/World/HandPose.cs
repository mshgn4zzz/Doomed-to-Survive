using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial struct HandPose
    {
        public Vector3 Position;
        public Vector3 Euler;
        public Vector3 Support;
        public Vector3 Shift;
        public Vector3 Action;
        public Vector3 Muzzle;
        public Vector3 Sight;
        public float Weight;
        public GripShape Left;
        public Quaternion SupportSpin;
        public Quaternion FeedSpin;
        public float SupportScale;
        public bool IsMagazineVisible;

        public void SetRest(WeaponId slot)
        {
            Weight = 1;
            Left = GripShape.Support;
            SupportScale = 1;
            SupportSpin = Quaternion.identity;
            FeedSpin = Quaternion.identity;
            IsMagazineVisible = slot != WeaponId.Pump;

            switch (slot)
            {
                case WeaponId.Pistol:
                    Position = new Vector3(.138f, -.18f, .387f);
                    Euler = new Vector3(-3.3f, -12.6f, -8);
                    Sight = new Vector3(0, -.138f, .374f);
                    Support = new Vector3(-.033f, -.013f, .016f);
                    SupportSpin = Quaternion.Euler(53, 26, -16);
                    SupportScale = .94f;
                    Muzzle = new Vector3(0, .093f, .22f);
                    break;

                case WeaponId.Carbine:
                    Position = new Vector3(.164f, -.227f, .353f);
                    Euler = new Vector3(-3.3f, -9, -6);
                    Sight = new Vector3(0, -.171f, .324f);
                    Muzzle = new Vector3(0, .099f, .627f);
                    Support = new Vector3(0, .065f, .31f);
                    Weight = .78f;
                    break;

                case WeaponId.Pump:
                    Position = new Vector3(.171f, -.221f, .356f);
                    Euler = new Vector3(-3, -9, -5);
                    Sight = new Vector3(0, -.151f, .345f);
                    Muzzle = new Vector3(0, .106f, .653f);
                    Support = new Vector3(0, .056f, .306f);
                    Weight = 1.56f;
                    break;

                case WeaponId.Knife:
                    Position = new Vector3(.211f, -.177f, .393f);
                    Euler = new Vector3(49, -19, 3.6f);
                    Left = GripShape.Free;
                    Weight = .64f;
                    break;

                case WeaponId.Hatchet:
                    Position = new Vector3(.244f, -.221f, .427f);
                    Euler = new Vector3(27, -18, 3);
                    Left = GripShape.Free;
                    Weight = 1.36f;
                    break;

                case WeaponId.Pipe:
                    Position = new Vector3(.247f, -.249f, .441f);
                    Euler = new Vector3(38, -13, -2);
                    Left = GripShape.Free;
                    Weight = 1.2f;
                    break;
            }
        }

        public void SetMotion(WeaponCycle cycle, float intensity)
        {
            float t = cycle.GetPhase();

            if (cycle.Current.Id == WeaponId.Pistol && cycle.Current.Loaded == 0)
            {
                Action.z = -.049f;
            }

            switch (cycle.Action)
            {
                case WeaponMotion.Draw:
                    float fall = 1 - Mathf.SmoothStep(0, 1, t);
                    Euler += new Vector3(34, 15, -28) * fall;
                    Position += new Vector3(.079f, -.298f, -.032f) * fall;
                    break;

                case WeaponMotion.Fire:
                    SetShot(cycle, t, intensity);
                    break;

                case WeaponMotion.Reload:
                    SetReload(cycle, t);
                    break;

                case WeaponMotion.Quick:
                case WeaponMotion.Heavy:
                case WeaponMotion.Shove:
                    SetSwing(cycle, t);
                    break;
            }
        }

        private void SetShot(WeaponCycle cycle, float phase, float impulse)
        {
            float kick = Weight * impulse;
            float settle = Window(phase, .31f, .61f, .64f, .95f);
            float rise = .169f;
            float angle = 9.6f;

            switch (cycle.Current.Id)
            {
                case WeaponId.Pistol:
                    if (cycle.Current.Loaded != 0)
                    {
                        Action.z = -.049f * Window(phase, 0, .13f, .23f, .43f);
                    }

                    Euler.z += 2.4f * kick - settle;
                    break;

                case WeaponId.Carbine:
                    Action.z = -.078f * Window(phase, 0, .22f, .36f, .86f);
                    Euler.y += cycle.LastKick.Side * 1.24f * kick;
                    angle = 5.2f;
                    rise = .109f;
                    settle *= .46f;
                    break;

                case WeaponId.Pump:
                    float back = Window(phase, .28f, .51f, .547f, .728f);
                    float lockup = Window(phase, .62f, .71f, .718f, .85f);
                    Action.z = -.101f * back;
                    Support.z += Action.z;
                    Euler += new Vector3(-4, 3, -13) * back + new Vector3(2.4f, -1.6f, 4) * lockup;
                    Position += new Vector3(-.033f, .027f, -.051f) * back + Vector3.forward * (.017f * lockup);
                    rise = .27f;
                    break;
            }

            Euler += new Vector3(-angle, .88f, 1.3f) * kick + new Vector3(1.02f, -.31f, -.47f) * settle;
            Position += new Vector3(.004f, rise * .086f, -.057f) * kick;
            Position += new Vector3(0, -.0036f, .006f) * settle;
        }

        private void MoveGrip(Vector3 point, Vector3 spin, float weight)
        {
            Position = Vector3.Lerp(Position, point, weight);
            Euler = Vector3.Lerp(Euler, spin, weight);
        }

        private float Ramp(float phase, float start, float stop)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, stop, phase));
        }

        private float Window(float t, float begin, float top, float drop, float end)
        {
            return Mathf.SmoothStep(0, 1, (t - begin) / (top - begin)) *
                (1 - Mathf.SmoothStep(0, 1, (t - drop) / (end - drop)));
        }
    }
}
