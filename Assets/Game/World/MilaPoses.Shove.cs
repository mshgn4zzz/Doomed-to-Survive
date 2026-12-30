using UnityEngine;

namespace Landing.World
{
    public partial class MilaPoses
    {
        public void Defend(Vector3 target, bool isCarbine, float phase)
        {
            SetWeapon(MilaMotion.Push, target, isCarbine);
            float tuck = Ramp(phase, 0, .185f) * (1 - Ramp(phase, .185f, .35f));
            float rush = Ramp(phase, .181f, .385f) * (1 - Ramp(phase, .439f, .824f));
            float recoil = Ramp(phase, .411f, .57f) * (1 - Ramp(phase, .582f, .89f));
            float reach = rush - .352f * recoil;
            var stance = new Vector4(.023f + .067f * reach - .045f * tuck, -.01f - .017f * rush,
                .017f * reach, 1);
            if (phase >= .187f && phase < .708f)
            {
                Draw("Push", stance, 1, IsFacingLeft());
            }
            else
            {
                DrawWeapon(false, false, stance);
            }

            AlignShot(target, false, -1, .32f + .68f * reach, 0);
        }
    }
}
