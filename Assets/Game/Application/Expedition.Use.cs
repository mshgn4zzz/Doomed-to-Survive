using Landing.Survival;

namespace Landing.Application
{
    public partial class Expedition
    {
        public bool IsBeingTreated()
        {
            return MilaUse.IsActive && MilaUse.IsHelping;
        }

        public TransferResult StandWatch(bool isTogether, bool isSafe)
        {
            TransferResult result = CheckHandover(isTogether, isSafe);
            if (result != TransferResult.Done)
            {
                return result;
            }

            if (Mila.Pack.Count(Item.Bedroll) == 0)
            {
                if (Player.Pack.Count(Item.Bedroll) == 0)
                {
                    return TransferResult.Missing;
                }

                Gift.BeginCamp(Player, Mila);
                return TransferResult.Done;
            }

            return StartUse(Item.Bedroll, true, isTogether, isSafe);
        }

        public TransferResult StartHealing(bool isMila, bool isHelping, bool isTogether)
        {
            if (isHelping && isTogether == false)
            {
                return TransferResult.TooFar;
            }

            Survivor doctor = GetPerson(isMila);
            Vitals target = GetPerson(isHelping != isMila).Body;
            UseIntent intent = UseIntent.Self;

            if (doctor.Body.IsDown || target.IsDown)
            {
                return TransferResult.Down;
            }

            if (isHelping)
            {
                intent = UseIntent.Assist;
            }

            if (doctor.TryChooseRemedy(target, 100, out Item choice))
            {
                return StartUse(choice, isMila, isTogether, true, intent);
            }

            if (target.CanUse(Item.Medkit) == false)
            {
                return TransferResult.NotNeeded;
            }

            return StartUse(Item.Medkit, isMila, isTogether, true, intent);
        }

        public TransferResult StartUse(Item item, bool isMila, bool isTogether, bool isSafe,
            UseIntent intent = UseIntent.Self)
        {
            bool isAutomatic = intent == UseIntent.Recover || intent == UseIntent.Tend;
            bool isHelping = intent == UseIntent.Assist || intent == UseIntent.Tend;
            bool isContact = isHelping || isMila && isAutomatic == false;

            bool isReceived = intent == UseIntent.Share;

            if (Craft.IsActive && (isMila || isHelping))
            {
                return TransferResult.Busy;
            }

            if (Cooking.IsActive || Gift.IsActive && (isReceived == false || Gift.IsAccepted == false))
            {
                return TransferResult.Busy;
            }

            if (isReceived && (isMila == false || IsMeal(item) == false))
            {
                return TransferResult.NotNeeded;
            }

            if (isContact && isTogether == false)
            {
                return TransferResult.TooFar;
            }

            ItemUse use = GetUse(isMila);
            Survivor actor = GetPerson(isMila);
            Survivor target = GetPerson(isHelping != isMila);

            if (actor.Body.IsDown || target.Body.IsDown)
            {
                return TransferResult.Down;
            }

            if (use.IsActive || actor.Body.Stun > 0 || isHelping && target.Body.Stun > 0 ||
                (isMila == false || isHelping) && Arms.IsAttacking())
            {
                return TransferResult.Busy;
            }

            if (actor.Pack.Count(item) == 0)
            {
                return TransferResult.Missing;
            }

            if (isHelping && item != Item.Medkit && item != Item.Bandage &&
                item != Item.Dressing && item != Item.Tablets)
            {
                return TransferResult.NotNeeded;
            }

            if (item == Item.Bedroll && isSafe == false)
            {
                return TransferResult.Unsafe;
            }

            bool isTool = item == Item.Bedroll || (item == Item.Lamp || item == Item.Rattle) && isMila == false;

            if (isTool == false && target.Body.CanUse(item) == false)
            {
                return TransferResult.NotNeeded;
            }

            ItemUse other = GetUse(isMila == false);

            if (other.IsActive && (other.IsHelping || isHelping))
            {
                if (other.IsAutomatic == false || isAutomatic)
                {
                    return TransferResult.Busy;
                }

                other.Cancel();
            }

            if (isMila == false || isHelping)
            {
                Arms.Cancel();
            }

            use.Begin(item, actor.Body, target.Body, intent, isMila);
            return TransferResult.Done;
        }

        public UseStep AdvanceUse(bool isMila, float dt, bool isTogether, bool isSafe)
        {
            ItemUse use = GetUse(isMila);

            if (use.IsActive == false)
            {
                return UseStep.None;
            }

            Survivor actor = GetPerson(isMila);
            Survivor target = GetPerson(use.IsHelping != isMila);
            bool isInReach = isTogether && target.Body.IsDown == false;
            UseStep step = use.Advance(dt, actor.Body, target.Body, isInReach, isSafe);

            if (step != UseStep.Applied)
            {
                return step;
            }

            if (actor.Pack.Count(use.Item) == 0)
            {
                use.Cancel();
                return UseStep.Interrupted;
            }

            if (use.Item == Item.Lamp)
            {
                IsLampOn = IsLampOn == false;
            }
            else if (use.Item == Item.Rattle)
            {
                actor.Pack.TryRemove(Item.Rattle, 1);
            }
            else if (use.Item == Item.Bedroll)
            {
                actor.Body.Sleep();
                if (isMila && isTogether && Player.Body.IsDown == false && PlayerUse.IsActive == false)
                {
                    History.Remember(SharedMoment.Watch);
                }
            }
            else if (target.Body.TryUse(actor.Pack, use.Item) == false)
            {
                use.Cancel();
                return UseStep.Interrupted;
            }

            use.Confirm();

            if (isMila && use.IsHelping)
            {
                History.Remember(SharedMoment.TookCare);
            }
            else if (use.IsReceived && (use.Item == Item.Broth || use.Item == Item.SweetDrink))
            {
                History.Remember(SharedMoment.SharedCup);
            }

            return UseStep.Applied;
        }

        public void CancelUses()
        {
            PlayerUse.Cancel();
            MilaUse.Cancel();
            Gift.Cancel();
            Cooking.Cancel();
            Craft.Cancel();
        }

        private bool IsReservedForUse(Item item, bool isMila)
        {
            ItemUse use = GetUse(isMila);
            return isMila && Craft.Reserved(item) > 0 || Cooking.Reserved(item, isMila) > 0 ||
                Gift.IsReserved(item, isMila) ||
                use.IsActive && use.IsApplied == false && use.Item == item;
        }

        private Survivor GetPerson(bool isMila)
        {
            if (isMila)
            {
                return Mila;
            }

            return Player;
        }

        private ItemUse GetUse(bool isMila)
        {
            if (isMila)
            {
                return MilaUse;
            }

            return PlayerUse;
        }
    }
}
