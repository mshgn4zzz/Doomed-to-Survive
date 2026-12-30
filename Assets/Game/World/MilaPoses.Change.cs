using UnityEngine;

namespace Landing.World
{
    public partial class MilaPoses
    {
        public void Aim(Vector3 target, bool isLow, bool isCarbine, float readiness, float step = -1)
        {
            Vector4 stride = Vector4.zero;
            if (step >= 0)
            {
                stride = new Vector4(Mathf.Repeat(step, 4), 1, 0, 0);
            }

            Aim(target, isLow, isCarbine, readiness, stride);
        }

        public void Aim(Vector3 target, bool isLow, bool isCarbine, float readiness, Vector4 stride,
            MilaPace pace = default)
        {
            float raised = Mathf.SmoothStep(0, 1, readiness);
            float time = _fired;
            if (isCarbine)
            {
                time *= 1.68f;
            }

            float recoil = Ramp(time, 0, .043f) * (1 - Ramp(time, .044f, .218f));
            float brake = Ramp(time, .148f, .214f) * (1 - Ramp(time, .214f, .328f));
            float snap = recoil - .241f * brake;
            SetWeapon(MilaMotion.Aim, target, isCarbine);
            var stance = new Vector4(.024f * raised - snap * .023f, -.009f * raised + .012f * snap,
                .01f * raised + .006f * snap, 1);
            DrawWeapon(isLow, raised >= .58f, stance, stride, pace);
            AlignShot(target, isLow, raised, snap);
        }

        public void Guard(Vector3 target, bool isCarbine, bool isLow, bool isCalm, Vector4 stride = default,
            MilaPace pace = default)
        {
            SetWeapon(MilaMotion.Guard, target, isCarbine);
            var stance = new Vector4(.014f, -.005f + .0021f * Mathf.Sin(_breath), .009f, 1);
            if (isCalm)
            {
                stance.w = 2;
            }

            DrawWeapon(isLow, false, stance, stride, pace);
            AlignShot(target, isLow, 0, 0);
        }

        public void Transition(Vector3 target, bool isArmingCarbine, float phase)
        {
            bool isCarbine = isArmingCarbine == (phase >= .427f);
            float dip = Mathf.Sin(phase * Mathf.PI);
            SetWeapon(MilaMotion.Switch, target, isCarbine);
            var stance = new Vector4(.023f + .017f * dip, -.01f - .027f * dip, .013f + .019f * dip, 1);
            DrawWeapon(false, phase < .147f || phase >= .827f, stance);
            AlignShot(target, false, 1 - dip, 0);
        }

        private void SetWeapon(MilaMotion motion, Vector3 target, bool isCarbine)
        {
            Begin(motion, target);
            MilaFirearm selected = _pistol;
            if (isCarbine)
            {
                selected = _carbine;
            }

            if (Weapon != selected)
            {
                Weapon?.Hide();
                Weapon = selected;
                _fired = 1;
            }
        }

        private void DrawWeapon(bool isLow, bool isAiming, Vector4 stance, Vector4 stride = default,
            MilaPace pace = default)
        {
            string[] row = _ink.Views.Pistol;
            string aim = "Aim";
            string kneel = "Kneel";
            if (Weapon.IsCarbine)
            {
                row = _ink.Views.Rifle;
                aim = "AimRifle";
                kneel = "KneelRifle";
            }

            Vector3 view = _observer.position - _ink.Pivot.position;
            _ink.Views.Select(row, _frame.forward, view);
            if (isLow && stride.y == 0)
            {
                stance.w = .704f;
                Draw(kneel, stance, .704f, _ink.Views.IsMirrored);
                return;
            }

            if (stride.y > 0)
            {
                stride.z = _ink.Views.Column;
            }

            float scale = 1;
            if (stride.y > 2.5f)
            {
                scale = .719f;
            }

            if (isAiming && _ink.Views.Column > 0 && _ink.Views.Column < 4)
            {
                _ink.ShowPose(aim, _ink.Views.IsMirrored, scale, _frame.forward, stance, IsRelief,
                    stride: stride, pace: pace);
                return;
            }

            _ink.ShowDirection(row, _frame.forward, _observer.position, scale, isRelief: IsRelief,
                stride: stride, stance: stance, pace: pace);
        }

        private void AlignShot(Vector3 target, bool isLow, float raised, float snap)
        {
            Vector3 chest = new Vector3(0, 1.261f, .011f);
            float gait = _ink.Stride.y;
            if (gait > 0)
            {
                Vector4 hips = _ink.GetHips();
                chest = new Vector3(-hips.x * 1.77f, 1.231f + (hips.y - .47f) * 1.77f, .023f);
                if (gait > 1.5f)
                {
                    chest.y -= .035f;
                }
            }
            else if (isLow)
            {
                chest = new Vector3(0, .729f, .128f);
            }

            float angle = 13.43f;
            float stroke = .057f;
            var hold = new Vector3(.018f, .115f, .568f);
            if (Weapon.IsCarbine)
            {
                hold = new Vector3(.078f, .115f, .329f);
                angle = 6.31f;
                stroke = .045f;
            }

            Vector3 sight = chest + hold + new Vector3(0, -.016f * raised, .043f * raised);
            sight += Vector3.up * (.0034f * Mathf.Sin(_breath));
            sight += (1 - raised) * new Vector3(.027f, -.181f, -.141f);
            Vector3 axis = _frame.InverseTransformPoint(target) - sight;
            axis.z = Mathf.Max(.19f, axis.z);
            axis.y = Mathf.Clamp(axis.y, -axis.z * .737f, axis.z * .934f);
            Quaternion motion = Quaternion.Euler((1 - raised) * 32 - angle * snap, snap * .72f, -snap * 3.6f);
            sight += new Vector3(0, .018f, -stroke) * snap;
            Weapon.SetBore(sight, Quaternion.LookRotation(axis) * motion);
            Weapon.AlignFlash(_ink);
        }
    }
}
