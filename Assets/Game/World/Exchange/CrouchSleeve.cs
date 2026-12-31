using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landing.World
{
    public readonly struct CrouchSleeve
    {
        private readonly int[] _mask;

        public CrouchSleeve(string name, Vector2 shoulder, Vector2 cuff, Vector2 rest, params int[] corners)
        {
            View = new ShelfPattern(name, shoulder, cuff, rest);
            _mask = corners;
        }

        public ShelfPattern View { get; }

        public List<InkSection> Cut()
        {
            var layers = new List<InkSection>
            {
                new InkSection("Torso", Vector2.zero, Array.Empty<Vector2>())
            };

            if (_mask.Length == 0)
            {
                return layers;
            }

            var cut = new Vector2[_mask.Length / 2];
            for (int i = 0; i < cut.Length; i++)
            {
                cut[i] = new Vector2(_mask[i * 2], _mask[i * 2 + 1]);
            }

            layers.Add(new InkSection("Lining", View.Cuff, cut));
            return layers;
        }
    }
}
