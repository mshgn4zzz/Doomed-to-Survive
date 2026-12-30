using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Landing.World
{
    public readonly struct MilaLegArt
    {
        public MilaLegArt(IReadOnlyDictionary<string, Sprite> frames, string row)
        {
            string[] cells = row.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
            if (cells.Length != 13)
            {
                throw new InvalidDataException("Invalid leg art " + row);
            }

            Shoe = frames[cells[0]];
            Lining = frames[cells[4]];
            Rect area = Shoe.rect;
            float pivot = int.Parse(cells[1]);
            float left = int.Parse(cells[2]);
            float right = int.Parse(cells[3]);
            if (left < 0 || left >= pivot || right <= pivot || right > area.width)
            {
                throw new InvalidDataException("Invalid ankle in " + Shoe.name);
            }

            float width = Lining.rect.width * MilaHems.GuideHeight / Lining.rect.height;
            int start = int.Parse(cells[9]);
            int bottom = MilaHems.GuideHeight - int.Parse(cells[10]);
            int end = int.Parse(cells[11]);
            int top = MilaHems.GuideHeight - int.Parse(cells[12]);
            if (start < 0 || start >= end || end > width || bottom < 0 || bottom >= top || top > MilaHems.GuideHeight)
            {
                throw new InvalidDataException("Invalid shorts in " + Lining.name);
            }

            Band = new Vector4(start, bottom, end, top);
            Bounds = new Vector4(pivot / area.width, left / area.width, right / area.width, 0);
            Centres = new Vector4(int.Parse(cells[5]), int.Parse(cells[6]), int.Parse(cells[7]), int.Parse(cells[8]));
        }

        public Sprite Shoe { get; }
        public Sprite Lining { get; }
        public Vector4 Bounds { get; }
        public Vector4 Centres { get; }
        public Vector4 Band { get; }
    }
}
