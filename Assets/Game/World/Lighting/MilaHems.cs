using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Landing.World
{
    public class MilaHems : IDisposable
    {
        public const int GuideHeight = 500;
        private const int Samples = 512;
        private const int ScaleUnits = 1000;
        private readonly Dictionary<string, Vector4> _pivots = new Dictionary<string, Vector4>();
        private readonly MilaLegArt[] _legs = new MilaLegArt[5];
        private readonly Dictionary<string, float> _crowns = new Dictionary<string, float>();

        public MilaHems(IReadOnlyDictionary<string, Sprite> frames)
        {
            ReadLegs(frames);
            TextAsset profiles = Resources.Load<TextAsset>("Paper/MilaHems");
            if (profiles == null)
            {
                throw new InvalidDataException("Missing walking contours.");
            }

            string[] lines = profiles.text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var samples = new byte[Samples * lines.Length * 2];

            for (int i = 0; i < lines.Length; i++)
            {
                string[] cells = lines[i].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string name = cells[0];
                Rect frame = frames[name].rect;
                if (cells.Length < 9 || cells.Length % 2 == 0)
                {
                    throw new InvalidDataException($"Missing contour points for {name}.");
                }

                float centre = int.Parse(cells[1]) / frame.width;
                float height = int.Parse(cells[2]) / frame.height;
                float scale = int.Parse(cells[3]) / (float)ScaleUnits;
                float crown = int.Parse(cells[4]) / frame.width;
                _crowns.Add(name, (crown - centre) * frame.width / frame.height * scale);
                _pivots.Add(name, new Vector4(centre, height, scale, (i + .5f) / lines.Length));
                ReadContour(cells, frame, samples, i);
            }

            Contours = new Texture2D(Samples, lines.Length, TextureFormat.RG16, false, true)
            {
                name = "Mila • clothing contours",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Contours.LoadRawTextureData(samples);
            Contours.Apply(false, true);
        }

        public Texture2D Contours { get; }

        public MilaLegArt GetLeg(int column)
        {
            return _legs[column];
        }

        public Vector4 GetBelt(string frame)
        {
            return _pivots[frame];
        }

        public float GetCrown(string frame)
        {
            return _crowns[frame];
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Contours);
        }

        private void ReadLegs(IReadOnlyDictionary<string, Sprite> frames)
        {
            TextAsset file = Resources.Load<TextAsset>("Paper/MilaSteps");
            if (file == null)
            {
                throw new InvalidDataException("Missing shoe and leg art.");
            }

            string[] rows = file.text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            if (rows.Length != _legs.Length)
            {
                throw new InvalidDataException("A shoe and leg are required for all five views.");
            }

            for (int i = 0; i < rows.Length; i++)
            {
                _legs[i] = new MilaLegArt(frames, rows[i]);
            }
        }

        private void ReadContour(string[] cells, Rect frame, byte[] samples, int row)
        {
            float last = -1;
            float height = int.Parse(cells[6]);
            int column = 0;
            for (int i = 5; i <= cells.Length; i += 2)
            {
                float next = frame.width + 1;
                float bottom = height;
                if (i < cells.Length)
                {
                    next = int.Parse(cells[i]);
                    bottom = int.Parse(cells[i + 1]);
                    if (next <= last || next > frame.width || bottom < 0 || bottom > frame.height)
                    {
                        throw new InvalidDataException($"Invalid walking contour for {cells[0]}.");
                    }
                }

                while (column < Samples)
                {
                    float x = (column + .5f) * frame.width / Samples;
                    if (x > next)
                    {
                        break;
                    }

                    float y = Mathf.Lerp(height, bottom, Mathf.InverseLerp(last, next, x));
                    int value = Mathf.RoundToInt(y * ushort.MaxValue / frame.height);
                    int index = (row * Samples + column) * 2;
                    samples[index] = (byte)(value & 255);
                    samples[index + 1] = (byte)(value >> 8);
                    column++;
                }

                last = next;
                height = bottom;
            }
        }
    }
}
