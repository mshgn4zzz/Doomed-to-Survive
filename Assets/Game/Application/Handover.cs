using System;
using Landing.Survival;

namespace Landing.Application
{
    public class Handover
    {
        private const float Contact = .608f;
        private Survivor _sender;
        private Survivor _receiver;
        private int _givenHits;
        private int _takenHits;
        private float _elapsed;
        private float _duration;

        public Item Item { get; private set; }
        public int Amount { get; private set; }
        public bool IsFromMila { get; private set; }
        public bool IsAmmunition { get; private set; }
        public bool IsDelivery { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsAccepted { get; private set; }
        public float Phase { get; private set; }

        public void Begin(Survivor sender, Survivor receiver, Item item, int amount, bool isFromMila,
            bool isAmmunition, bool isDelivery = false)
        {
            _sender = sender;
            _receiver = receiver;
            _givenHits = sender.Body.Hits;
            _takenHits = receiver.Body.Hits;
            _elapsed = 0;
            _duration = .865f;
            Item = item;
            Amount = amount;
            IsFromMila = isFromMila;
            IsAmmunition = isAmmunition;
            IsDelivery = isDelivery;
            IsActive = true;
            IsAccepted = false;
            Phase = 0;

            if (isFromMila)
            {
                _duration = 1.09f;
            }
        }

        public bool IsReserved(Item item, bool isMila)
        {
            return IsActive && IsAccepted == false && IsFromMila == isMila && Item == item;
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
            IsActive = Phase < 1;

            if (IsAccepted || Phase < Contact)
            {
                return UseStep.None;
            }

            if (_sender.Pack.TrySend(_receiver.Pack, Item, Amount) == false)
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

        private bool IsInterrupted(Vitals body, int hits)
        {
            return body.Hits != hits || body.IsDown || body.Stun > 0;
        }
    }
}
