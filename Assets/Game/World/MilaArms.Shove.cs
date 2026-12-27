using UnityEngine;

namespace Landing.World
{
    public partial class MilaArms
    {
        public void Defend(Vector3 target, bool isCarbine, float phase)
        {
            float tuck = Ramp(phase, 0, .185f) * (1 - Ramp(phase, .185f, .35f));
            float turn = Ramp(phase, 0, .246f) * (1 - Ramp(phase, .556f, 1));
            float rush = Ramp(phase, .181f, .385f) * (1 - Ramp(phase, .439f, .824f));
            float recoil = Ramp(phase, .411f, .57f) * (1 - Ramp(phase, .582f, .89f));
            float force = rush - .352f * recoil;
            float lean = .041f + .107f * rush - .076f * tuck;
            float bend = -.017f - .03f * rush + .019f * tuck;
            FaceTarget(target, false, isCarbine, lean, bend, .032f * turn);
            var grip = new Vector3(.055f, .042f, .441f);
            var pivot = new Vector3(.058f, -.024f, .325f);
            float twist = -47;
            float roll = -46;

            if (isCarbine)
            {
                grip = new Vector3(.076f, .078f, .318f);
                pivot = new Vector3(.133f, .017f, .312f);
                twist = -78;
                roll = -17;
            }

            var wrist = Vector3.Lerp(grip, pivot, turn);
            wrist += tuck * new Vector3(.008f, -.057f, -.08f);
            wrist += force * new Vector3(-.052f, .028f, .211f);
            Quaternion across = Quaternion.Euler(12 - 26 * turn + 6 * rush, twist * turn - 16 * rush,
                roll * turn - 8 * force);
            Weapon.SetBore(_base + wrist, across);
            Weapon.SetSlide(0);
            Weapon.Magazine.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ShowHands(0, .16f + .53f * tuck + .18f * turn);
        }
    }
}
