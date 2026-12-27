using System;

namespace Landing.Combat
{
    [Flags]
    public enum CycleEvent
    {
        None = 0,
        Strike = 1,
        Loaded = 2,
        Dropped = 4,
        Pumped = 8,
        Insert = 16,
        Withdraw = 32,
        Chamber = 64,
        Swing = 128
    }
}
