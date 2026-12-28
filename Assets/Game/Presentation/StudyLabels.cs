using Landing.World;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class StudyLabels
    {
        private const float HintDuration = 10f;
        private readonly RectTransform _root;
        private readonly CanvasGroup _instructions;
        private readonly Text _caption;
        private readonly string[] _actions =
        {
            "Стойка", "Шаг", "Шорох", "Присед", "Бег", "Крадётся", "Пистолет", "Карабин", "Дозор", "Смена"
        };
        private readonly string[] _field =
        {
            "Речь", "Вода", "Суп", "Бинт", "Аптечка", "Таблетки", "Ткань", "Фильтр", "Очистка", "Толчок"
        };
        private float _time = HintDuration;
        private StudyMotion _motion;
        private bool _isRelief;

        public StudyLabels(PrintView print)
        {
            _root = print.CanvasRoot("Mila • comparison", 3);
            var band = print.Place(_root, "Controls", 0, 58, 1026, 100, .5f, 0);
            _instructions = band.gameObject.AddComponent<CanvasGroup>();
            print.Picture(band, "Brush", 0, 0, 1241, 118);
            const string Second = "Tab  Ещё действия    ЛКМ  Стоп    V  Обход    Колесо  Ракурс    R  Вращение" +
                "    F  Свет    T  Фонарь    F9  Сброс    Z  Клавиши";
            _caption = print.Label(band, "", 0, 16, 1164, 34, 17, print.Art.Title, print.Ink("FFF0D4"));
            print.Label(band, Second, 0, -16, 1098, 30, 18, print.Art.Text, print.Ink("CFDBD8"));
        }

        public void Refresh(FieldInput input, StudyPlayback playback, float delta)
        {
            if (input.IsHint)
            {
                if (_time > 0)
                {
                    _time = 0;
                }
                else
                {
                    _time = HintDuration;
                }
            }

            if (playback.Motion != _motion || playback.Relief != _isRelief)
            {
                _motion = playback.Motion;
                _isRelief = playback.Relief;
                _time = Mathf.Max(_time, 2.5f);
                string[] choices = _actions;
                int index = (int)_motion;
                if (playback.IsFieldPage)
                {
                    choices = _field;
                    index -= (int)StudyMotion.Talk;
                }

                if (input.IsPack)
                {
                    _time = HintDuration;
                }

                string line = "";
                for (int i = 0; i < choices.Length; i++)
                {
                    string item = (i + 1) % 10 + "  " + choices[i];
                    if (i == index)
                    {
                        item = "<color=#F9C17C>" + item + "</color>";
                    }

                    line += item + "   ";
                }

                string status = "выкл.";

                if (_isRelief)
                {
                    status = "вкл.";
                }

                _caption.text = line + "C   Объём " + status;
            }

            _time = Mathf.Max(0, _time - delta);
            _instructions.alpha = Mathf.Clamp01(_time * 2);
            _root.gameObject.SetActive(input.IsObserving == false);
        }
    }
}
