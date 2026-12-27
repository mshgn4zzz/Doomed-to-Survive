using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class HintColumn
    {
        private readonly RectTransform _column;
        private readonly CanvasGroup _ink;
        private readonly Text[] _keys = new Text[8];
        private readonly Text[] _actions = new Text[8];
        private readonly Image[] _caps = new Image[8];
        private bool _isMelee;
        private bool _isBriefing;

        public HintColumn(PrintView print, Transform parent)
        {
            _column = print.Place(parent, "Controls", -146, 19, 263, 390, 1, .5f);
            _ink = _column.gameObject.AddComponent<CanvasGroup>();
            _ink.blocksRaycasts = false;

            for (int i = 0; i < _keys.Length; i++)
            {
                float y = 165 - i * 47;
                _caps[i] = print.Picture(_column, "Cap", 92, y, 42, 42);
                _keys[i] = print.Label(_column, "", 92, y + 2, 67, 41, 18, print.Art.Title, print.Ink("382D27"));
                _actions[i] = print.Label(_column, "", -41, y + 1, 193, 40, 20, print.Art.Text,
                    print.Ink("FFF3D7"), TextAnchor.MiddleRight);
                print.Shadow(_actions[i], 2);
            }

            SetMode(true, false);
        }

        public void Refresh(bool isShowing, bool isMelee, bool isBriefing, float dt)
        {
            float opacity = 0;

            if (isShowing)
            {
                opacity = 1;

                if (_isBriefing != isBriefing)
                {
                    SetMode(isBriefing, isMelee);
                }
                else if (isBriefing == false && _isMelee != isMelee)
                {
                    ShowCombat(isMelee);
                }
            }

            _ink.alpha = Mathf.MoveTowards(_ink.alpha, opacity, dt * 5);
            bool isVisible = _ink.alpha > 0;

            if (_column.gameObject.activeSelf != isVisible)
            {
                _column.gameObject.SetActive(isVisible);
            }
        }

        private void SetMode(bool isBriefing, bool isMelee)
        {
            _isBriefing = isBriefing;

            for (int i = 0; i < _keys.Length; i++)
            {
                bool isVisible = isBriefing == false || i >= 2 && i <= 5;
                _keys[i].gameObject.SetActive(isVisible);
                _caps[i].gameObject.SetActive(isVisible);
                _actions[i].gameObject.SetActive(isVisible);
            }

            if (isBriefing)
            {
                Set(2, "F", "Действие");
                Set(3, "Tab", "Вещмешок");
                Set(4, "F1", "Все клавиши");
                Set(5, "Z", "Скрыть");
                return;
            }

            Set(0, "F", "Действие");
            Set(1, "C", "Приказы Миле");
            Set(2, "Tab", "Вещмешок");
            Set(5, "Q E", "Наклон");
            Set(6, "M", "Карта");
            Set(7, "F1", "Все клавиши");
            ShowCombat(isMelee);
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
