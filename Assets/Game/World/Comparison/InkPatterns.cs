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
        private readonly Dictionary<Sprite, InkPiece[]> _sleeves = new Dictionary<Sprite, InkPiece[]>();
        private readonly Dictionary<Sprite, InkPiece[]> _distant = new Dictionary<Sprite, InkPiece[]>();
        private readonly Dictionary<Sprite, InkPiece[]> _reaching = new Dictionary<Sprite, InkPiece[]>();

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

        public InkPiece[] GetSleeves(Sprite drawing, ShelfGrip pickup)
        {
            Dictionary<Sprite, InkPiece[]> collection = _sleeves;
            if (pickup != null)
            {
                collection = _reaching;
                if (pickup.IsFar)
                {
                    collection = _distant;
                }
            }

            if (collection.TryGetValue(drawing, out InkPiece[] pieces))
            {
                return pieces;
            }

            List<InkSection> parts;
            if (pickup != null && pickup.IsGathering)
            {
                parts = pickup.Kneeling.Cut();
            }
            else if (pickup != null && pickup.IsFar)
            {
                parts = pickup.View.CutFarArm();
            }
            else if (pickup != null && pickup.IsProfile)
            {
                parts = pickup.View.CutSleeves();
            }
            else if (drawing.name == "Back")
            {
                parts = GetBackSleeves();
            }
            else
            {
                parts = GetFrontSleeves();
                if (pickup != null)
                {
                    AddRaisedSleeve(parts);
                }
            }

            pieces = _scissors.Cut(drawing, parts, true);
            collection.Add(drawing, pieces);
            return pieces;
        }

        public void Dispose()
        {
            Release(_sleeves);
            Release(_reaching);
            Release(_distant);
            Release(_cut);
            Release(_separate);
        }

        private List<InkSection> GetFrontSleeves()
        {
            return new List<InkSection>(_patterns["Idle"])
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
        }

        private void AddRaisedSleeve(List<InkSection> parts)
        {
            parts.RemoveAll(part => part.Name == "Sleeve cut");
            parts.Add(new InkSection("Sleeve cut", new Vector2(41, 183), new Vector2[]
            {
                new Vector2(15, 151), new Vector2(34, 157), new Vector2(49, 162),
                new Vector2(51, 175), new Vector2(54, 189), new Vector2(50, 201),
                new Vector2(46, 218), new Vector2(35, 241), new Vector2(29, 264),
                new Vector2(32, 301), new Vector2(3, 301), new Vector2(6, 259),
                new Vector2(21, 223)
            }));
            parts.Add(new InkSection("Shoulder", new Vector2(44, 144), new Vector2[]
            {
                new Vector2(14, 131), new Vector2(36, 132), new Vector2(45, 136),
                new Vector2(52, 148), new Vector2(51, 163), new Vector2(55, 189),
                new Vector2(45, 188), new Vector2(32, 185), new Vector2(19, 181)
            }));
        }

        private List<InkSection> GetBackSleeves()
        {
            var parts = new List<InkSection>(_patterns["Back"]);
            parts.RemoveAll(part => part.Name == "Jersey");
            parts.Add(new InkSection("Sleeve cut", new Vector2(33, 187), new Vector2[]
            {
                new Vector2(15, 186), new Vector2(27, 191), new Vector2(45, 193),
                new Vector2(41, 214), new Vector2(34, 235), new Vector2(25, 260),
                new Vector2(19, 303), new Vector2(0, 303), new Vector2(0, 201)
            }));
            parts.Add(new InkSection("Cuff cut", new Vector2(117, 184), new Vector2[]
            {
                new Vector2(104, 190), new Vector2(108, 163), new Vector2(136, 155),
                new Vector2(154, 189), new Vector2(154, 305), new Vector2(134, 305),
                new Vector2(132, 266), new Vector2(121, 235), new Vector2(112, 214)
            }));
            parts.Add(new InkSection("Shoulder", new Vector2(112, 144), new Vector2[]
            {
                new Vector2(101, 190), new Vector2(108, 165), new Vector2(108, 150),
                new Vector2(112, 139), new Vector2(121, 133), new Vector2(144, 132),
                new Vector2(142, 179), new Vector2(130, 185), new Vector2(119, 188)
            }));
            return parts;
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
