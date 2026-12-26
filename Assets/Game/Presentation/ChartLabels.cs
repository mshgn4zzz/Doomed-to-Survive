using System.Collections.Generic;
using Landing.Application;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class ChartLabels
    {
        private readonly PrintView _print;
        private readonly RectTransform _page;
        private readonly Text _number;
        private readonly Text _floor;
        private readonly Text _switch;
        private readonly Text _scale;
        private readonly Text _position;
        private readonly List<Text> _names = new List<Text>();
        private readonly List<Rect> _areas = new List<Rect>();
        private readonly Color _graphite;
        private readonly Color _red;
        private readonly Color _pencil;
        private readonly Font _stamp;
        private readonly Font _title;
        private readonly Font _script;
        private readonly Font _machine;
        private ChartPage _shown;
        private Vector2 _centre;
        private int _count;
        private int _total;
        private int _floorDelta;
        private int _east;
        private int _north;
        private float _size;

        public ChartLabels(PrintView print, RectTransform page)
        {
            _page = page;
            _print = print;
            _graphite = print.Ink("284240");
            _red = print.Ink("882F21");
            _pencil = print.Ink("203D56");
            _title = print.Art.Title;
            _machine = print.Art.Mono;
            _stamp = print.Art.Narrow;
            _script = print.Art.Pencil;
            Write("СХЕМА ПРОХОДОВ", -362, 338, 386, 31, _title, _graphite, TextAnchor.MiddleLeft);
            Write("площадка № 9", -57, 338, 244, 39, _script, _pencil).rectTransform.Rotate(0, 0, 3.2f);
            _number = Write("", 198, 335, 226, 19, _machine, _graphite, TextAnchor.MiddleRight);
            Write("ПЛАН  ЭТАЖА", 440, 279, 177, 14, _machine, _graphite);
            _floor = Write("", 440, 247, 188, 31, _stamp, _red);
            _position = Write("", 442, 174, 215, 28, _script, _pencil);
            Write("Я здесь", 457, 82, 143, 28, _script, _pencil, TextAnchor.MiddleLeft);
            Write("Мой путь", 457, 27, 143, 28, _script, _pencil, TextAnchor.MiddleLeft);
            Write("Стена", 457, -28, 143, 28, _script, _pencil, TextAnchor.MiddleLeft);
            Write("Лестница", 457, -82, 143, 28, _script, _pencil, TextAnchor.MiddleLeft);
            Write("С", 439, -160, 37, 21, _title, _red);
            Write("Ю", 439, -263, 37, 18, _title, _graphite);
            Write("З", 383, -214, 37, 18, _title, _graphite);
            Write("В", 494, -214, 37, 18, _title, _graphite);
            _scale = Write("", -399, -334, 289, 18, _machine, _graphite, TextAnchor.MiddleLeft);
            Write("После грохота сверяй заново", 6, -327, 457, 31, _script, _red).rectTransform.Rotate(0, 0, 1.7f);
            _switch = Write("", 427, -325, 280, 18, _machine, _graphite);
        }

        public void Show(ChartPage page, ChartBook book, float scale, Vector2 centre)
        {
            int delta = book.Current.Level - page.Level;

            if (_shown == page && _count == page.Notes.Count && book.PageCount == _total && _floorDelta == delta &&
                _east == page.East && _north == page.North && _centre == centre && Mathf.Approximately(_size, scale))
            {
                return;
            }

            _shown = page;
            _count = page.Notes.Count;
            _size = scale;
            _centre = centre;
            _total = book.PageCount;
            _floorDelta = delta;
            _east = page.East;
            _north = page.North;
            _floor.text = "УРОВЕНЬ  " + page.Level.ToString("+0;-0;0");
            _number.text = $"ЛИСТ  {book.GetNumber(page):00}  ИЗ  {_total:00}";
            _scale.text = "1 КЛЕТКА  =  1 М";
            _switch.text = "";

            if (_total > 1)
            {
                _switch.text = "Q  /  E    СМЕНИТЬ ЛИСТ";
            }

            _areas.Clear();
            _position.text = "Я на этом этаже";

            if (delta > 0)
            {
                _position.text = "Я выше";
            }
            else if (delta < 0)
            {
                _position.text = "Я ниже";
            }
            else
            {
                var cell = new Vector2(_east + .5f, _north + .5f);
                Vector2 marker = (cell / ChartPage.CellsPerMetre - centre) * scale;
                _areas.Add(new Rect(marker.x - 19, marker.y - 17, 38, 34));
            }

            int index = 0;

            foreach (PaperNote place in page.Notes)
            {
                Vector2 point = (new Vector2(place.East + .5f, place.North + .5f) / ChartPage.CellsPerMetre - centre)
                    * scale;
                float size = Mathf.Clamp(19 + scale * .273f, 20, 32);

                if (TryLocate(place.Caption.Length, point, size, out Rect bounds) == false)
                {
                    continue;
                }

                _areas.Add(bounds);

                if (index == _names.Count)
                {
                    Text label = Write("", 0, 0, 227, 25, _script, _pencil);
                    label.fontStyle = FontStyle.Bold;
                    Outline halo = label.gameObject.AddComponent<Outline>();
                    halo.effectDistance = new Vector2(1.48f, -1.48f);
                    halo.effectColor = _print.Ink("E7D7ADE0");
                    _names.Add(label);
                }

                Text name = _names[index];
                name.gameObject.SetActive(true);
                name.text = place.Caption;
                name.fontSize = Mathf.RoundToInt(size);
                name.rectTransform.anchoredPosition = bounds.center + new Vector2(-116, -6);
                name.rectTransform.localRotation = Quaternion.Euler(0, 0, (place.North % 5) * 1.11f);
                index++;
            }

            for (int i = index; i < _names.Count; i++)
            {
                _names[i].gameObject.SetActive(false);
            }
        }

        private bool TryLocate(int length, Vector2 anchor, float size, out Rect bounds)
        {
            var label = new Vector2(length * size * .465f + 15, size + 8);

            for (int i = 0; i < 4; i++)
            {
                Vector2 at = anchor;

                if (i < 2)
                {
                    at.y += (1 - 2 * i) * (size * .68f + 6);
                }
                else
                {
                    at.x += (5 - 2 * i) * (label.x * .5f + 25);
                }

                bounds = new Rect(at - label * .5f, label);

                if (Mathf.Abs(at.x) + label.x * .5f > 417 || Mathf.Abs(at.y) + label.y * .5f > 278)
                {
                    continue;
                }

                bool isClear = true;

                foreach (Rect occupied in _areas)
                {
                    if (occupied.Overlaps(bounds))
                    {
                        isClear = false;
                        break;
                    }
                }

                if (isClear)
                {
                    return true;
                }
            }

            bounds = default;
            return false;
        }

        private Text Write(string name, float x, float y, float width, int size, Font font, Color ink,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            return _print.Label(_page, name, x, y, width, size * 1.91f, size, font, ink, alignment);
        }
    }
}
