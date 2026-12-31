#if UNITY_EDITOR
using System.Collections.Generic;
using Landing.World;
using NUnit.Framework;
using UnityEngine;

namespace Landing.PlayTests
{
    public partial class FootprintRegion
    {
        private readonly Dictionary<string, Vector4> _shoes = new Dictionary<string, Vector4>
        {
            ["ScoutFront1"] = new Vector4(61, 415, 91, 475),
            ["ScoutFront2"] = new Vector4(55, 407, 92, 463),
            ["ScoutFront3"] = new Vector4(67, 476, 92, 424),
            ["ScoutFront4"] = new Vector4(66, 459, 113, 411),
            ["PatrolFront1"] = new Vector4(64, 415, 95, 476),
            ["PatrolFront2"] = new Vector4(57, 407, 95, 468),
            ["PatrolFront3"] = new Vector4(70, 476, 96, 424),
            ["PatrolFront4"] = new Vector4(67, 459, 114, 405),
            ["ScoutNear1"] = new Vector4(39, 443, 204, 460),
            ["ScoutNear2"] = new Vector4(37, 416, 85, 464),
            ["ScoutNear3"] = new Vector4(39, 441, 227, 460),
            ["ScoutNear4"] = new Vector4(53, 464, 93, 408),
            ["PatrolNear1"] = new Vector4(39, 445, 206, 461),
            ["PatrolNear2"] = new Vector4(37, 417, 84, 466),
            ["PatrolNear3"] = new Vector4(38, 441, 229, 464),
            ["PatrolNear4"] = new Vector4(52, 467, 94, 405),
            ["ScoutSide1"] = new Vector4(40, 463, 227, 467),
            ["ScoutSide2"] = new Vector4(35, 424, 82, 471),
            ["ScoutSide3"] = new Vector4(38, 461, 235, 467),
            ["ScoutSide4"] = new Vector4(61, 471, 98, 430),
            ["PatrolSide1"] = new Vector4(40, 456, 226, 463),
            ["PatrolSide2"] = new Vector4(37, 417, 84, 466),
            ["PatrolSide3"] = new Vector4(40, 455, 235, 463),
            ["PatrolSide4"] = new Vector4(62, 466, 99, 426),
            ["ScoutFar1"] = new Vector4(40, 462, 192, 447),
            ["ScoutFar2"] = new Vector4(48, 432, 74, 466),
            ["ScoutFar3"] = new Vector4(39, 461, 197, 454),
            ["ScoutFar4"] = new Vector4(70, 398, 82, 466),
            ["PatrolFar1"] = new Vector4(40, 462, 191, 447),
            ["PatrolFar2"] = new Vector4(47, 432, 74, 466),
            ["PatrolFar3"] = new Vector4(40, 461, 199, 454),
            ["PatrolFar4"] = new Vector4(69, 399, 81, 466),
            ["ScoutBack1"] = new Vector4(37, 410, 84, 454),
            ["ScoutBack2"] = new Vector4(33, 412, 83, 455),
            ["ScoutBack3"] = new Vector4(50, 454, 97, 407),
            ["ScoutBack4"] = new Vector4(51, 455, 93, 411),
            ["PatrolBack1"] = new Vector4(35, 420, 84, 455),
            ["PatrolBack2"] = new Vector4(33, 413, 82, 455),
            ["PatrolBack3"] = new Vector4(50, 454, 97, 418),
            ["PatrolBack4"] = new Vector4(51, 455, 94, 412),
            ["Front1"] = new Vector4(59, 403, 90, 470),
            ["Front2"] = new Vector4(76, 408, 110, 472),
            ["Front3"] = new Vector4(86, 471, 111, 401),
            ["Front4"] = new Vector4(60, 386, 96, 472),
            ["Near1"] = new Vector4(32, 434, 211, 468),
            ["Near2"] = new Vector4(31, 416, 85, 473),
            ["Near3"] = new Vector4(34, 444, 239, 464),
            ["Near4"] = new Vector4(54, 469, 80, 407),
            ["Walk1"] = new Vector4(37, 466, 235, 468),
            ["Walk2"] = new Vector4(30, 430, 89, 474),
            ["Walk3"] = new Vector4(36, 463, 248, 469),
            ["Walk4"] = new Vector4(50, 474, 77, 431),
            ["Far1"] = new Vector4(35, 463, 237, 454),
            ["Far2"] = new Vector4(28, 423, 76, 472),
            ["Far3"] = new Vector4(35, 463, 253, 456),
            ["Far4"] = new Vector4(50, 474, 70, 413),
            ["Away1"] = new Vector4(72, 434, 100, 472),
            ["Away2"] = new Vector4(66, 474, 98, 389),
            ["Away3"] = new Vector4(54, 412, 85, 474),
            ["Away4"] = new Vector4(69, 470, 103, 385),
            ["Sneak1"] = new Vector4(49, 462, 330, 455),
            ["Sneak2"] = new Vector4(69, 395, 103, 467),
            ["Sneak3"] = new Vector4(47, 454, 312, 463),
            ["Sneak4"] = new Vector4(61, 401, 100, 469),
            ["RunFront1"] = new Vector4(70, 456, 139, 320),
            ["RunFront2"] = new Vector4(96, 465, 161, 315),
            ["RunFront3"] = new Vector4(84, 320, 139, 460),
            ["RunFront4"] = new Vector4(56, 319, 102, 463),
            ["RunNear1"] = new Vector4(36, 355, 198, 467),
            ["RunNear2"] = new Vector4(27, 327, 118, 474),
            ["RunNear3"] = new Vector4(37, 453, 267, 436),
            ["RunNear4"] = new Vector4(38, 267, 123, 479),
            ["Sprint1"] = new Vector4(33, 387, 228, 469),
            ["Sprint2"] = new Vector4(33, 321, 141, 470),
            ["Sprint3"] = new Vector4(31, 455, 268, 438),
            ["Sprint4"] = new Vector4(34, 364, 85, 469),
            ["RunFar1"] = new Vector4(66, 325, 341, 453),
            ["RunFar2"] = new Vector4(32, 344, 136, 470),
            ["RunFar3"] = new Vector4(32, 446, 295, 366),
            ["RunFar4"] = new Vector4(29, 351, 228, 461),
            ["RunBack1"] = new Vector4(40, 456, 121, 330),
            ["RunBack2"] = new Vector4(75, 310, 124, 473),
            ["RunBack3"] = new Vector4(102, 319, 169, 444),
            ["RunBack4"] = new Vector4(84, 475, 125, 311),
            ["ProwlFront1"] = new Vector4(69, 468, 251, 430),
            ["ProwlFront2"] = new Vector4(73, 465, 151, 413),
            ["ProwlFront3"] = new Vector4(25, 434, 163, 472),
            ["ProwlFront4"] = new Vector4(99, 405, 177, 463),
            ["ProwlNear1"] = new Vector4(26, 437, 247, 466),
            ["ProwlNear2"] = new Vector4(69, 465, 151, 412),
            ["ProwlNear3"] = new Vector4(37, 452, 338, 471),
            ["ProwlNear4"] = new Vector4(26, 383, 113, 469),
            ["ProwlFar1"] = new Vector4(31, 453, 291, 438),
            ["ProwlFar2"] = new Vector4(37, 395, 110, 465),
            ["ProwlFar3"] = new Vector4(32, 432, 250, 446),
            ["ProwlFar4"] = new Vector4(63, 465, 112, 393),
            ["ProwlBack1"] = new Vector4(32, 455, 177, 434),
            ["ProwlBack2"] = new Vector4(95, 395, 166, 464),
            ["ProwlBack3"] = new Vector4(88, 439, 234, 459),
            ["ProwlBack4"] = new Vector4(83, 464, 165, 394),
            ["LandFront1"] = new Vector4(43, 471, 95, 475),
            ["LandNear1"] = new Vector4(48, 475, 109, 474),
            ["LandSide1"] = new Vector4(52, 476, 105, 478),
            ["LandFar1"] = new Vector4(35, 475, 84, 478),
            ["LandBack1"] = new Vector4(54, 479, 104, 475),
            ["LandFront2"] = new Vector4(68, 477, 111, 470),
            ["LandNear2"] = new Vector4(55, 476, 102, 476),
            ["LandSide2"] = new Vector4(65, 476, 108, 479),
            ["LandFar2"] = new Vector4(47, 477, 91, 476),
            ["LandBack2"] = new Vector4(52, 477, 108, 475)
        };

