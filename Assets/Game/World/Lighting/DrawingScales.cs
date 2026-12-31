using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Landing.World
{
    public class DrawingScales
    {
        private readonly Dictionary<string, float> _height = new Dictionary<string, float>();

        public DrawingScales(IReadOnlyDictionary<string, Sprite> frames)
        {
            TextAsset sheet = Resources.Load<TextAsset>("Paper/MilaScales");
            string[] lines = sheet.text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                string[] cells = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (cells.Length != 2 || frames.ContainsKey(cells[0]) == false ||
                    int.TryParse(cells[1], out int units) == false || units < 550 || units > 1200)
                {
                    throw new InvalidDataException($"Invalid pose height: {line}");
                }

                _height.Add(cells[0], units * .001f);
            }
        }

        public float Get(string drawing)
        {
            if (_height.TryGetValue(drawing, out float value))
            {
                return value;
            }

            return 1;
        }
    }
}
