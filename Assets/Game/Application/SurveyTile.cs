using System;

namespace Landing.Application
{
    [Flags]
    public enum SurveyTile : byte
    {
        Blank = 0,
        Floor = 1,
        Stairs = 2,
        Obstacle = 4,
        Wall = 8,
        Track = 16
    }
}
