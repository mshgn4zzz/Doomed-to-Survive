using System;

namespace Landing.Survival
{
    public class Vitals
    {
        private const float SprintCostPerSecond = 16.8f;
        private const float RegenDelay = .85f;
        private const float RestThreshold = 22f;
        private const float PoisonDamagePerSecond = 2.5f;
        private const float GuardDuration = 75;
        private float _recovery;
        private float _protection;

        public float Health { get; private set; } = 100;
        public float Stamina { get; private set; } = 100;
        public float Food { get; private set; } = 78;
        public float Water { get; private set; } = 72;
        public float Rest { get; private set; } = 84;
        public float Poison { get; private set; }
        public float Stun { get; private set; }
        public float Bleeding { get; private set; }
        public float GuardSeconds { get; private set; }
        public float DownSeconds { get; private set; }
        public bool IsDown { get; private set; }
        public bool IsExhausted { get; private set; }
        public int Hits { get; private set; }

        public void Advance(float seconds)
        {
            if (seconds <= 0)
            {
                return;
            }

            if (IsDown)
            {
                DownSeconds += seconds;
                return;
            }

            SpendNeeds(seconds * .105f, seconds * .16f, seconds * .093f);
            _protection = Math.Max(0, _protection - seconds);
            GuardSeconds = Math.Max(0, GuardSeconds - seconds);
            Stun = Math.Max(0, Stun - seconds);
            float damage = Math.Min(Poison, seconds) * PoisonDamagePerSecond + Math.Min(Bleeding, seconds);
            Poison = Math.Max(0, Poison - seconds);
            Bleeding = Math.Max(0, Bleeding - seconds);

            if (Water == 0 || Food == 0)
            {
                damage += seconds * .85f;
            }

            if (damage > 0)
            {
                ApplyDamage(damage);
            }

            _recovery = Math.Max(0, _recovery - seconds);

            if (_recovery > 0 || IsDown)
            {
                return;
            }

            float rate = 24 * GetEnergyFactor();

            if (Water < 25 || Food < 20)
            {
                rate *= .62f;
            }

            Stamina = Math.Min(100, Stamina + rate * seconds);

            if (Stamina >= RestThreshold)
            {
                IsExhausted = false;
            }
        }

        public float GetEnergyFactor()
        {
            return .62f + .38f * Math.Min(Rest / 45, 1);
        }

        public float GetMovementFactor()
        {
            float speed = GetEnergyFactor();

            if (Stun > 0)
            {
                speed *= .37f;
            }

            if (IsExhausted)
            {
                speed *= .83f;
            }

            return speed;
        }

        public float GetReloadScale()
        {
            float scale = 1 / GetEnergyFactor();

            if (Poison > 0 || Bleeding > 0)
            {
                scale += .2f;
            }

            return scale;
        }

        public bool TrySprint(float seconds)
        {
            return TryExert(SprintCostPerSecond * seconds);
        }

        public bool TryExert(float amount)
        {
            if (IsDown || IsExhausted || amount < 0)
            {
                return false;
            }

            if (Stamina < amount)
            {
                IsExhausted = true;
                return false;
            }

            Stamina -= amount;
            _recovery = RegenDelay;
            IsExhausted = Stamina < .05f;
            return true;
        }

        public void DrainStamina(float amount)
        {
            if (IsDown || amount <= 0)
            {
                return;
            }

            Stamina = Math.Max(0, Stamina - amount);
            _recovery = RegenDelay;
            IsExhausted = IsExhausted || Stamina < .05f;
        }

        public void SpendNeeds(float food, float water, float rest)
        {
            Food = Math.Max(0, Food - Math.Max(0, food));
            Water = Math.Max(0, Water - Math.Max(0, water));
            Rest = Math.Max(0, Rest - Math.Max(0, rest));
        }

