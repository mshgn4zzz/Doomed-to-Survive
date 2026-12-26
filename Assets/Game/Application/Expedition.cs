using System;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;

namespace Landing.Application
{
    public partial class Expedition
    {
        public Expedition(Workshop bench, Loadout kit)
        {
            Workshop = bench;
            Arms = new WeaponCycle(Player, kit);
            Supply(Player, 3);
            Supply(Mila, 1);
            Mila.Pack.Add(Item.Bandage, 1);
            Player.Pack.Add(Item.Scrap, 3);
            Player.Pack.Add(Item.Tape, 1);
            Player.Pack.Add(Item.Cloth, 4);
            Player.Pack.Add(Item.RawWater, 2);
            Player.Pack.Add(Item.Lamp, 1);
            Mila.Body.SpendNeeds(23, 28, 17);
        }

        public SharedHistory History { get; } = new SharedHistory();
        public Survivor Player { get; } = new Survivor();
        public Survivor Mila { get; } = new Survivor();
        public WeaponCycle Arms { get; }
        public Workshop Workshop { get; }
        public Order Order { get; private set; }
        public Plan Activity { get; private set; }
        public int Kills { get; private set; }
        public int Rescues { get; private set; }
        public CompanionArms PartnerArms { get; } = new CompanionArms();
        public int Ammunition => PartnerArms.Current.Loaded;
        public bool IsHoldingFire { get; private set; }
        public bool IsLampOn { get; private set; }

        public void Advance(float seconds)
        {
            Player.Body.Advance(seconds);
            Mila.Body.Advance(seconds);
            History.Advance(seconds);
        }

        public void Command(Order order)
        {
            Order = order;
            History.Resume();
        }

        public void SetActivity(Plan plan)
        {
            Activity = plan;
        }

        public void ChangeFireOrder()
        {
            IsHoldingFire = IsHoldingFire == false;
        }

        public void ChangeLight()
        {
            if (Player.Pack.Count(Item.Lamp) > 0 && Player.Body.IsDown == false)
            {
                IsLampOn = IsLampOn == false;
            }
        }

        public void RegisterKill()
        {
            Kills++;
            History.Remember(SharedMoment.SawFight);
        }

        public bool TryRescue(Survivor target)
        {
            if (target != Player && target != Mila)
            {
                return false;
            }

            if (target == Player && Mila.Body.IsDown || target == Mila && Player.Body.IsDown)
            {
                return false;
            }

            if (target.Body.TryRevive() == false)
            {
                return false;
            }

            Rescues++;

            if (target == Mila)
            {
                History.Remember(SharedMoment.SavedMila);
            }
            else
            {
                History.Remember(SharedMoment.SavedPlayer);
            }

            return true;
        }

        public bool TryCompanionShot()
        {
            if (Mila.Body.IsDown || Ammunition <= 0 || IsHoldingFire)
            {
                return false;
            }

            return PartnerArms.Current.TryFire();
        }

        public void ReloadCompanion()
        {
            if (Mila.Body.IsDown == false)
            {
                PartnerArms.Current.Load(Mila.Pack, false);
            }
        }

        public TransferResult Exchange(Item item, bool isFromMila, bool isTogether)
        {
            if (isTogether == false)
            {
                return TransferResult.TooFar;
            }

            if (Player.Body.IsDown || Mila.Body.IsDown)
            {
                return TransferResult.Down;
            }

            Survivor from = Player;
            Survivor to = Mila;

            if (isFromMila)
            {
                from = Mila;
                to = Player;
            }

            int count = Math.Min(GetBundle(item), from.Pack.Count(item));

            if (from.Pack.TrySend(to.Pack, item, count) == false)
            {
                return TransferResult.Missing;
            }

            if (Player.Pack.Count(Item.Lamp) == 0)
            {
                IsLampOn = false;
            }

            return TransferResult.Done;
        }

        public TransferResult Use(Item item, bool isMila, bool isTogether, bool isSafe)
        {
            if (isMila && isTogether == false)
            {
                return TransferResult.TooFar;
            }

            Survivor who = Player;

            if (isMila)
            {
                who = Mila;
            }

            if (who.Body.IsDown)
            {
                return TransferResult.Down;
            }

            if (who.Pack.Count(item) == 0)
            {
                return TransferResult.Missing;
            }

            if (item == Item.Lamp && isMila == false)
            {
                ChangeLight();
                return TransferResult.Done;
            }

            if (item == Item.Bedroll)
            {
                if (isSafe == false)
                {
                    return TransferResult.Unsafe;
                }

                who.Body.Sleep();
                return TransferResult.Done;
            }

            if (who.Body.TryUse(who.Pack, item))
            {
                return TransferResult.Done;
            }

            return TransferResult.NotNeeded;
        }

        public void Supply(Survivor person, int sets)
        {
            person.Pack.Add(Item.PistolRounds, sets * 16);
            person.Pack.Add(Item.RifleRounds, sets * 30);
            person.Pack.Add(Item.Shells, sets * 6);
            person.Pack.Add(Item.Stew, sets);
            person.Pack.Add(Item.Water, sets);
            person.Pack.Add(Item.Bandage, sets);
        }

        private int GetBundle(Item item)
        {
            switch (item)
            {
                case Item.PistolRounds:
                    return 8;

                case Item.RifleRounds:
                    return 15;

                case Item.Shells:
                    return 5;

                default:
                    return 1;
            }
        }
    }
}