        public Vector2Int CountShoes(Camera camera, SpriteRenderer ink)
        {
            Vector4 point = _shoes[ink.sprite.name];
            Vector3 left = FindDrawingPoint(camera, ink, point.x / 500, 1 - point.y / 500);
            Vector3 right = FindDrawingPoint(camera, ink, point.z / 500, 1 - point.w / 500);
            return new Vector2Int(CountAttached(camera, left), CountAttached(camera, right));
        }

        public float GetCentreAtHeight(Camera lens, Vector3 line, float halfSpan)
        {
            Vector3 above = Vector3.up * halfSpan;
            int first = Mathf.CeilToInt(lens.WorldToViewportPoint(line - above).y * _size);
            int last = Mathf.FloorToInt(lens.WorldToViewportPoint(line + above).y * _size);
            int count = 0;
            int sum = 0;
            for (int row = first; row <= last; row++)
            {
                for (int x = 0; x < _size; x++)
                {
                    if (_regions[row * _size + x] == _body)
                    {
                        sum += x;
                        count++;
                    }
                }
            }

            Vector3 across = lens.transform.right;
            float centre = lens.WorldToViewportPoint(line).x;
            float unit = lens.WorldToViewportPoint(line + across).x - centre;
            Assert.Greater(count, _size);
            return ((float)sum / count / _size - centre) / unit;
        }