        public bool Hurt(float damage, float stunSeconds = 0, float poisonSeconds = 0, float bleedSeconds = 0)
        {
            if (_protection > 0 || damage <= 0 || IsDown)
            {
                return false;
            }

            Stun = Math.Max(Stun, stunSeconds);
            Poison = Math.Max(Poison, poisonSeconds);
            if (GuardSeconds > 0 && bleedSeconds > 0)
            {
                GuardSeconds = 0;
            }
            else
            {
                Bleeding = Math.Max(Bleeding, bleedSeconds);
            }

            Hits++;
            ApplyDamage(damage);
            return true;
        }

        public bool TryRevive()
        {
            if (IsDown == false)
            {
                return false;
            }

            Health = 44;
            DownSeconds = 0;
            _protection = 3;
            IsDown = false;
            GuardSeconds = 0;
            Stamina = 44;
            IsExhausted = false;
            ClearEffects();
            return true;
        }

        public void Sleep()
        {
            Rest = 100;
            Stamina = 100;
            IsExhausted = false;
            SpendNeeds(10, 14, 0);
        }

        public bool CanUse(Item item)
        {
            if (IsDown)
            {
                return false;
            }

            switch (item)
            {
                case Item.Dressing:
                    return Health < 100 || Bleeding > 0 || GuardSeconds <= 0;

                case Item.Broth:
                    return Food < 100 || Water < 100;

                case Item.SweetDrink:
                    return Food < 100 || Water < 100 || Stamina < 100;

                case Item.Bandage:
                    return Health < 100 || Bleeding > 0;

                case Item.Medkit:
                    return Health < 100 || Poison > 0 || Bleeding > 0;

                case Item.Stew:
                case Item.Milk:
                    return Food < 100;

                case Item.Water:
                    return Water < 100;

                case Item.Tablets:
                    return Poison > 0;

                default:
                    return false;
            }
        }

        public bool TryUse(Bag source, Item item)
        {
            if (CanUse(item) == false || source.TryRemove(item, 1) == false)
            {
                return false;
            }

            switch (item)
            {
                case Item.Dressing:
                    Health = Math.Min(100, Health + 18);
                    Bleeding = 0;
                    GuardSeconds = GuardDuration;
                    break;

                case Item.Broth:
                    Food = Math.Min(100, Food + 28);
                    Water = Math.Min(100, Water + 19);
                    break;

                case Item.SweetDrink:
                    Food = Math.Min(100, Food + 14);
                    Water = Math.Min(100, Water + 24);
                    Stamina = Math.Min(100, Stamina + 24);

                    if (Stamina >= RestThreshold)
                    {
                        IsExhausted = false;
                    }

                    break;

                case Item.Bandage:
                    Health = Math.Min(100, Health + 32);
                    Bleeding = 0;
                    break;

                case Item.Medkit:
                    Health = Math.Min(100, Health + 75);
                    ClearEffects();
                    break;

                case Item.Tablets:
                    Poison = 0;
                    break;

                case Item.Milk:
                    Food = Math.Min(100, Food + 28);
                    Water = Math.Min(100, Water + 8);
                    break;

                case Item.Stew:
                    Food = Math.Min(100, Food + 48);
                    break;

                case Item.Water:
                    Water = Math.Min(100, Water + 46);
                    break;
            }

            return true;
        }

        public void EndProtection()
        {
            _protection = 0;
        }

        public void Respawn()
        {
            Restore();
            _protection = 3;
        }

        public void Restore()
        {
            TryRevive();
            EndProtection();
            GuardSeconds = 0;
            _recovery = 0;
            Health = 100;
            Stamina = 100;
            Food = 100;
            Water = 100;
            Rest = 100;
            IsExhausted = false;
            ClearEffects();
        }

        private void ApplyDamage(float damage)
        {
            if (_protection > 0)
            {
                return;
            }

            Health = Math.Max(0, Health - damage);
            IsDown = Health == 0;
        }

        private void ClearEffects()
        {
            Stun = 0;
            Poison = 0;
            Bleeding = 0;
        }
    }
}
