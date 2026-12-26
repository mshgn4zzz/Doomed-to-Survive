using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public struct HandPose
    {
        public Vector3 Position;
        public Vector3 Euler;
        public Vector3 Support;
        public Vector3 Shift;
        public Vector3 Action;
        public Vector3 Muzzle;
        public Vector3 Sight;
        public float Weight;
        public bool IsHolding;

        public void SetRest(WeaponId slot)
        {
            Weight = 1;
            IsHolding = true;

            switch (slot)
            {
                case WeaponId.Pistol:
                    Position = new Vector3(.149f, -.205f, .372f);
                    Euler = new Vector3(-2, -11, -7);
                    Sight = new Vector3(0, -.138f, .374f);
                    Support = new Vector3(-.039f, -.014f, .017f);
                    Muzzle = new Vector3(0, .093f, .22f);
                    break;

                case WeaponId.Carbine:
                    Position = new Vector3(.172f, -.247f, .318f);
                    Euler = new Vector3(-3.3f, -9, -6);
                    Sight = new Vector3(0, -.171f, .324f);
                    Muzzle = new Vector3(0, .099f, .627f);
                    Support = new Vector3(0, .065f, .31f);
                    Weight = .78f;
                    break;

                case WeaponId.Pump:
                    Position = new Vector3(.183f, -.232f, .335f);
                    Euler = new Vector3(-3, -9, -5);
                    Sight = new Vector3(0, -.151f, .345f);
                    Muzzle = new Vector3(0, .106f, .653f);
                    Support = new Vector3(-.012f, .055f, .302f);
                    Weight = 1.56f;
                    break;

                case WeaponId.Knife:
                    Position = new Vector3(.211f, -.177f, .393f);
                    Euler = new Vector3(49, -19, 3.6f);
                    IsHolding = false;
                    Weight = .64f;
                    break;

                case WeaponId.Hatchet:
                    Position = new Vector3(.244f, -.221f, .427f);
                    Euler = new Vector3(27, -18, 3);
                    IsHolding = false;
                    Weight = 1.36f;
                    break;

                case WeaponId.Pipe:
                    Position = new Vector3(.247f, -.249f, .441f);
                    Euler = new Vector3(38, -13, -2);
                    IsHolding = false;
                    Weight = 1.2f;
                    break;
            }
        }

        public void SetMotion(WeaponCycle cycle, float intensity)
        {
            float t = cycle.GetPhase();

            switch (cycle.Action)
            {
                case WeaponMotion.Draw:
                    float fall = 1 - Mathf.SmoothStep(0, 1, t);
                    Euler += new Vector3(34, 15, -28) * fall;
                    Position += new Vector3(.079f, -.298f, -.032f) * fall;
                    break;

                case WeaponMotion.Fire:
                    SetShot(cycle.Current.Id, t, intensity);
                    break;

                case WeaponMotion.Reload:
                    SetReload(cycle.Current.Id, t);
                    break;

                case WeaponMotion.Quick:
                case WeaponMotion.Heavy:
                case WeaponMotion.Shove:
                    SetSwing(cycle, t);
                    break;
            }
        }

        private void SetShot(WeaponId id, float t, float impulse)
        {
            float kick = Weight * impulse;
            Euler += new Vector3(-10.2f, 1.1f, 3.3f) * kick;
            Position += new Vector3(.005f, .019f, -.064f) * kick;

            if (id == WeaponId.Pistol || id == WeaponId.Carbine)
            {
                Action.z -= .052f * Mathf.Sin(Mathf.PI * Mathf.Min(1, t * 1.77f));
            }

            if (id == WeaponId.Pump)
            {
                float rack = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - .36f) / .42f));
                Action.z -= .091f * rack;
                Support.z += Action.z;
                Euler.z -= 15 * rack;
                Euler.x -= 7 * rack;
            }
        }

        private void SetReload(WeaponId id, float phase)
        {
            float lift = Window(phase, 0, .21f, .71f, 1);
            float release = Window(phase, .15f, .38f, .46f, .668f);
            float click = Window(phase, .71f, .805f, .839f, .927f);
            float push = Mathf.Sin(Mathf.PI * Mathf.Clamp01((phase - .543f) / .17f));

            switch (id)
            {
                case WeaponId.Pistol:
                    Euler += new Vector3(-24, -23, 36) * lift;
                    Position += new Vector3(.011f, .085f, -.041f) * lift;
                    Shift += new Vector3(-.023f, -.314f, -.067f) * release;
                    Support += new Vector3(.031f, -.082f, -.032f) * lift + Shift;
                    Support += new Vector3(-.024f, .175f, .061f) * click;
                    Action.z -= .047f * click;
                    break;

                case WeaponId.Carbine:
                    Euler += new Vector3(-18, -36, 44) * lift;
                    Position += new Vector3(.062f, .111f, .047f) * lift;
                    Shift += new Vector3(-.021f, -.29f, .062f) * release;
                    Support += new Vector3(-.016f, -.14f, -.161f) * lift + Shift;
                    Action.z -= .091f * click;
                    Support += new Vector3(-.058f, .157f, -.051f) * click;
                    break;

                case WeaponId.Pump:
                    Euler += new Vector3(-14, -25, 62) * lift;
                    Position += new Vector3(.052f, .089f, .049f) * lift;
                    Shift = new Vector3(0, .052f, .006f) * push;
                    Shift.y -= .151f * (1 - Window(phase, .19f, .51f, .72f, .91f));
                    Support += new Vector3(-.016f, -.097f, -.199f) * lift + Shift;
                    break;
            }

            Position.y += .011f * push;
            Euler.x += push * 4.5f;
        }

        private void SetSwing(WeaponCycle arms, float t)
        {
            float near = arms.GetContactPoint();
            float wind = Mathf.SmoothStep(0, 1, t / (near * .7f));
            float finish = Mathf.SmoothStep(0, 1, (t - near * .66f) / (near * .64f));
            float release = 1 - Mathf.SmoothStep(0, 1, (t - near * 1.28f) / (1 - near * 1.28f));
            float reach = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - near * .65f) / (.75f * near)));
            float raise = wind * release;

            if (arms.Action == WeaponMotion.Shove)
            {
                Euler += new Vector3(12, -54, 27) * raise;
                Position += new Vector3(-.079f, .096f, -.049f) * raise + Vector3.forward * (.245f * reach);
                return;
            }

            bool isHeavy = arms.Action == WeaponMotion.Heavy;
            float side = 1;

            if (arms.SwingCount % 2 == 0)
            {
                side = -1;
            }

            if (arms.Current.Id == WeaponId.Knife && isHeavy)
            {
                Euler = Vector3.Lerp(Euler, new Vector3(89, -4, 17), raise);
                Position += new Vector3(-.129f, .128f, -.056f) * raise + Vector3.forward * (.278f * reach);
                return;
            }

            Vector3 start = new Vector3(side * .32f, -.08f, .35f);
            Vector3 end = new Vector3(-side * .19f, -.25f, .43f);
            Vector3 windup = new Vector3(-14, side * 35, side * -40);
            Vector3 slash = new Vector3(81, -side * 58, side * 48);

            if (isHeavy)
            {
                start = new Vector3(side * .232f, .121f, .346f);
                end = new Vector3(-side * .142f, -.27f, .51f);
                windup = new Vector3(-44, side * 26, side * -23);
                slash = new Vector3(113, -side * 33, side * 34);
            }

            if (arms.Current.Id == WeaponId.Knife)
            {
                start = new Vector3(side * .228f, -.151f, .314f);
                end = new Vector3(-side * .124f, -.081f, .479f);
                windup = new Vector3(39, side * 19, -side * 32);
                slash = new Vector3(79, -side * 48, side * 26);
            }
            else if (arms.Current.Id == WeaponId.Pipe)
            {
                float radius = .317f;

                if (isHeavy)
                {
                    radius = .423f;
                }

                start = new Vector3(side * radius, -.029f, .296f);
                end = new Vector3(-side * radius * .78f, -.179f, .44f);
                windup = new Vector3(13, side * 52, -side * 58);
                slash = new Vector3(72, -side * 54, side * 53);
            }

            Vector3 trail = Vector3.Lerp(start, end, finish) + new Vector3(0, .044f, .135f) * reach;
            Position = Vector3.Lerp(Position, trail, raise);
            Euler = Vector3.Lerp(Euler, Vector3.Lerp(windup, slash, finish), raise);
        }

        private float Window(float t, float begin, float top, float drop, float end)
        {
            return Mathf.SmoothStep(0, 1, (t - begin) / (top - begin)) *
                (1 - Mathf.SmoothStep(0, 1, (t - drop) / (end - drop)));
        }
    }
}
