using System;
using Landing.Combat;
using Landing.Survival;

namespace Landing.Application
{
    public class Handover
    {
        public const float Contact = .608f;
        private Survivor _sender;
        private Survivor _receiver;
        private int _givenHits;
        private int _takenHits;
        private float _elapsed;
        private float _duration;
        private float _inspectTime;
        private Handful _supplies = new Handful();
        private WeaponCycle _arsenal;
        private CompanionArms _carrier;

        public Item Item { get; private set; }
        public int Amount { get; private set; }
        public bool IsFromMila { get; private set; }
        public bool IsAmmunition { get; private set; }
        public bool IsDelivery { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsAccepted { get; private set; }
        public float Phase { get; private set; }
        public float Reaction { get; private set; }
        public float Elapsed => _elapsed;
        public float Progress { get; private set; }
        public bool IsForCamp { get; private set; }
        public bool IsInventory { get; private set; }
        public bool IsBundle { get; private set; }
        public Weapon Weapon { get; private set; }
        public bool IsWeapon { get; private set; }
        public int Kinds => _supplies.Count;
        public int Revision { get; private set; }

        public void Begin(Survivor sender, Survivor receiver, Item item, int amount, bool isFromMila,
            bool isAmmunition, bool isDelivery = false)
        {
            _supplies.Clear();
            _supplies.Pack(item, amount);
            BeginDelivery(sender, receiver, isFromMila);
            IsAmmunition = isAmmunition;
            IsDelivery = isDelivery;
        }

        public void BeginCamp(Survivor sender, Survivor receiver)
        {
            var bed = new Handful();
            bed.Pack(Item.Bedroll, 1);
            BeginPack(sender, receiver, bed, false, false);
            IsForCamp = true;
        }

        public void BeginPack(Survivor sender, Survivor receiver, Handful contents, bool isFromMila, bool isBundle)
        {
            _supplies = contents.Copy();
            BeginDelivery(sender, receiver, isFromMila);
            IsInventory = true;
            IsBundle = isBundle;
            IsAmmunition = Item == Item.PistolRounds || Item == Item.RifleRounds || Item == Item.Shells;
            _duration = 1.078f;
            if (isBundle)
            {
                _duration = 1.332f;
            }

            if (isFromMila == false)
            {
                _inspectTime = GetInspectTime();
            }
        }

        public void BeginWeapon(Survivor sender, Survivor receiver, WeaponCycle arsenal, CompanionArms carrier,
            WeaponId weapon, bool isFromMila)
        {
            _supplies.Clear();
            BeginDelivery(sender, receiver, isFromMila);
            _arsenal = arsenal;
            _carrier = carrier;
            IsInventory = true;
            Weapon = arsenal.Kit.Get(weapon);
            IsWeapon = true;
            _duration = 1.283f;
            if (isFromMila == false)
            {
                _inspectTime = 2.71f;
                if (Weapon.IsMelee == false)
                {
                    _inspectTime = 3.434f;
                }
            }
        }

        public Item GetItem(int index)
        {
            return _supplies.GetItem(index);
        }

        public int GetBundle(Item item)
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

        public int GetPackages(Item item)
        {
            int amount = GetAmount(item);
            if (amount < 1)
            {
                return 0;
            }

            return 1 + (amount - 1) / GetBundle(item);
        }

        public int GetAmount(Item item)
        {
            return _supplies.GetAmount(item);
        }

        public bool IsReserved(Item item, bool isMila)
        {
            return IsActive && IsAccepted == false && IsFromMila == isMila && _supplies.GetAmount(item) > 0;
        }

        public UseStep Advance(float seconds, bool isTogether, bool isSafe)
        {
            if (IsActive == false)
            {
                return UseStep.None;
            }

            if (isTogether == false || isSafe == false || IsInterrupted(_sender.Body, _givenHits) ||
                IsInterrupted(_receiver.Body, _takenHits))
            {
                Cancel();
                return UseStep.Interrupted;
            }

            _elapsed += Math.Max(0, seconds);
            Phase = Math.Min(1, _elapsed / _duration);
            float length = _duration;
            if (_inspectTime > 0)
            {
                float contact = _duration * Contact;
                Reaction = Math.Clamp((_elapsed - contact) / _inspectTime, 0, 1);
                length = contact + _inspectTime;
            }

            Progress = Math.Min(1, _elapsed / length);
            IsActive = Progress < 1;

            if (IsAccepted || Phase < Contact)
            {
                return UseStep.None;
            }

            if (TryDeliver() == false)
            {
                Cancel();
                return UseStep.Interrupted;
            }

            IsAccepted = true;
            return UseStep.Applied;
        }

        public void Cancel()
        {
            IsActive = false;
            Phase = 0;
        }

        private void BeginDelivery(Survivor sender, Survivor receiver, bool isFromMila)
        {
            Revision++;
            _sender = sender;
            _receiver = receiver;
            _givenHits = sender.Body.Hits;
            _takenHits = receiver.Body.Hits;
            _elapsed = 0;
            _duration = .865f;
            Item = default;
            Amount = 1;
            if (_supplies.Count > 0)
            {
                Item = _supplies.GetItem(0);
                Amount = _supplies.GetAmount(Item);
            }

            _inspectTime = 0;
            _arsenal = null;
            _carrier = null;
            Weapon = null;
            IsWeapon = false;
            IsFromMila = isFromMila;
            IsInventory = false;
            IsForCamp = false;
            IsBundle = false;
            IsAmmunition = false;
            IsDelivery = false;
            Reaction = 0;
            Progress = 0;
            IsActive = true;
            IsAccepted = false;
            Phase = 0;

            if (isFromMila)
            {
                _duration = 1.09f;
            }
        }

        private bool TryDeliver()
        {
            if (IsWeapon)
            {
                return _carrier.TryExchange(_arsenal, Weapon.Id, IsFromMila);
            }

            return _supplies.TrySend(_sender.Pack, _receiver.Pack);
        }

        private float GetInspectTime()
        {
            if (IsBundle)
            {
                return 2.638f;
            }

            switch (Item)
            {
                case Item.Stew:
                case Item.Milk:
                case Item.Broth:
                case Item.Bedroll:
                case Item.Lamp:
                    return 2.211f;

                case Item.Scrap:
                case Item.Shells:
                case Item.Tape:
                case Item.Rattle:
                    return 1.944f;

                default:
                    return 1.728f;
            }
        }

        private bool IsInterrupted(Vitals body, int hits)
        {
            return body.Hits != hits || body.IsDown || body.Stun > 0;
        }
    }
}