        public float MeasureLowerSpan(Camera camera, Vector3 floor)
        {
            Vector3 at = floor + Vector3.up * .32f;
            int knees = Mathf.CeilToInt(camera.WorldToViewportPoint(at + Vector3.up * .28f).y * _size);
            int left = _size;
            int right = 0;
            for (int row = 0; row < knees; row++)
            {
                for (int x = 0; x < _size; x++)
                {
                    if (_regions[row * _size + x] == _body)
                    {
                        left = Mathf.Min(left, x);
                        right = Mathf.Max(right, x);
                    }
                }
            }

            Vector3 across = camera.transform.right;
            float metre = camera.WorldToViewportPoint(at + across).x - camera.WorldToViewportPoint(at).x;
            return (right - left) / (_size * metre);
        }

        public int CountWaistGaps(Camera camera, SpriteRenderer ink)
        {
            float pivot = ink.sprite.pivot.x / ink.sprite.rect.height;
            Vector3 centre = FindDrawingPoint(camera, ink, pivot, .535f);
            Vector3 axis = camera.transform.right * .18f + Vector3.up * .046f;
            Vector3 first = camera.WorldToViewportPoint(centre - axis);
            Vector3 last = camera.WorldToViewportPoint(centre + axis);
            int x = Mathf.FloorToInt(camera.WorldToViewportPoint(centre).x * _size);
            int bottom = Mathf.CeilToInt(first.y * _size);
            int top = Mathf.FloorToInt(last.y * _size);
            int span = Mathf.FloorToInt((last.x - first.x) * _size * .5f);
            int count = 0;
            for (int y = bottom; y <= top; y++)
            {
                int row = y * _size;
                int longest = 0;
                int width = 0;
                for (int i = x - span; i <= x + span; i++)
                {
                    if (_regions[row + i] == _body)
                    {
                        width++;
                        longest = Mathf.Max(longest, width);
                    }
                    else
                    {
                        width = 0;
                    }
                }

                count += Mathf.Max(0, Mathf.CeilToInt(.66f * span) - longest);
            }

            return count;
        }

        private Vector3 FindDrawingPoint(Camera camera, SpriteRenderer ink, float across, float above)
        {
            float side = across - ink.sprite.pivot.x / ink.sprite.rect.height;
            if (ink.flipX)
            {
                side = -side;
            }

            Vector3 offset = camera.transform.right * side + Vector3.up * above;
            return ink.transform.position + offset * ink.transform.lossyScale.y;
        }
    }
}
#endif
