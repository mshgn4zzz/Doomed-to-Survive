using UnityEngine;

namespace Landing.World
{
    public partial class MilaPoses
    {
        public void TakeSupply(SupplyPoint point, float phase, bool isLow)
        {
            _ink.SetFootOffset(Vector3.zero);
            Pickup.Prepare(point);
            Begin(MilaMotion.Collect, Pickup.Aim, Pickup);
            bool isLeft = IsFacingLeft();
            var stance = new Vector4(0, 0, 0, 3);

            if (isLow)
            {
                string pose = "SpotFind";
                if (phase >= .552f)
                {
                    pose = "CheckFind";
                }
                else if (phase >= .373f)
                {
                    pose = "GripFind";
                }
                else if (phase >= .193f)
                {
                    pose = "ReachFind";
                }

                float size = .634f;
                if (pose == "ReachFind")
                {
                    size = .622f;
                }
                else if (pose == "GripFind")
                {
                    size = .609f;
                }

                Draw(pose, stance, size, isLeft);
                Vector3 contact = _ink.GetPalm(.281f, .103f, .078f);
                if (_ink.Current == "CheckFind")
                {
                    contact = _ink.GetPalm(.287f, .541f, .117f);
                }

                Pickup.PickUp(contact, phase, _ink.Current == "CheckFind", _observer.position);
                return;
            }

            string drawing = "SpotShelf";
            if (phase >= .552f)
            {
                drawing = "CheckShelf";
                if (point.Station == Station.Weapon)
                {
                    drawing = "SightStock";
                }
            }
            else if (phase >= .363f)
            {
                drawing = "ReachShelf";
                if (Pickup.Aim.y - _ink.Pivot.position.y > 1.16f)
                {
                    drawing = "HighShelf";
                }
            }
            else if (phase >= .174f)
            {
                drawing = "ReachShelf";
            }

            Draw(drawing, stance, 1, isLeft);
            Vector3 palm = _ink.GetPalm(.203f, .584f, .074f);
            bool isRaised = _ink.Current == "CheckShelf" || _ink.Current == "SightStock";
            if (_ink.Current == "HighShelf")
            {
                palm = _ink.GetPalm(.291f, .699f, .077f);
            }
            else if (_ink.Current == "CheckShelf")
            {
                palm = _ink.GetPalm(.101f, .673f, .13f);
            }
            else if (_ink.Current == "SightStock")
            {
                palm = _ink.GetPalm(0, .652f, .214f);
            }

            Pickup.PickUp(palm, phase, isRaised, _observer.position);
        }
    }
}
