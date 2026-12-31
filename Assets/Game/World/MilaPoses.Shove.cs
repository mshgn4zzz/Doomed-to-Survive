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
            var stance = new Vector4(.006f + .014f * reach - .019f * tuck, -.003f - .006f * rush,
                .002f * reach, 1);
            if (phase >= .187f && phase < .708f)
            {
                string[] row = _ink.Views.Brace;
                if (isCarbine)
                {
                    row = _ink.Views.BraceRifle;
                }

                _ink.ShowDirection(row, _frame.forward, _observer.position, 1, isRelief: IsRelief, stance: stance);
            }
            else
            {
                DrawWeapon(false, false, stance);
            }

            AlignShot(target, false, .32f + .68f * reach, 0);
        }
    }
}
