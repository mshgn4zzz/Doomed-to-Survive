using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landing.World
{
    public class ArtLibrary : IDisposable
    {
        private readonly Dictionary<string, Sprite> _frames = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, float> _sights = new Dictionary<string, float>();

        private ReliefSheet _hostileRelief;
        private ShadowBank _hostileShadows;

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

                if (cells.Length > 7)
                {
                    pivot.x = int.Parse(cells[7]) / rect.width;
                }

                if (cells.Length > 8)
                {
                    _sights.Add(cells[1], int.Parse(cells[8]) / rect.height);
                }

                Sprite sprite = Sprite.Create(texture, rect, pivot, rect.height, 0, SpriteMeshType.FullRect);
                sprite.name = cells[1];
                _frames.Add(sprite.name, sprite);
            }

            Shader shader = Resources.Load<Shader>("Paper/Signal");

            if (shader == null)
            {
                throw new InvalidOperationException("Missing attack signal shader.");
            }

            Signal = new Material(shader);
            Shader contact = Resources.Load<Shader>("Paper/Contact");

            if (contact == null)
            {
                throw new InvalidOperationException("Missing foot contact shader.");
            }

            Contact = new Material(contact);
            Caption = Resources.Load<Material>("Paper/Caption");

            if (Caption == null)
            {
                throw new InvalidOperationException("Missing caption falloff material.");
            }

            Text = ReadFont("Rubik-Medium");
            Title = ReadFont("RussoOne-Regular");
            Narrow = ReadFont("Oswald-SemiBold");
            Mono = ReadFont("IBMPlexMono-Medium");
            Pencil = ReadFont("Caveat");
        }

        public Material Caption { get; }
        public MilaLandmarks Landmarks { get; } = new MilaLandmarks();
        public ReliefSheet Relief { get; } = new ReliefSheet();
        public DrawingGrid Guides { get; } = new DrawingGrid("TurnGuides", "ARC1", TextureFormat.RGBA32);
        public DrawingGrid Seams { get; } = new DrawingGrid("Armholes", "SEW1", TextureFormat.RGBA32);
        public ShadowBank Shadows { get; } = new ShadowBank();
        public Material Signal { get; }
        public Material Contact { get; }
        public Font Text { get; }
        public Font Title { get; }
        public Font Narrow { get; }
        public Font Mono { get; }
        public Font Pencil { get; }
        public int FrameCount => _frames.Count;

        public ReliefSheet GetRelief(bool isMila)
        {
            if (isMila)
            {
                return Relief;
            }

            if (_hostileRelief == null)
            {
                _hostileRelief = new ReliefSheet("Threat");
            }

            return _hostileRelief;
        }

        public ShadowBank GetShadows(bool isMila)
        {
            if (isMila)
            {
                return Shadows;
            }

            if (_hostileShadows == null)
            {
                _hostileShadows = new ShadowBank("Threat");
            }

            return _hostileShadows;
        }

        public Sprite Get(string name)
        {
            return _frames[name];
        }

        public float GetSightHeight(string frame)
        {
            if (_sights.TryGetValue(frame, out float height))
            {
                return height;
            }

            return .5f;
        }

        public void Dispose()
        {
            _hostileShadows?.Dispose();
            _hostileRelief?.Dispose();
            Shadows.Dispose();
            Guides.Dispose();
            Seams.Dispose();
            Relief.Dispose();
            foreach (Sprite frame in _frames.Values)
            {
                UnityEngine.Object.Destroy(frame);
            }

            _frames.Clear();
            _sights.Clear();
            UnityEngine.Object.Destroy(Signal);
            UnityEngine.Object.Destroy(Contact);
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
