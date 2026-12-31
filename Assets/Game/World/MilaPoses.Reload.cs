using UnityEngine;

namespace Landing.World
{
    public partial class MilaPoses
    {
        public void Reload(Vector3 target, bool isLow, bool isCarbine, float phase, bool isDry = true)
        {
            SetWeapon(MilaMotion.Reload, target, isCarbine);
            ReloadPhase = phase;
            float tuck = Ramp(phase, 0, .183f) * (1 - Ramp(phase, .817f, 1));
            float exchange = Ramp(phase, .266f, .419f) * (1 - Ramp(phase, .467f, .597f));
            float seat = Ramp(phase, .667f, .692f) * (1 - Ramp(phase, .702f, .779f));
            float chamber = 0;
            if (isDry)
            {
                chamber = Ramp(phase, .807f, .832f) * (1 - Ramp(phase, .839f, .89f));
            }

            float dip = -.009f - .023f * exchange + .012f * seat - .008f * chamber;
            var stance = new Vector4(.022f - .012f * tuck + .017f * exchange, dip, .01f + .02f * tuck, 1);
            if (isLow)
            {
                stance.y -= .044f * tuck;
                stance.z += .041f * tuck;
                DrawWeapon(true, false, stance);
            }
            else if (phase < .165f || phase > .769f)
            {
                DrawWeapon(false, phase > .947f, stance);
            }
            else
            {
                string[] row = _ink.Views.Reload;
                if (isCarbine)
                {
                    row = _ink.Views.ReloadRifle;
                }

                _ink.ShowDirection(row, _frame.forward, _observer.position, 1, isRelief: IsRelief, stance: stance);
            }

            AlignShot(target, isLow, 1 - tuck, 0);
        }
    }
}
