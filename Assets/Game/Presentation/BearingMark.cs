using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class BearingMark
    {
        public const float FloorThreshold = 1.82f;
        private const float LevelOffset = 19;
        private readonly Image _paw;
        private readonly RectTransform _root;
        private readonly BearingGem _gem;
        private readonly Text _edge;
        private readonly Text _level;
        private readonly Text _count;
        private readonly float _row;
        private int _total;
        private int _side;
        private int _rise;

        public BearingMark(PrintView print, Transform parent, string name, string symbol, Color colour, float row)
        {
            _row = row;
            _root = print.Place(parent, name, 0, row, 31, 31);

            if (symbol.Length == 0)
            {
                _paw = print.Picture(_root, "Paw", 0, 0, 25, 25);
                _paw.color = colour;
                Shadow outline = _paw.gameObject.AddComponent<Outline>();
                outline.effectDistance = new Vector2(1.7f, -1.7f);
                outline.effectColor = print.Ink("102024");
            }
            else if (symbol == "Threat")
            {
                _gem = _root.gameObject.AddComponent<BearingGem>();
                _gem.raycastTarget = false;
            }
            else
            {
                Write(print, symbol, 0, 0, 23, colour);
            }

            _edge = Write(print, "", 0, 0, 28, colour);
            _level = Write(print, "", 0, 0, 20, colour);
            _count = Write(print, "", 0, 0, 17, colour);
            Hide();
        }

        public float Offset { get; private set; }

        public void SetPaw(Color colour)
        {
            if (_paw != null)
            {
                _paw.color = colour;
            }
        }

        public void Hide()
        {
            if (_root.gameObject.activeSelf)
            {
                _root.gameObject.SetActive(false);
            }
        }

        public void Place(float bearing, float rise, int count = 1, bool isAttacking = false, float shift = 0)
        {
            if (_root.gameObject.activeSelf == false)
            {
                _root.gameObject.SetActive(true);
            }

            Offset = Mathf.Clamp(bearing, -BearingStrip.Limit, BearingStrip.Limit) * BearingStrip.Unit;
            _root.anchoredPosition = new Vector2(Offset, _row + shift);
            ShowSide(bearing);
            SetCount(count);
            ShowHeight(rise);

            if (_gem != null)
            {
                _gem.Alert(isAttacking);
            }
        }

        private void SetCount(int count)
        {
            if (count == _total)
            {
                return;
            }

            _total = count;
            _rise = -2;

            if (count > 1)
            {
                _count.text = count.ToString();
                float x = 14;

                if (_side == 1)
                {
                    x = -14;
                }

                _count.rectTransform.anchoredPosition = new Vector2(x, -5);
            }
            else
            {
                _count.text = "";
            }
        }

        private void ShowSide(float degrees)
        {
            int side = 0;

            if (Mathf.Abs(degrees) > BearingStrip.Limit)
            {
                side = (int)Mathf.Sign(degrees);
            }

            if (_side == side)
            {
                return;
            }

            _side = side;
            _total = -1;
            _edge.rectTransform.anchoredPosition = new Vector2(side * 20, 1);

            switch (side)
            {
                case -1:
                    _edge.text = "‹";
                    break;

                case 1:
                    _edge.text = "›";
                    break;

                default:
                    _edge.text = "";
                    break;
            }
        }

        private void ShowHeight(float height)
        {
            int level = 0;

            if (Mathf.Abs(height) > FloorThreshold)
            {
                level = (int)Mathf.Sign(height);
            }

            if (_rise == level)
            {
                return;
            }

            _rise = level;
            float x = -LevelOffset;

            if (_side == -1)
            {
                x = LevelOffset;
            }

            float y = 0;

            if (_side != 0 && _total > 1)
            {
                y = 10;
            }

            _level.rectTransform.anchoredPosition = new Vector2(x, y);

            switch (level)
            {
                case -1:
                    _level.text = "↓";
                    break;

                case 1:
                    _level.text = "↑";
                    break;

                default:
                    _level.text = "";
                    break;
            }
        }

        private Text Write(PrintView print, string caption, float x, float y, int size, Color ink)
        {
            Text label = print.Label(_root, caption, x, y, 44, 30, size, print.Art.Mono, ink);
            print.Shadow(label, 2.1f);
            return label;
        }
    }
}
