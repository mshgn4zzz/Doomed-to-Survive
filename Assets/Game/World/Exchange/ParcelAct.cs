using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class ParcelAct
    {
        private const float FrameRate = 8;
        private readonly string[] _small = { "AcceptSmall", "WeighSmall", "InspectSmall", "ApproveSmall" };
        private readonly string[] _basket = { "OfferBoth", "HeavyLoad", "CountLoad", "BigThanks" };
        private readonly string[] _long = { "LevelStock", "TiltStock", "SightStock", "TeaseStock" };
        private readonly string[] _pack = { "LevelStock", "HeavyLoad", "CountLoad", "BigThanks" };
        private int _beat;

        public Quaternion Spin { get; private set; }
        public float Size { get; private set; }
        public float Mechanism { get; private set; }
        public float Sway { get; private set; }
        public bool IsPistol { get; private set; }
        public bool IsCarbine { get; private set; }
        public bool IsStowed { get; private set; }
        public bool IsPresent { get; private set; }

        public string GetDrawing(Handover gift)
        {
            IsPistol = gift.IsWeapon && gift.Weapon.Id == WeaponId.Pistol;
            IsCarbine = gift.IsWeapon && gift.Weapon.Id == WeaponId.Carbine;
            bool isWide = gift.IsBundle || gift.Item == Item.Bedroll || gift.Item == Item.Medkit;
            string[] set = _small;
            if (gift.IsWeapon && IsPistol == false)
            {
                set = _long;
            }
            else if (gift.IsBundle)
            {
                set = _basket;
            }
            else if (isWide)
            {
                set = _pack;
            }

            IsStowed = false;
            Mechanism = 0;
            Sway = 0;
            float time = gift.Reaction;
            if (gift.IsFromMila)
            {
                time = .63f * (1 - Mathf.InverseLerp(.08f, .43f, gift.Phase));
                IsStowed = gift.IsInventory && (gift.Phase < .09f || gift.Phase >= .867f);
            }
            else if (gift.IsInventory)
            {
                IsStowed = gift.Phase < .179f || time >= .926f;
            }
            else
            {
                time = .267f * Mathf.InverseLerp(.66f, .945f, gift.Phase);
            }

            IsPresent = gift.IsFromMila != gift.IsAccepted && IsStowed == false;
            _beat = Mathf.FloorToInt(gift.Elapsed * FrameRate);
            int index = 0;
            if (time >= .649f)
            {
                index = 3;
            }
            else if (time >= .348f)
            {
                index = 2;
            }
            else if (time >= .122f)
            {
                index = 1;
            }

            if (time >= .858f && set == _long)
            {
                index = 0;
            }

            if (IsStowed)
            {
                return "Idle";
            }

            if (gift.IsFromMila == false && gift.IsBundle == false && gift.IsWeapon == false && index == 2)
            {
                switch (gift.Item)
                {
                    case Item.Bandage:
                    case Item.Dressing:
                    case Item.Tablets:
                    case Item.Cloth:
                        return "SortSmall";

                    case Item.Water:
                    case Item.RawWater:
                    case Item.Lamp:
                    case Item.SweetDrink:
                        return "WeighSmall";

                    case Item.Milk:
                    case Item.Broth:
                    case Item.Stew:
                        return "PourCheck";
                }
            }

            if (IsPistol)
            {
                if (time >= .858f)
                {
                    return "Grin";
                }

                if (index == 3)
                {
                    return "FakeShot";
                }

                if (index == 2)
                {
                    return "StudyGrip";
                }

                return "GetGrip";
            }

            return set[index];
        }

        public void Inspect(Handover gift, string drawing)
        {
            Size = 1;
            Spin = Quaternion.Euler(-14, -27, 4);
            bool isLooking = drawing == "InspectSmall" || drawing == "SightStock" ||
                drawing == "TeaseStock" || drawing == "SortSmall" || drawing == "CountLoad";
            float turn = 0;
            if (gift.IsFromMila == false && gift.Reaction > .105f && gift.Reaction < .851f)
            {
                turn = Mathf.Sin(_beat * .57f);
            }

            if (gift.IsBundle)
            {
                Size = .741f;
                Sway = turn * .568f;
                Spin = Quaternion.Euler(-7 + 4 * turn, 15 + turn * 11, -3 * turn);
            }
            else if (gift.IsWeapon)
            {
                InspectWeapon(gift, drawing, turn);
            }
            else if (gift.Item == Item.Medkit || gift.Item == Item.Bedroll)
            {
                Spin = Quaternion.Euler(-6, -16 + 19 * turn, -5 * turn);
                if (gift.Item == Item.Medkit && isLooking)
                {
                    Mechanism = 1;
                }

                if (gift.Item == Item.Bedroll)
                {
                    Size = .815f;
                }
            }
            else if (gift.Item == Item.Lamp)
            {
                Spin = Quaternion.Euler(12, 72 + 37 * turn, 6);
                if (gift.Reaction > .31f && gift.Reaction < .65f)
                {
                    Mechanism = 1;
                }
            }
            else if (gift.Item == Item.Water || gift.Item == Item.RawWater)
            {
                Spin = Quaternion.Euler(-4, 17 + 55 * turn, 7 - turn * 14);
            }
            else if (gift.Item == Item.Broth || gift.Item == Item.SweetDrink)
            {
                Spin = Quaternion.Euler(-2, -28 + 29 * turn, 0);
            }
            else if (gift.IsAmmunition)
            {
                Spin = Quaternion.Euler(-18, 19 + 39 * turn, 9 * turn);
            }
            else
            {
                Spin = Quaternion.Euler(-8 + 14 * turn, -23 + 58 * turn, 6 - 13 * turn);
                if (drawing == "SortSmall")
                {
                    Spin = Quaternion.Euler(-3, 76, 11);
                }
            }
        }

        public string GetBite(ItemUse use)
        {
            IsStowed = use.Phase >= .928f;
            IsPresent = IsStowed == false;
            if (IsStowed)
            {
                return "BigThanks";
            }

            if (use.Phase < .27f || use.Phase >= .81f)
            {
                return "WeighSmall";
            }

            if (use.Phase < .412f || use.Phase >= .708f)
            {
                return "PourCheck";
            }

            if (use.Phase < .561f)
            {
                return "TasteSmall";
            }

            return "SipSmall";
        }

        public void Sip(Item item, string pose)
        {
            Size = 1;
            Spin = Quaternion.Euler(-4, 1, 7);
            if (item == Item.Water && pose == "PourCheck")
            {
                Spin = Quaternion.Euler(8, 0, 37);
            }

            if (pose == "SipSmall" || pose == "TasteSmall")
            {
                float angle = 29;
                if (pose == "SipSmall")
                {
                    angle = 48;
                }

                if (item == Item.Water)
                {
                    angle += 46;
                }

                Spin = Quaternion.Euler(18, 0, -angle);
            }
        }

        public Vector3 GetWeaponSeat(WeaponId id, string drawing)
        {
            if (id == WeaponId.Pistol)
            {
                return Spin * new Vector3(0, .027f, 0) * Size;
            }

            float reach = .133f;
            float radius = .026f;
            float rise = 0;
            switch (id)
            {
                case WeaponId.Pump:
                case WeaponId.Carbine:
                    rise = .078f;
                    radius = .052f;
                    break;

                case WeaponId.Knife:
                    reach = .093f;
                    radius = .018f;
                    break;

                case WeaponId.Pipe:
                    reach = .176f;
                    break;

                case WeaponId.Hatchet:
                    reach = .082f;
                    break;
            }

            if (drawing == "TiltStock")
            {
                reach += .013f;
            }

            Vector3 axis = Vector3.up * reach;
            if (rise > 0)
            {
                axis = new Vector3(0, rise, reach);
            }

            return Spin * axis * Size - Vector3.up * radius * Size;
        }

        private void InspectWeapon(Handover gift, string drawing, float turn)
        {
            if (IsPistol)
            {
                Size = MilaStowage.PistolScale;
            }
            else if (IsCarbine)
            {
                Size = MilaStowage.RifleScale;
            }
            else
            {
                Size = .827f;
            }

            if (gift.Weapon.IsMelee)
            {
                Spin = Quaternion.Euler(-4, 17 + 13 * turn, -87 + 4 * turn);
                if (drawing == "TiltStock")
                {
                    Spin = Quaternion.Euler(2, 19, -46);
                }

                return;
            }

            Spin = Quaternion.Euler(2 - 3 * turn, 81 + 11 * turn, -55 - 15 * turn);
            if (drawing == "TiltStock")
            {
                Spin = Quaternion.Euler(-38, 82, -64);
            }
            else if (IsPistol)
            {
                Spin = Quaternion.Euler(8 * turn, 74 + 18 * turn, -10 + 3 * turn);
                if (drawing == "FakeShot")
                {
                    Spin = Quaternion.Euler(-15, 180, -5);
                }
                else if (drawing == "StudyGrip")
                {
                    Spin = Quaternion.Euler(-28, 62, -5);
                }
            }
            else if (drawing == "TeaseStock")
            {
                Spin = Quaternion.Euler(-4, 109, -43);
            }

            if (gift.Reaction >= .395f && gift.Reaction < .527f)
            {
                Mechanism = 1;
            }
        }
    }
}
