using Landing.Survival;

namespace Landing.Combat
{
    public class Loadout
    {
        private readonly bool[] _owned;
        private readonly Weapon[] _slots =
        {
            new Weapon(WeaponId.Pistol, Item.PistolRounds, 8, 41, .222f, 1.23f, .52f, 2.25f,
                new[] { .12f, -.34f, .22f, .36f, -.26f, -.13f, .26f, .29f }),
            new Weapon(WeaponId.Carbine, Item.RifleRounds, 30, 29, .094f, 1.77f, .86f, 1.05f,
                new[] { .02f, .08f, -.11f, -.22f, -.37f, -.48f, -.2f, .34f, .55f, .72f,
                    .63f, .32f, -.19f, -.58f, -.73f, -.43f, .14f, .42f, .66f, .38f }, 1, true),
            new Weapon(WeaponId.Pump, Item.Shells, 5, 17, .79f, .505f, 3.35f, 5.6f,
                new[] { -.34f, .42f, -.44f }, 9),
            new Weapon(WeaponId.Knife, 31, .304f, 1.67f, 11),
            new Weapon(WeaponId.Hatchet, 67, .648f, 1.89f, 24),
            new Weapon(WeaponId.Pipe, 44, .498f, 2.22f, 18)
        };

        public Loadout()
        {
            _owned = new bool[_slots.Length];
            System.Array.Fill(_owned, true);
        }

        public int Size => _slots.Length;

        public bool IsOwned(WeaponId id)
        {
            return (uint)id < _owned.Length && _owned[(int)id];
        }

        public void SetOwned(WeaponId id, bool isOwned)
        {
            _owned[(int)id] = isOwned;
        }

        public WeaponId GetNextOwned(WeaponId current, int direction)
        {
            int index = (int)current;
            int increment = System.Math.Sign(direction);
            for (int step = 0; step < _slots.Length; step++)
            {
                index = (index + _slots.Length + increment) % _slots.Length;
                if (_owned[index])
                {
                    return (WeaponId)index;
                }
            }

            return current;
        }

        public Weapon Get(WeaponId id)
        {
            return _slots[(int)id];
        }
    }
}
