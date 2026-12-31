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
            var stance = new Vector4(0, 0, 0, 1);
            if (isLow)
            {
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
