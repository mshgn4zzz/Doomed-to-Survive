using System;
using System.Collections.Generic;
using Landing.Survival;

namespace Landing.Application
{
    public class Handful
    {
        private readonly List<Item> _order = new List<Item>();
        private readonly Dictionary<Item, int> _amounts = new Dictionary<Item, int>();

        public int Count => _order.Count;

        public Item GetItem(int index)
        {
            return _order[index];
        }

        public int GetAmount(Item item)
        {
            _amounts.TryGetValue(item, out int amount);
            return amount;
        }

        public void Clear()
        {
            _order.Clear();
            _amounts.Clear();
        }

        public void Pack(Item item, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            if (_amounts.ContainsKey(item) == false)
            {
                _order.Add(item);
            }

            _amounts[item] = checked(GetAmount(item) + amount);
        }

        public void Unpack(Item item, int amount)
        {
            if (amount <= 0 || _amounts.TryGetValue(item, out int count) == false)
            {
                return;
            }

            if (count > amount)
            {
                _amounts[item] -= amount;
                return;
            }

            _order.Remove(item);
            _amounts.Remove(item);
        }

        public Handful Copy()
        {
            var copy = new Handful();
            foreach (Item item in _order)
            {
                copy.Pack(item, _amounts[item]);
            }

            return copy;
        }

        public bool CanSend(Bag from, Bag to)
        {
            if (Count == 0 || from == null || to == null || from == to)
            {
                return false;
            }

            foreach (Item item in _order)
            {
                int amount = _amounts[item];
                if (from.Count(item) < amount || to.Count(item) > int.MaxValue - amount)
                {
                    return false;
                }
            }

            return true;
        }

        public bool TrySend(Bag from, Bag to)
        {
            if (CanSend(from, to) == false)
            {
                return false;
            }

            foreach (Item item in _order)
            {
                if (from.TrySend(to, item, _amounts[item]) == false)
                {
                    throw new InvalidOperationException("The contents changed during delivery");
                }
            }

            return true;
        }
    }
}
