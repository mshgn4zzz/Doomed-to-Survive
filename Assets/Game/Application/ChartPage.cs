using System;
using System.Collections.Generic;

namespace Landing.Application
{
    public partial class ChartPage
    {
        public const int CellsPerMetre = 8;
        private const int Shift = 6;
        private const int Side = 1 << Shift;
        private const int Mask = Side - 1;
        private readonly Dictionary<long, SurveyTile[]> _sections = new Dictionary<long, SurveyTile[]>();
        private readonly List<PaperNote> _notes = new List<PaperNote>();
        private readonly HashSet<string> _locations = new HashSet<string>();

        public ChartPage(int level)
        {
            Level = level;
        }

        public int Level { get; }
        public int Revision { get; private set; }
        public int WestEdge { get; private set; } = int.MaxValue;
        public int EastEdge { get; private set; } = int.MinValue;
        public int NorthEdge { get; private set; } = int.MinValue;
        public int SouthEdge { get; private set; } = int.MaxValue;
        public int East { get; private set; }
        public int North { get; private set; }
        public IReadOnlyList<PaperNote> Notes => _notes;

        public SurveyTile Read(int east, int north)
        {
            if (_sections.TryGetValue(GetKey(east, north), out SurveyTile[] patch))
            {
                return patch[GetIndex(east, north)];
            }

            return SurveyTile.Blank;
        }

        public void Observe(int east, int north, SurveyTile area)
        {
            if (area == SurveyTile.Blank)
            {
                return;
            }

            long key = GetKey(east, north);

            if (_sections.TryGetValue(key, out SurveyTile[] patch) == false)
            {
                patch = new SurveyTile[Side * Side];
                _sections.Add(key, patch);
            }

            int index = GetIndex(east, north);
            SurveyTile before = patch[index];

            if (area != SurveyTile.Wall && area != SurveyTile.Obstacle)
            {
                area |= before & SurveyTile.Track;
            }

            if ((before & SurveyTile.Track) != 0 && (area & SurveyTile.Track) == 0)
            {
                EraseCrossing(east, north);
            }

            if (before != area)
            {
                WestEdge = Math.Min(WestEdge, east);
                EastEdge = Math.Max(EastEdge, east);
                SouthEdge = Math.Min(SouthEdge, north);
                NorthEdge = Math.Max(NorthEdge, north);
                patch[index] = area;
                Revision++;
            }
        }

        public void Arrive(int east, int north, bool isConnected)
        {
            int across = east - East;
            int ahead = north - North;
            int steps = Math.Max(Math.Abs(across), Math.Abs(ahead));

            bool isRecorded = (Read(East, North) & SurveyTile.Track) != 0;

            if (isConnected && isRecorded && steps > 0 && steps <= 2 * CellsPerMetre)
            {
                int startEast = East;
                int startNorth = North;

                for (int i = 1; i <= steps; i++)
                {
                    int nextEast = East + across * i / steps;
                    int nextNorth = North + ahead * i / steps;
                    MarkStep(nextEast, nextNorth);
                    Join(startEast, startNorth, nextEast, nextNorth);
                    startEast = nextEast;
                    startNorth = nextNorth;
                }
            }
            else
            {
                MarkStep(east, north);
            }

            East = east;
            North = north;
        }

        public void Describe(PaperNote note)
        {
            if (string.IsNullOrWhiteSpace(note.Caption))
            {
                throw new ArgumentException("A place needs a name.", nameof(note));
            }

            if (Read(note.East, note.North) != SurveyTile.Blank && _locations.Add(note.Caption))
            {
                _notes.Add(note);
                Revision++;
            }
        }

        public void CopyWindow(SurveyTile[] target, int side, int left, int bottom, byte[] lines = null)
        {
            if (target == null || side < 1 || side * side != target.Length)
            {
                throw new ArgumentException("Provide one square map window.", nameof(target));
            }

            if (lines != null)
            {
                if (lines.Length != target.Length)
                {
                    throw new ArgumentException("The trail must cover the entire map window.", nameof(lines));
                }

                Array.Clear(lines, 0, lines.Length);
            }

            Array.Clear(target, 0, target.Length);
            int right = left + side;
            int top = bottom + side;

            for (int north = bottom & ~Mask; north < top; north += Side)
            {
                for (int east = left & ~Mask; east < right; east += Side)
                {
                    long key = GetKey(east, north);
                    _sections.TryGetValue(key, out SurveyTile[] source);
                    byte[] strokes = null;

                    if (lines != null)
                    {
                        _lines.TryGetValue(key, out strokes);
                    }

                    if (source == null && strokes == null)
                    {
                        continue;
                    }

                    int first = Math.Max(left, east);
                    int span = Math.Min(right, east + Side) - first;
                    int end = Math.Min(top, north + Side);

                    for (int row = Math.Max(bottom, north); row < end; row++)
                    {
                        int origin = (row - north) * Side + first - east;
                        int start = (row - bottom) * side + first - left;
                        if (source != null)
                        {
                            Array.Copy(source, origin, target, start, span);
                        }

                        if (strokes != null)
                        {
                            Array.Copy(strokes, origin, lines, start, span);
                        }
                    }
                }
            }

            if (lines != null)
            {
                EmphasizeLastSteps(lines, side, left, bottom);
            }
        }

        private void MarkStep(int east, int north)
        {
            SurveyTile tile = Read(east, north);

            if ((tile & SurveyTile.Stairs) != 0)
            {
                Observe(east, north, SurveyTile.Stairs | SurveyTile.Track);
                return;
            }

            Observe(east, north, SurveyTile.Floor | SurveyTile.Track);
        }

        private int GetIndex(int east, int north)
        {
            return (north & Mask) * Side + (east & Mask);
        }

        private long GetKey(int east, int north)
        {
            return ((long)(east >> Shift) << 32) | (uint)(north >> Shift);
        }
    }
}
