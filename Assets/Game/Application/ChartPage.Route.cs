using System.Collections.Generic;

namespace Landing.Application
{
    public partial class ChartPage
    {
        private const int RecentSteps = CellsPerMetre * 16;
        private const int RecentShift = 4;
        private readonly Dictionary<long, byte[]> _lines = new Dictionary<long, byte[]>();
        private readonly PencilStroke[] _latest = new PencilStroke[RecentSteps];
        private int _nextStep;

        private void Join(int east, int north, int nextEast, int nextNorth)
        {
            var stroke = new PencilStroke(east, north, nextEast, nextNorth);
            long key = GetKey(stroke.East, stroke.North);

            if (_lines.TryGetValue(key, out byte[] patch) == false)
            {
                patch = new byte[Side * Side];
                _lines.Add(key, patch);
            }

            patch[GetIndex(stroke.East, stroke.North)] |= stroke.Direction;
            _latest[_nextStep] = stroke;
            _nextStep = (_nextStep + 1) % RecentSteps;
            Revision++;
        }

        private void EraseCrossing(int east, int north)
        {
            Erase(east, north, PencilStroke.Eastward | PencilStroke.Northward | PencilStroke.Rising);
            Erase(east - 1, north, PencilStroke.Eastward | PencilStroke.Falling);
            Erase(east, north - 1, PencilStroke.Northward | PencilStroke.Falling);
            Erase(east - 1, north - 1, PencilStroke.Rising);
        }

        private void Erase(int east, int north, byte mask)
        {
            if (_lines.TryGetValue(GetKey(east, north), out byte[] patch))
            {
                int index = GetIndex(east, north);
                patch[index] = (byte)(patch[index] & ~mask);
            }
        }

        private void EmphasizeLastSteps(byte[] lines, int side, int left, int bottom)
        {
            foreach (PencilStroke stroke in _latest)
            {
                int column = stroke.East - left;
                int row = stroke.North - bottom;

                if (column < 0 || column >= side || row < 0 || row >= side)
                {
                    continue;
                }

                int index = row * side + column;
                int surviving = lines[index] & stroke.Direction;
                lines[index] |= (byte)(surviving << RecentShift);
            }
        }
    }
}
