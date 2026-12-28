using UnityEngine;

namespace Landing.World
{
    public partial class MilaArms
    {
        public void Reload(Vector3 target, bool isLow, bool isCarbine, float phase, bool isDry = true)
        {
            float tuck = Ramp(phase, 0, .183f) * (1 - Ramp(phase, .817f, 1));
            float extract = Ramp(phase, .192f, .311f) * (1 - Ramp(phase, .592f, .69f));
            float exchange = Ramp(phase, .266f, .419f) * (1 - Ramp(phase, .467f, .597f));
            float seat = Ramp(phase, .667f, .692f) * (1 - Ramp(phase, .702f, .779f));
            float chamber = Ramp(phase, .807f, .832f) * (1 - Ramp(phase, .839f, .89f));
            float pinch = Ramp(phase, .041f, .171f) * (1 - Ramp(phase, .728f, .882f));
            float empty = 1 - Ramp(phase, .801f, .844f);
            if (isDry == false)
            {
                chamber = 0;
                empty = 0;
            }
            float lean = .043f - .021f * tuck + .034f * exchange;
            float bend = -.016f - .034f * exchange + .007f * seat;
            FaceTarget(target, isLow, isCarbine, lean, bend, .018f + .034f * tuck);
            float reach = .568f;
            float lateral = .018f;
            float lift = .115f;
            float free = .17f;
            float roll = -36;
            Vector3 position = new Vector3(.067f, .021f, .33f);

            if (isCarbine)
            {
                reach = .329f;
                lateral = .078f;
                lift = .114f;
                free = .253f;
                roll = -42;
                position = new Vector3(.129f, .008f, .318f);
                empty *= Ramp(phase, .724f, .781f);
            }

            if (isLow)
            {
                exchange *= .654f;
            }

            Vector3 sight = Vector3.Lerp(new Vector3(lateral, lift, reach), position, tuck);
            sight += new Vector3(.01f, .032f, -.012f) * seat;
            sight += new Vector3(.007f, -.018f, .022f) * chamber;
            sight += new Vector3(0, -.024f, -.022f) * extract;
            Quaternion angle = Quaternion.Euler(-14 * tuck - 3.14f * seat, -27 * tuck, roll * tuck + 4 * exchange);
            Weapon.SetBore(_base + sight, angle);
            Weapon.SetSlide(empty);
            _isEmpty = false;
            Vector3 travel = Vector3.down * (free * extract);
            travel += new Vector3(-.136f, -.179f, -.132f) * exchange;

            if (isCarbine)
            {
                travel += Vector3.forward * (.088f * extract);
            }
            else
            {
                travel -= Vector3.forward * (.042f * extract);
            }

            float flip = Ramp(phase, .38f, .47f) * (1 - Ramp(phase, .47f, .58f));
            Quaternion loose = Quaternion.Euler(27 * exchange, 12 * extract - 61 * flip, 18 * exchange);
            Weapon.Magazine.SetLocalPositionAndRotation(travel, loose);
            float rack = 0;
            if (isDry)
            {
                rack = Ramp(phase, .691f, .761f) * (1 - Ramp(phase, .849f, .955f));
            }

            ShowHands(pinch, -.029f + .21f * exchange, rack);
        }
    }
}
