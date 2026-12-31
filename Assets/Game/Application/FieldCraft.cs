using System;
using Landing.Survival;

namespace Landing.Application
{
    public class FieldCraft
    {
        private Survivor _owner;
        private int _hits;
        private float _elapsed;
        private float _seconds;

        public Recipe Plan { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsMade { get; private set; }
        public float Phase { get; private set; }
        public float Elapsed => _elapsed;

        public void Begin(Recipe plan, Survivor owner)
        {
            _owner = owner;
            _hits = owner.Body.Hits;
            _elapsed = 0;
            _seconds = 1.382f;
            if (plan.Result == Item.Filter)
            {
                _seconds = 1.733f;
            }
            else if (plan.Result == Item.Water)
            {
                _seconds = 2.894f;
            }

            Plan = plan;
            IsActive = true;
            IsMade = false;
            Phase = 0;
        }

        public int Reserved(Item item)
        {
            if (IsActive == false || IsMade)
            {
                return 0;
            }

            if (Plan.First == item)
            {
                return Plan.Cost;
            }

            if (Plan.Second == item)
            {
                return Plan.Extra;
            }

            return 0;
        }

        public UseStep Advance(float dt, bool isSafe)
        {
            if (IsActive == false)
            {
                return UseStep.None;
            }

            Vitals body = _owner.Body;
            if (isSafe == false || body.IsDown || body.Hits != _hits || body.Stun > 0)
            {
                Cancel();
                return UseStep.Interrupted;
            }

            _elapsed += Math.Max(0, dt);
            Phase = Math.Min(1, _elapsed / _seconds);
            IsActive = Phase < 1;
            if (IsMade || Phase < .74f)
            {
                return UseStep.None;
            }

            if (Plan.TryMake(_owner.Pack) == false)
            {
                Cancel();
                return UseStep.Interrupted;
            }

            IsMade = true;
            return UseStep.Applied;
        }

        public void Cancel()
        {
            IsActive = false;
            Phase = 0;
        }
    }
}
