using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Landing.World
{
    public class InkPatterns : IDisposable
    {
        private const int Capacity = 14;
        private readonly InkScissors _scissors = new InkScissors();
        private readonly Dictionary<string, List<InkSection>> _patterns = new Dictionary<string, List<InkSection>>();
        private readonly Dictionary<Sprite, InkPiece[]> _separate = new Dictionary<Sprite, InkPiece[]>();
        private readonly Dictionary<Sprite, InkPiece[]> _cut = new Dictionary<Sprite, InkPiece[]>();

        private InkPiece[] _exchange;

        public InkPatterns()
        {
            TextAsset sheet = Resources.Load<TextAsset>("Paper/MilaPieces");
            if (sheet == null)
            {
                throw new InvalidDataException("Missing Mila sprite patterns.");
            }

            List<InkSection> parts = null;
            var names = new HashSet<string>();
            int edges = 0;
            foreach (string line in sheet.text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] words = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0)
                {
                    continue;
                }

                if (words[0] == "@")
                {
                    if (words.Length < 2)
                    {
                        throw new InvalidDataException("A drawing name is required.");
                    }

                    edges = 0;
                    names.Clear();
                    names.Add("Torso");
                    parts = new List<InkSection> { new InkSection("Torso", Vector2.zero, Array.Empty<Vector2>()) };
                    for (int i = 1; i < words.Length; i++)
                    {
                        _patterns.Add(words[i], parts);
                    }

                    continue;
                }

                if (parts == null || words.Length < 9 || words.Length % 2 == 0 || parts.Count >= Capacity)
                {
                    throw new InvalidDataException("Invalid Mila sprite pattern " + line);
                }

                edges += (words.Length - 3) / 2;
                if (edges > InkScissors.MaxEdges || names.Contains("Jersey") || names.Add(words[0]) == false)
                {
                    throw new InvalidDataException("Excessive or duplicate Mila sprite section " + line);
                }

                Vector2 centre = ReadPoint(words, 1);
                var border = new Vector2[(words.Length - 3) / 2];
                for (int i = 0; i < border.Length; i++)
                {
                    border[i] = ReadPoint(words, 3 + i * 2);
                }

                parts.Add(new InkSection(words[0], centre, border));
            }
        }

        public IEnumerable<string> Drawings => _patterns.Keys;

        public InkPiece[] GetPieces(Sprite sprite, bool isSeparated = false)
        {
            Dictionary<Sprite, InkPiece[]> sprites = _cut;
            if (isSeparated)
            {
                sprites = _separate;
            }

            if (sprites.TryGetValue(sprite, out InkPiece[] result))
            {
                return result;
            }

            if (_patterns.TryGetValue(sprite.name, out List<InkSection> parts) == false)
            {
                return Array.Empty<InkPiece>();
            }

            result = _scissors.Cut(sprite, parts, isSeparated);
            sprites.Add(sprite, result);
            return result;
        }

        public InkPiece[] GetExchange(Sprite idle)
        {
            if (_exchange != null)
            {
                return _exchange;
            }

            var parts = new List<InkSection>(_patterns["Idle"])
            {
                new InkSection("Sleeve cut", new Vector2(41, 183), new Vector2[]
                {
                    new Vector2(27, 183), new Vector2(38, 187), new Vector2(53, 189),
                    new Vector2(50, 201), new Vector2(46, 218), new Vector2(35, 241),
                    new Vector2(29, 264), new Vector2(32, 301), new Vector2(3, 301),
                    new Vector2(6, 259), new Vector2(21, 223)
                }),
                new InkSection("Cuff cut", new Vector2(122, 188), new Vector2[]
                {
                    new Vector2(112, 190), new Vector2(124, 188), new Vector2(137, 185),
                    new Vector2(157, 213), new Vector2(157, 302), new Vector2(131, 302),
                    new Vector2(131, 256), new Vector2(126, 234), new Vector2(116, 209)
                })
            };

            _exchange = _scissors.Cut(idle, parts, true);
            return _exchange;
        }

        public void Dispose()
        {
            if (_exchange != null)
            {
                foreach (InkPiece piece in _exchange)
                {
                    UnityEngine.Object.Destroy(piece.Drawing);
                }

                _exchange = null;
            }

            Release(_cut);
            Release(_separate);
        }

        private void Release(Dictionary<Sprite, InkPiece[]> sprites)
        {
            foreach (InkPiece[] drawing in sprites.Values)
            {
                foreach (InkPiece piece in drawing)
                {
                    UnityEngine.Object.Destroy(piece.Drawing);
                }
            }

            sprites.Clear();
        }

        private Vector2 ReadPoint(string[] words, int start)
        {
            return new Vector2(int.Parse(words[start]), int.Parse(words[start + 1]));
        }
    }
}
