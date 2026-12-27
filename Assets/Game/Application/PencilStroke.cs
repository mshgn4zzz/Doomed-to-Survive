using System;

namespace Landing.Application
{
    public readonly struct PencilStroke
    {
        public const byte Eastward = 1;
        public const byte Northward = 2;
        public const byte Rising = 4;
        public const byte Falling = 8;

        public PencilStroke(int startEast, int startNorth, int endEast, int endNorth)
        {
            East = Math.Min(startEast, endEast);
            North = Math.Min(startNorth, endNorth);
            Direction = Rising;

            if (startNorth == endNorth)
            {
                Direction = Eastward;
            }
            else if (startEast == endEast)
            {
                Direction = Northward;
            }
            else if ((startEast < endEast) != (startNorth < endNorth))
            {
                Direction = Falling;
            }
        }

        public int East { get; }
        public int North { get; }
        public byte Direction { get; }
    }
}
