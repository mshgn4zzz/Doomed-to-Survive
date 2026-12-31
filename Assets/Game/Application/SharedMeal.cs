using System;
using Landing.Survival;

namespace Landing.Application
{
    public class SharedMeal
    {
        private const float Portion = .724f;
        private Survivor _player;
        private Survivor _mila;
        private int _playerHits;
        private int _milaHits;
        private float _elapsed;
        private float _duration;

        public SharedRecipe Plan { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsMade { get; private set; }
        public float Phase { get; private set; }
        public float Elapsed => _elapsed;

        public void Begin(SharedRecipe plan, Survivor player, Survivor mila)
        {
            Plan = plan;
            _player = player;
            _mila = mila;
            _playerHits = player.Body.Hits;
            _milaHits = mila.Body.Hits;
            IsActive = true;
            IsMade = false;
            Phase = 0;
            _elapsed = 0;
            _duration = 3.42f;

            if (plan.Result == Item.Water)
            {
                _duration = 3.946f;
            }
        }

        public int Reserved(Item item, bool isMila)
        {
            if (IsActive && IsMade == false)
            {
                return Plan.GetCost(item, isMila);
            }

            return 0;
        }

        public UseStep Advance(float dt, bool isTogether, bool isSafe)
        {
            if (IsActive == false)
            {
                return UseStep.None;
            }

            if (isTogether == false || isSafe == false || IsHurt(_player.Body, _playerHits) ||
                IsHurt(_mila.Body, _milaHits))
            {
                Cancel();
                return UseStep.Interrupted;
            }

            _elapsed += Math.Max(0, dt);
            Phase = Math.Min(1, _elapsed / _duration);
            IsActive = Phase < 1;
            if (IsMade || Phase < Portion)
            {
                return UseStep.None;
            }

            if (Plan.TryMake(_player.Pack, _mila.Pack) == false)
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

        private bool IsHurt(Vitals body, int before)
        {
            return body.Hits != before || body.IsDown || body.Stun > 0;
        }
    }
}
