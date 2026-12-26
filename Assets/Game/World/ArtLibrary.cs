using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landing.World
{
    public class ArtLibrary : IDisposable
    {
        private readonly Dictionary<string, Sprite> _frames = new Dictionary<string, Sprite>();

        public ArtLibrary()
        {
            TextAsset atlas = Resources.Load<TextAsset>("Frames/Atlas");

            if (atlas == null)
            {
                throw new InvalidOperationException("Missing frame atlas.");
            }

            var textures = new Dictionary<string, Texture2D>();

            foreach (string row in atlas.text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] cells = row.Trim().Split(' ');

                if (textures.TryGetValue(cells[0], out Texture2D texture) == false)
                {
                    texture = Resources.Load<Texture2D>("Frames/" + cells[0]);

                    if (texture == null)
                    {
                        throw new InvalidOperationException($"Missing atlas texture {cells[0]}.");
                    }

                    textures.Add(cells[0], texture);
                }

                var rect = new Rect(int.Parse(cells[2]), int.Parse(cells[3]), int.Parse(cells[4]), int.Parse(cells[5]));
                var pivot = new Vector2(.5f, .5f);

                if (cells[6] == "1")
                {
                    pivot.y = 0;
                }

                Sprite sprite = Sprite.Create(texture, rect, pivot, rect.height, 0, SpriteMeshType.FullRect);
                sprite.name = cells[1];
                _frames.Add(sprite.name, sprite);
            }

            Text = ReadFont("Rubik-Medium");
            Title = ReadFont("RussoOne-Regular");
            Narrow = ReadFont("Oswald-SemiBold");
            Mono = ReadFont("IBMPlexMono-Medium");
        }

        public Font Text { get; }
        public Font Title { get; }
        public Font Narrow { get; }
        public Font Mono { get; }
        public int FrameCount => _frames.Count;

        public Sprite Get(string name)
        {
            return _frames[name];
        }

        public void Dispose()
        {
            foreach (Sprite frame in _frames.Values)
            {
                UnityEngine.Object.Destroy(frame);
            }

            _frames.Clear();
        }

        private Font ReadFont(string name)
        {
            Font font = Resources.Load<Font>("Print/" + name);

            if (font == null)
            {
                throw new InvalidOperationException($"Missing print font {name}.");
            }

            return font;
        }
    }
}
