using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landing.World
{
    public readonly struct ShelfPattern
    {
        public ShelfPattern(string drawing, Vector2 shoulder, Vector2 cuff, Vector2 fingers)
        {
            Drawing = drawing;
            Shoulder = shoulder;
            Cuff = cuff;
            Fingers = fingers;
        }

        public string Drawing { get; }
        public Vector2 Shoulder { get; }
        public Vector2 Cuff { get; }
        public Vector2 Fingers { get; }

        public List<InkSection> CutFarArm()
        {
            var layers = new List<InkSection>
            {
                new InkSection("Torso", Vector2.zero, Array.Empty<Vector2>())
            };

            switch (Drawing)
            {
                case "Turn30":
                    AddFar(layers, 113, 144, 121, 165, 119, 175, 111, 189, 111, 202, 117, 221,
                        128, 244, 133, 264, 133, 282, 131, 301, 151, 305, 151, 138);
                    break;

                case "Turn60":
                    AddFar(layers, 118, 244, 119, 266, 120, 283, 117, 305, 138, 309, 138, 238);
                    break;

                case "Side":
                    AddFar(layers, 105, 259, 104, 276, 101, 287, 100, 293, 114, 302, 114, 258);
                    break;

                case "Turn120":
                    AddFar(layers, 4, 154, 32, 154, 41, 175, 50, 193, 51, 206, 47, 215,
                        40, 226, 31, 234, 23, 247, 19, 257, 19, 273, 22, 286, 21, 302, 0, 307);
                    break;

                case "Turn150":
                    AddFar(layers, 0, 154, 19, 154, 28, 173, 36, 183, 41, 198, 36, 214,
                        27, 228, 19, 240, 14, 255, 14, 275, 16, 292, 17, 302, 0, 307);
                    break;
            }

            return layers;
        }

        private void AddFar(List<InkSection> layers, params int[] corners)
        {
            layers.Add(new InkSection("Far sleeve", Shoulder, GetEdge(corners)));
        }

        public List<InkSection> CutSleeves()
        {
            var layers = new List<InkSection>
            {
                new InkSection("Torso", Vector2.zero, Array.Empty<Vector2>())
            };

            switch (Drawing)
            {
                case "Turn30":
                    AddLining(layers, 14, 138, 43, 135, 64, 164, 64, 189, 57, 207, 56, 216, 50, 232, 48, 254, 49, 281,
                        48, 309, 25, 309, 10, 297, 0, 269, 0, 216);
                    AddSleeve(layers, 16, 125, 45, 127, 55, 136, 60, 147, 61, 175, 61, 192, 49, 192, 31, 187, 18, 184);
                    break;

                case "Turn60":
                    AddLining(layers, 15, 139, 49, 144, 75, 157, 76, 195, 66, 203, 65, 234, 64, 258, 69, 283,
                        61, 309, 29, 310, 22, 291, 32, 235, 17, 211);
                    AddSleeve(layers, 22, 130, 45, 130, 55, 133, 63, 139, 70, 149, 71, 191, 55, 190, 43, 188, 19, 188);
                    break;

                case "Side":
                    AddLining(layers, 33, 139, 61, 143, 81, 162, 81, 189, 71, 201, 72, 223, 68, 263, 75, 283, 71, 308,
                        42, 308, 43, 273, 44, 237, 36, 222, 29, 182);
                    AddSleeve(layers, 28, 130, 51, 132, 66, 139, 76, 151, 76, 178, 76, 190, 54, 188, 33, 186);
                    break;

                case "Turn120":
                    AddLining(layers, 72, 152, 108, 143, 125, 150, 126, 230, 131, 313, 102, 305, 97, 284,
                        98, 259, 81, 214, 71, 188);
                    AddSleeve(layers, 78, 169, 82, 142, 95, 132, 104, 137, 111, 162, 116, 188,
                        107, 191, 89, 193, 78, 193);
                    break;

                case "Turn150":
                    AddLining(layers, 78, 149, 130, 149, 136, 226, 138, 315, 103, 308, 103, 261,
                        95, 236, 89, 214, 77, 192);
                    AddSleeve(layers, 85, 151, 93, 139, 103, 134, 121, 137, 128, 183, 107, 190, 95, 193, 83, 194);
                    break;
            }

            return layers;
        }

        private void AddLining(List<InkSection> layers, params int[] corners)
        {
            layers.Add(new InkSection("Lining", Shoulder, GetEdge(corners)));
        }

        private void AddSleeve(List<InkSection> layers, params int[] corners)
        {
            layers.Add(new InkSection("Shoulder", Shoulder, GetEdge(corners)));
        }

        private Vector2[] GetEdge(int[] corners)
        {
            var points = new Vector2[corners.Length / 2];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector2(corners[2 * i], corners[2 * i + 1]);
            }

            return points;
        }
    }
}
