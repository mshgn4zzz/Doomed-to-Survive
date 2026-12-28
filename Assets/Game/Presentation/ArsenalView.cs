using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class ArsenalView
    {
        private readonly Text _title;
        private readonly Text _counter;
        private readonly Text _reserve;
        private readonly Text _mode;
        private readonly Image _cycle;
        private readonly Text _status;
        private readonly Text _tally;
        private readonly Color _normal;
        private readonly Color _alert;

        public ArsenalView(PrintView print, Transform parent)
        {
            _normal = print.Ink("FFF2D6");
            _alert = print.Ink("FF916F");
            RectTransform anchor = print.Place(parent, "Gear", -196, 97, 355, 167, 1, 0);
            print.Picture(anchor, "Brush", 0, -10, 371, 145);
            print.Picture(anchor, "Red", -80, 46, 171, 49).transform.localRotation = Quaternion.Euler(0, 0, 3.2f);
            _title = print.Label(anchor, "", -78, 46, 160, 52, 22, print.Art.Title, _normal);
            _title.horizontalOverflow = HorizontalWrapMode.Overflow;
            _mode = print.Label(anchor, "", 71, 37, 138, 29, 16, print.Art.Mono, _normal);
            _counter = print.Label(anchor, "", -60, -8, 151, 77, 54, print.Art.Title, _normal, TextAnchor.MiddleRight);
            _reserve = print.Label(anchor, "", 92, -16, 126, 48, 25, print.Art.Mono, _normal, TextAnchor.MiddleLeft);
            _status = print.Label(anchor, "", 10, -53, 296, 36, 18, print.Art.Mono, print.Ink("D6DDD2"));
            _cycle = print.Picture(anchor, "Tape", 0, -73, 261, 9);
            _cycle.type = Image.Type.Filled;
            _cycle.fillMethod = Image.FillMethod.Horizontal;
            RectTransform stats = print.Place(parent, "Range report", -183, -58, 327, 78, 1, 1);
            print.Picture(stats, "Brush", 0, 0, 330, 73);
            _tally = print.Label(stats, "", 2, 1, 288, 56, 17, print.Art.Mono, _normal);
        }

        public void Show(string weapon, string mode, string counter, string reserve, string hint, bool isEmpty)
        {
            if (_title.text != weapon)
            {
                _title.fontSize = 22;
                _title.text = weapon;
                float width = _title.preferredWidth;
                if (width > 156)
                {
                    _title.fontSize = Mathf.Clamp(Mathf.FloorToInt(22 * 148 / width), 12, 22);
                }
            }

            _mode.text = mode;
            _counter.text = counter;
            _counter.color = _normal;

            if (isEmpty)
            {
                _counter.color = _alert;
            }

            _reserve.text = reserve;
            _status.text = hint;
        }

        public void SetTally(string text)
        {
            _tally.text = text;
        }

        public void SetProgress(float amount)
        {
            _cycle.fillAmount = amount;
        }
    }
}
