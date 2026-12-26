using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class HintColumn
    {
        private readonly RectTransform _column;
        private readonly Text[] _keys = new Text[8];
        private readonly Text[] _actions = new Text[8];
        private readonly Image[] _caps = new Image[8];
        private bool _isMelee;

        public HintColumn(PrintView print, Transform parent)
        {
            _column = print.Place(parent, "Controls", -146, 19, 263, 390, 1, .5f);

            for (int i = 0; i < _keys.Length; i++)
            {
                float y = 165 - i * 47;
                _caps[i] = print.Picture(_column, "Cap", 92, y, 42, 42);
                _keys[i] = print.Label(_column, "", 92, y + 2, 67, 41, 18, print.Art.Title, print.Ink("382D27"));
                _actions[i] = print.Label(_column, "", -41, y + 1, 193, 40, 20, print.Art.Text,
                    print.Ink("FFF3D7"), TextAnchor.MiddleRight);
                print.Shadow(_actions[i], 2);
            }

            Set(0, "F", "Действие");
            Set(1, "C", "Мила");
            Set(2, "Tab", "Вещмешок");
            Set(5, "Q E", "Наклон");
            Set(6, "M", "Карта");
            Set(7, "F1", "Полигон");
            ShowCombat(false);
        }

        public void Refresh(bool isShowing, bool isMelee)
        {
            if (_column.gameObject.activeSelf != isShowing)
            {
                _column.gameObject.SetActive(isShowing);
            }

            if (_isMelee != isMelee)
            {
                ShowCombat(isMelee);
            }
        }

        private void ShowCombat(bool isMelee)
        {
            _isMelee = isMelee;

            if (_isMelee)
            {
                Set(3, "ЛКМ", "Быстрый");
                Set(4, "ПКМ", "Сильный");
                return;
            }

            Set(3, "R", "Перезарядить");
            Set(4, "V", "Приклад");
        }

        private void Set(int index, string symbol, string caption)
        {
            _keys[index].text = symbol;
            _actions[index].text = caption;
            float width = 39;

            if (symbol.Length > 1)
            {
                width = 59;
            }

            _caps[index].rectTransform.sizeDelta = new Vector2(width, 39);
        }
    }
}
