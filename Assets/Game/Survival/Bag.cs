using System;

namespace Landing.Survival
{
    public class Bag
    {
        private readonly int[] _stacks = new int[Enum.GetValues(typeof(Item)).Length];

        public int Revision { get; private set; }

        public int Count(Item item)
        {
            return _stacks[(int)item];
        }

        public void Add(Item item, int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            _stacks[(int)item] = checked(Count(item) + amount);
            Revision++;
        }

        public bool TryRemove(Item item, int amount)
        {
            if (amount <= 0 || Count(item) < amount)
            {
                return false;
            }

            _stacks[(int)item] -= amount;
            Revision++;
            return true;
        }

        public bool TrySend(Bag other, Item item, int amount)
        {
            if (other == null || other == this || amount <= 0 ||
                other.Count(item) > int.MaxValue - amount || TryRemove(item, amount) == false)
            {
                return false;
            }

            other.Add(item, amount);
            return true;
        }
    }
}
