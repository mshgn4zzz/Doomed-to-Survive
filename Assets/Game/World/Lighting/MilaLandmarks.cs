using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Landing.World
{
    public class MilaLandmarks
    {
        private readonly Dictionary<string, Vector4> _pupils = new Dictionary<string, Vector4>();

        public MilaLandmarks(IReadOnlyDictionary<string, Sprite> frames)
        {
            TextAsset sheet = Resources.Load<TextAsset>("Paper/MilaPupils");
            if (sheet == null)
            {
                throw new InvalidDataException("Missing Mila pupil positions.");
            }

            string[] lines = sheet.text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                string[] cells = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (cells.Length != 5 || frames.TryGetValue(cells[0], out Sprite frame) == false)
                {
                    throw new InvalidDataException($"Invalid pupil entry {line}");
                }

                Rect rect = frame.rect;
                var points = new Vector4();
                for (int i = 0; i < 4; i += 2)
                {
                    points[i] = ReadCoordinate(cells[i + 1], rect.width, line);
                    points[i + 1] = ReadCoordinate(cells[i + 2], rect.height, line);
                }

                _pupils.Add(cells[0], points);
            }
        }

        public Vector4 GetPupils(string pose)
        {
            _pupils.TryGetValue(pose, out Vector4 pupils);
            return pupils;
        }

        private float ReadCoordinate(string cell, float limit, string line)
        {
            if (float.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) &&
                value >= 0 && value < limit)
            {
                return value;
            }

            throw new InvalidDataException($"Invalid pupil position {line}");
        }
    }
}
