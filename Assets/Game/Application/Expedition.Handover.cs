using System;
using Landing.Combat;
using Landing.Survival;

namespace Landing.Application
{
    public partial class Expedition
    {
        public Handover Gift { get; } = new Handover();

        public TransferResult OfferMeal(Item item, bool isTogether, bool isSafe)
        {
            TransferResult result = CheckHandover(isTogether, isSafe);
            if (result != TransferResult.Done)
            {
                return result;
            }

            if (IsMeal(item) == false || Mila.Body.CanUse(item) == false)
            {
                return TransferResult.NotNeeded;
            }

            if (Player.Pack.Count(item) == 0)
            {
                return TransferResult.Missing;
            }

            Gift.Begin(Player, Mila, item, 1, false, false);
            return TransferResult.Done;
        }

        public TransferResult RequestSupplies(bool isAmmunition, bool isTogether, bool isSafe)
        {
            TransferResult result = CheckHandover(isTogether, isSafe);
            if (result != TransferResult.Done)
            {
                return result;
            }

            if (isAmmunition)
            {
                if (CanShareAmmo() == false)
                {
                    return TransferResult.Missing;
                }

                int count = Math.Min(Arms.Current.Capacity, GetSpareRounds());
                Gift.Begin(Mila, Player, Arms.Current.Ammo, count, true, true);
            }
            else
            {
                if (TryChooseProvision(out Item food) == false)
                {
                    return TransferResult.Missing;
                }

                Gift.Begin(Mila, Player, food, 1, true, false);
            }

            return TransferResult.Done;
        }

        public TransferResult Deliver(Item item, int found, bool isTogether, bool isSafe)
        {
            TransferResult result = CheckHandover(isTogether, isSafe);
            if (result != TransferResult.Done)
            {
                return result;
            }

            int limit = 1;
            switch (item)
            {
                case Item.PistolRounds:
                    limit = Arms.Kit.Get(WeaponId.Pistol).Capacity;
                    break;

                case Item.RifleRounds:
                    limit = Arms.Kit.Get(WeaponId.Carbine).Capacity;
                    break;

                case Item.Shells:
                    limit = Arms.Kit.Get(WeaponId.Pump).Capacity;
                    break;

                case Item.Water:
                case Item.Stew:
                case Item.Bandage:
                case Item.Tablets:
                    break;

                default:
                    return TransferResult.NotNeeded;
            }

            int amount = Math.Min(found, Math.Min(limit, Mila.Pack.Count(item)));
            if (amount <= 0)
            {
                return TransferResult.Missing;
            }

            Gift.Begin(Mila, Player, item, amount, true, limit > 1, true);
            return TransferResult.Done;
        }

        public UseStep AdvanceHandover(float dt, bool isTogether, bool isSafe)
        {
            bool isForCamp = Gift.IsActive && Gift.IsForCamp;
            UseStep step = Gift.Advance(dt, isTogether, isSafe);
            if (isForCamp && Gift.IsActive == false && Gift.IsAccepted && step != UseStep.Interrupted)
            {
                StartUse(Item.Bedroll, true, isTogether, isSafe);
            }

            if (step != UseStep.Applied)
            {
                return step;
            }

            if (Gift.IsInventory)
            {
                if (Player.Pack.Count(Item.Lamp) == 0)
                {
                    IsLampOn = false;
                }

                return step;
            }

            if (Gift.IsFromMila == false)
            {
                StartUse(Gift.Item, true, isTogether, isSafe, UseIntent.Share);
            }
            else if (Gift.IsDelivery)
            {
                History.Remember(SharedMoment.Errand);
            }
            else if (Gift.IsAmmunition)
            {
                History.Remember(SharedMoment.OfferedRounds);
            }
            else
            {
                RememberFood(Gift.Item);
            }

            return step;
        }

        private TransferResult CheckHandover(bool isTogether, bool isSafe)
        {
            if (isTogether == false)
            {
                return TransferResult.TooFar;
            }

            if (IsPairStanding() == false)
            {
                return TransferResult.Down;
            }

            if (isSafe == false)
            {
                return TransferResult.Unsafe;
            }

            if (PlayerUse.IsActive || MilaUse.IsActive || Gift.IsActive || Cooking.IsActive || Craft.IsActive ||
                Arms.Action != WeaponMotion.Ready || PartnerArms.IsReloading ||
                Player.Body.Stun > 0 || Mila.Body.Stun > 0)
            {
                return TransferResult.Busy;
            }

            return TransferResult.Done;
        }

        private bool IsMeal(Item item)
        {
            return item == Item.Water || item == Item.Stew || item == Item.Milk ||
                item == Item.Broth || item == Item.SweetDrink;
        }

        private void RememberFood(Item food)
        {
            if (food == Item.Water || food == Item.SweetDrink)
            {
                History.Remember(SharedMoment.OfferedWater);
            }
            else
            {
                History.Remember(SharedMoment.OfferedFood);
            }
        }
    }
}
