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

        public UseStep AdvanceHandover(float dt, bool isTogether, bool isSafe)
        {
            UseStep step = Gift.Advance(dt, isTogether, isSafe);
            if (step != UseStep.Applied)
            {
                return step;
            }

            if (Gift.IsFromMila == false)
            {
                StartUse(Gift.Item, true, isTogether, isSafe, UseIntent.Share);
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

            if (PlayerUse.IsActive || MilaUse.IsActive || Gift.IsActive || Cooking.IsActive ||
                Arms.Action != WeaponMotion.Ready || Player.Body.Stun > 0 || Mila.Body.Stun > 0)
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
