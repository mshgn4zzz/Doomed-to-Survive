using System;
using System.Collections.Generic;
using Landing.World;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class Stationery : IDisposable
    {
        private readonly List<MenuTap> _parts = new List<MenuTap>();

        public Stationery(PrintView print)
        {
            Print = print;
            Ink = print.Ink("202D35");
            Faint = print.Ink("6C523B");
            Red = print.Ink("9B2919");
            Teal = print.Ink("145449");
            White = print.Ink("FFF1CD");
        }

        public event Action<MenuTap> Pressed;

        public PrintView Print { get; }
        public ArtLibrary Art => Print.Art;
        public Color Ink { get; }
        public Color Faint { get; }
        public Color Red { get; }
        public Color Teal { get; }
        public Color White { get; }

        public MenuTap Command(Transform parent, BookAction request, int index, string caption, float x, float y,
            float width, float height, string key = "Brush", int size = 22, float opacity = 1)
        {
            Image stroke = Print.Picture(parent, key, x, y, width, height);
            stroke.gameObject.name = request + "." + index;
            Text label = null;

            if (string.IsNullOrEmpty(caption) == false)
            {
                Color text = White;
                Font font = Art.Title;

                if (key == "Tape" || key == "Ticket" || key == "Cap")
                {
                    text = Ink;
                    font = Art.Text;
                }

                label = Print.Label(stroke.transform, caption, 0, 0, width * .91f, height, size, font, text);
            }

            MenuTap tap = stroke.gameObject.AddComponent<MenuTap>();
            tap.Bind(stroke, label, request, index, opacity);
            tap.Clicked += OnTap;
            _parts.Add(tap);
            return tap;
        }

        public Text Write(Transform parent, string text, float x, float y, float w, float h, int size, Color ink)
        {
            return Print.Label(parent, text, x, y, w, h, size, Art.Text, ink, TextAnchor.MiddleLeft);
        }

        public Text Title(Transform parent, string text, float x, float y, float width, int size = 34)
        {
            return Print.Label(parent, text, x, y, width, 64, size, Art.Title, Ink, TextAnchor.MiddleLeft);
        }

        public Image Icon(Transform parent, string key, float x, float y, float size)
        {
            Image icon = Print.Picture(parent, key, x, y, size, size);
            icon.preserveAspect = true;
            return icon;
        }

        public void Dispose()
        {
            foreach (MenuTap part in _parts)
            {
                if (part != null)
                {
                    part.Clicked -= OnTap;
                }
            }

            _parts.Clear();
        }

        private void OnTap(MenuTap tap)
        {
            Pressed?.Invoke(tap);
        }
    }
}
