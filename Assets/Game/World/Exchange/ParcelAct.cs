using Landing.Application;
using Landing.Combat;
using Landing.Survival;

namespace Landing.World
{
    public class ParcelAct
    {
        private readonly string[] _drawings = new string[4];
        private Handover _gift;
        private int _revision = -1;
        private string _ready;

        public bool IsPistol { get; private set; }
        public bool IsCarbine { get; private set; }
        public bool IsStowed { get; private set; }

        public string GetDrawing(Handover gift)
        {
            if (_gift != gift || gift.Revision != _revision)
            {
                Prepare(gift);
            }

            IsStowed = false;
            if (gift.IsInventory)
            {
                if (gift.IsFromMila)
                {
                    IsStowed = gift.Phase < .09f || gift.Phase >= .867f;
                }
                else
                {
                    IsStowed = gift.Phase < .179f || gift.Reaction >= .926f;
                }
            }

            if (IsStowed)
            {
                return "Idle";
            }

            if (gift.IsFromMila == gift.IsAccepted)
            {
                return _ready;
            }

            if (gift.IsFromMila)
            {
                if (gift.Phase < .265f)
                {
                    return _drawings[1];
                }

                return _drawings[0];
            }

            if (gift.IsInventory == false)
            {
                if (gift.Phase >= .808f)
                {
                    return _drawings[1];
                }

                return _drawings[0];
            }

            return _drawings[ChooseReaction(gift)];
        }

        public bool IsIllustrated(string drawing)
        {
            return drawing == _drawings[0] || drawing == _drawings[1] ||
                drawing == _drawings[2] || drawing == _drawings[3];
        }

        private void Prepare(Handover gift)
        {
            _gift = gift;
            _revision = gift.Revision;
            IsPistol = gift.IsWeapon && gift.Weapon.Id == WeaponId.Pistol;
            IsCarbine = gift.IsWeapon && gift.Weapon.Id == WeaponId.Carbine;
            _ready = "AcceptSmall";
            string sheet;
            if (gift.IsWeapon)
            {
                sheet = "Pass" + gift.Weapon.Id;
                if (IsPistol == false)
                {
                    _ready = "LevelStock";
                }
            }
            else if (gift.IsBundle)
            {
                sheet = ChooseBasket(gift);
                _ready = "OfferBoth";
            }
            else
            {
                sheet = "Pass" + gift.Item;
                if (gift.Item == Item.Medkit || gift.Item == Item.Bedroll)
                {
                    _ready = "OfferBoth";
                }
            }

            for (int i = 0; i < _drawings.Length; i++)
            {
                _drawings[i] = sheet + (i + 1);
            }
        }

        private int ChooseReaction(Handover gift)
        {
            float time = gift.Reaction;
            if (time < .122f)
            {
                return 0;
            }

            if (gift.IsBundle)
            {
                return ChooseStep(time, .362f, .648f);
            }

            if (IsPistol)
            {
                return ChooseStep(time, .621f, .822f);
            }

            if (gift.IsWeapon)
            {
                return ChooseStep(time, .371f, .647f);
            }

            switch (gift.Item)
            {
                case Item.RawWater:
                    if (time > .695f)
                    {
                        return 1;
                    }

                    return ChooseStep(time, .346f, 1);

                case Item.Lamp:
                    return ChooseStep(time, .513f, .703f);

                case Item.Medkit:
                    return ChooseStep(time, .208f, .593f);

                case Item.Rattle:
                case Item.Shells:
                    return ChooseStep(time, .334f, .622f);

                default:
                    return ChooseStep(time, .348f, .649f);
            }
        }

        private int ChooseStep(float time, float inspect, float finish)
        {
            if (time >= finish)
            {
                return 3;
            }

            if (time >= inspect)
            {
                return 2;
            }

            return 1;
        }

        private string ChooseBasket(Handover gift)
        {
            int cups = gift.GetAmount(Item.Broth) + gift.GetAmount(Item.SweetDrink);
            if (cups >= 5)
            {
                return "PassFull";
            }

            if (cups >= 2)
            {
                return "PassHot";
            }

            int food = gift.GetAmount(Item.Water) + gift.GetAmount(Item.Stew) + gift.GetAmount(Item.Milk);
            int workshop = gift.GetAmount(Item.Tape) + gift.GetAmount(Item.Scrap) + gift.GetAmount(Item.Cloth);
            int medicine = gift.GetAmount(Item.Medkit) + gift.GetAmount(Item.Bandage) +
                gift.GetAmount(Item.Dressing) + gift.GetAmount(Item.Tablets);
            int ammo = gift.GetPackages(Item.PistolRounds) + gift.GetPackages(Item.RifleRounds) +
                gift.GetPackages(Item.Shells);

            if (food >= 2 && food > workshop && food > medicine && food > ammo)
            {
                return "PassFood";
            }

            if (workshop >= 2 && workshop > food && workshop > medicine && workshop > ammo)
            {
                return "PassTools";
            }

            if (medicine >= 2 && medicine > workshop && medicine > food && medicine > ammo)
            {
                return "PassMedical";
            }

            if (ammo >= 2 && ammo > workshop && ammo > food && ammo > medicine)
            {
                return "PassAmmo";
            }

            return "PassBundle";
        }
    }
}
