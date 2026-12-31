using System;
using Landing.Survival;

namespace Landing.Application
{
    public class ItemUse
    {
        private int _hits;
        private int _targetHits;
        private float _elapsed;
        private float _duration;

        public Item Item { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsApplied { get; private set; }
        public bool IsHelping { get; private set; }
        public bool IsAutomatic { get; private set; }
        public bool IsReceived { get; private set; }
        public float Phase { get; private set; }
        public float Elapsed => _elapsed;
        public bool IsCamping => IsActive && Item == Item.Bedroll;
        public bool IsSleeping => IsCamping && Phase >= .463f && Phase < .824f;

        public void Begin(Item item, Vitals actor, Vitals target, UseIntent intent, bool isMila)
        {
            Item = item;
            IsHelping = intent == UseIntent.Assist || intent == UseIntent.Tend;
            IsAutomatic = intent == UseIntent.Recover || intent == UseIntent.Tend;
            IsReceived = intent == UseIntent.Share;
            _hits = actor.Hits;
            _targetHits = target.Hits;
            _elapsed = 0;
            Phase = 0;
            _duration = GetDuration(item);
            if (isMila && item == Item.Bedroll)
            {
                _duration = 5.41f;
            }

            IsApplied = false;
            IsActive = true;
        }

        public UseStep Advance(float seconds, Vitals actor, Vitals target, bool isInReach, bool isSafe)
        {
            if (IsActive == false || seconds <= 0)
            {
                return UseStep.None;
            }

            bool isHurt = actor.IsDown || actor.Hits != _hits || actor.Stun > 0;
            bool isInterrupted = IsHelping && (isInReach == false || target.Hits != _targetHits || target.Stun > 0);
            bool isBlocked = Item == Item.Bedroll && isSafe == false;

            if (isHurt || isBlocked || isInterrupted && IsApplied == false)
            {
                Cancel();
                return UseStep.Interrupted;
            }

            _elapsed += seconds;
            Phase = Math.Min(1, _elapsed / _duration);
            IsActive = Phase < 1;

            if (IsApplied || Phase < GetContact())
            {
                return UseStep.None;
            }

            return UseStep.Applied;
        }

        public void Confirm()
        {
            IsApplied = true;
        }

        public void Cancel()
        {
            IsActive = false;
            Phase = 0;
        }

        private float GetDuration(Item item)
        {
            switch (item)
            {
                case Item.Rattle:
                    return .86f;

                case Item.Dressing:
                    return 2.03f;

                case Item.SweetDrink:
                    return 1.38f;

                case Item.Broth:
                    return 1.89f;

                case Item.Lamp:
                    return .56f;

                case Item.Water:
                    return 1.64f;

                case Item.Tablets:
                    return 1.33f;

                case Item.Bandage:
                    return 1.86f;

                case Item.Medkit:
                    return 2.26f;

                case Item.Stew:
                    return 2.04f;

                case Item.Milk:
                    return 1.74f;

                case Item.Bedroll:
                    return 2.48f;

                default:
                    throw new ArgumentOutOfRangeException(nameof(item));
            }
        }

        private float GetContact()
        {
            switch (Item)
            {
                case Item.Lamp:
                    return .49f;

                case Item.Dressing:
                case Item.Bandage:
                case Item.Medkit:
                    return .73f;

                case Item.Bedroll:
                    return .82f;

                default:
                    return .61f;
            }
        }
    }
}
