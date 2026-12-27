using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class CraftLine
    {
        private readonly Stationery _pen;
        private readonly Text _name;
        private readonly Text _cost;
        private readonly Image _icon;
        private readonly MenuTap _button;
        private readonly Image _mark;

        public CraftLine(Stationery pen, Transform page, float x, float y, int index)
        {
            _pen = pen;
            _button = pen.Command(page, BookAction.Craft, index, "", x, y, 538, 72, "Tape");
            RectTransform anchor = _button.Anchor;
            _icon = pen.Icon(anchor, "Item0", -211, 0, 57);
            _name = pen.Print.Label(anchor, "", 6, 13, 362, 27, 22, pen.Art.Title, pen.Ink, TextAnchor.MiddleLeft);
            _cost = pen.Write(anchor, "", 5, -14, 364, 24, 17, pen.Ink);
            _mark = pen.Icon(anchor, "Cap", 209, 0, 39);
            pen.Print.Label(_mark.transform, "+", 0, 2, 39, 39, 24, pen.Art.Title, pen.Teal);
        }

        public void Show(int icon, string name, string cost, bool isAvailable)
        {
            _icon.sprite = _pen.Art.Get("Item" + icon);
            _name.text = name;
            _cost.text = cost;
            _mark.gameObject.SetActive(isAvailable);

            if (isAvailable)
            {
                _name.color = _pen.Teal;
                _cost.color = _pen.Ink;
                _button.SetIntensity(.91f);
            }
            else
            {
                _name.color = _pen.Faint;
                _cost.color = _pen.Faint;
                _button.SetIntensity(.17f);
            }
        }
    }
}
