using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class ArmoryView
    {
        private readonly Stationery _pen;
        private readonly MenuTap[] _slots = new MenuTap[6];
        private readonly RawImage[] _models = new RawImage[6];
        private readonly Text[] _names = new Text[6];
        private readonly Text[] _loans = new Text[6];
        private readonly Text _heading;
        private readonly Text _mode;
        private readonly Text _stats;
        private readonly Text _tip;
        private readonly Text _caption;
        private readonly Text _turn;
        private readonly MenuTap _take;
        private readonly MenuTap _lend;
        private readonly RectTransform _map;
        private readonly Text[] _plot = new Text[30];
        private readonly RawImage _selected;

        public ArmoryView(Stationery pen, Transform page)
        {
            _pen = pen;
            pen.Title(page, "Арсенал", -281, 270, 414, 38);
            pen.Print.Label(page, "01 — 06", -145, 271, 164, 47, 21, pen.Art.Mono, pen.Red);

            for (int i = 0; i < _slots.Length; i++)
            {
                float x = -442 + i % 2 * 253;
                float y = 124 - i / 2 * 177;
                _slots[i] = pen.Command(page, BookAction.Inspect, i, "", x, y, 253, 161, "Tape");
                Transform anchor = _slots[i].transform;
                _models[i] = CreatePlate(anchor, 0, 17, 194);
                _names[i] = pen.Print.Label(anchor, "", 0, -52, 213, 41, 22, pen.Art.Title, pen.Ink);
                _loans[i] = pen.Print.Label(anchor, "У Милы", -73, 43, 79, 28, 16, pen.Art.Title, pen.Red);
            }

            _heading = pen.Title(page, "", 313, 270, 488, 37);
            _mode = pen.Print.Label(page, "", 374, 271, 179, 47, 19, pen.Art.Mono, pen.Red, TextAnchor.MiddleRight);
            _selected = CreatePlate(page, 312, 124, 399);
            _stats = pen.Write(page, "", 220, -81, 307, 196, 21, pen.Ink);
            _stats.lineSpacing = 1.13f;
            _map = pen.Print.Place(page, "Trajectory", 456, -81, 199, 205);
            pen.Print.Picture(_map, "Brush", 0, 4, 190, 187);
            _caption = pen.Print.Label(_map, "", 0, -97, 197, 34, 17, pen.Art.Mono, pen.Red);

            for (int i = 0; i < _plot.Length; i++)
            {
                _plot[i] = pen.Print.Label(_map, "•", 0, 0, 32, 34, 16, pen.Art.Title, pen.White);
            }

            _turn = pen.Print.Label(_map, "", 0, 0, 179, 146, 23, pen.Art.Title, pen.White);
            _tip = pen.Write(page, "", 310, -229, 499, 98, 20, pen.Faint);
            _take = pen.Command(page, BookAction.Equip, 0, "Взять в руки", 181, -306, 248, 64, "Teal", 21);
            _lend = pen.Command(page, BookAction.ShareWeapon, 0, "Отдать Миле", 433, -306, 248, 64, "Brush", 21);
        }

        public void ShowSlot(int index, Texture sheet, string name, bool isSelected, bool isOnLoan)
        {
            _models[index].texture = sheet;
            _models[index].uvRect = GetCell(index);
            _loans[index].enabled = isOnLoan;
            float offset = 0;
            if (isOnLoan)
            {
                offset = 11;
            }

            _models[index].rectTransform.anchoredPosition = new Vector2(offset, 17);
            _names[index].text = index + 1 + "    " + name;
            float opacity = .34f;
            Color ink = _pen.Ink;

            if (isSelected)
            {
                opacity = 1;
                ink = _pen.Red;
                _selected.texture = sheet;
                _selected.uvRect = _models[index].uvRect;
            }

            _names[index].color = ink;
            _slots[index].SetIntensity(opacity);
        }

        public void ShowProfile(string title, string mode, string stats, string note, bool isHeld, bool isOnLoan,
            bool isNear)
        {
            _heading.text = title;
            _mode.text = mode;
            _stats.text = stats;
            _tip.text = note;
            string caption = "Взять в руки";
            _lend.SetCaption("Отдать Миле");
            _take.SetIntensity(1);
            _lend.SetIntensity(.5f);
            if (isNear)
            {
                _lend.SetIntensity(1);
            }

            if (isHeld)
            {
                caption = "Уже в руках";
            }

            if (isOnLoan)
            {
                caption = "У Милы";
                _take.SetIntensity(.42f);
                _lend.SetCaption("Забрать у Милы");
            }

            _take.SetCaption(caption);
        }

        public void Plot(Vector2[] positions, int count, string stamp)
        {
            _caption.text = "ОТДАЧА";
            _turn.text = stamp;

            if (count == 0)
            {
                _caption.text = "ЗАМАХ";
            }

            for (int i = 0; i < _plot.Length; i++)
            {
                Text mark = _plot[i];
                mark.enabled = i < count;

                if (i < count)
                {
                    mark.rectTransform.anchoredPosition = positions[i];
                    mark.color = Color.Lerp(_pen.White, new Color(1, .32f, .156f), i / (float)count);
                }
            }
        }

        private Rect GetCell(int index)
        {
            return new Rect(index % 2 * .5f, (2 - index / 2) / 3f, .5f, 1f / 3);
        }

        private RawImage CreatePlate(Transform parent, float x, float y, float width)
        {
            RectTransform anchor = _pen.Print.Place(parent, "Weapon drawing", x, y, width, width * .6f);
            var image = anchor.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }
    }
}
