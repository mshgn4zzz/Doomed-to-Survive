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
        private readonly Text _controls;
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
        private bool _isWatching;
        private bool _isLayered;
        private bool _isSeparated;

        public StudyLabels(PrintView print)
        {
            _root = print.CanvasRoot("Mila • comparison", 3);
            var band = print.Place(_root, "Controls", 0, 58, 1026, 100, .5f, 0);
            _instructions = band.gameObject.AddComponent<CanvasGroup>();
            print.Picture(band, "Brush", 0, 0, 1241, 118);
            _caption = print.Label(band, "", 0, 16, 1164, 34, 17, print.Art.Title, print.Ink("FFF0D4"));
            _controls = print.Label(band, "", 0, -16, 1152, 30, 18, print.Art.Text, print.Ink("CFDBD8"));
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

            if (playback.Motion != _motion || playback.Relief != _isRelief ||
                playback.IsLayered != _isLayered || playback.IsSeparated != _isSeparated ||
                playback.IsWatching != _isWatching)
            {
                _isWatching = playback.IsWatching;
                _isLayered = playback.IsLayered;
                _isSeparated = playback.IsSeparated;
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
                    line += Mark(item, i == index) + "   ";
                }

                string look = "";
                if (playback.CanWatch())
                {
                    look = "   " + Mark("G Взгляд", _isWatching);
                }

                _controls.text = "Tab Действия   ЛКМ Стоп   V Обход   R Поворот   " + Mark("M Слои", _isLayered) +
                    look + "   " + Mark("X Разбор", _isSeparated) + "   F Свет   T Фонарь   F9 Сброс   Z Клавиши";
                string status = "выкл.";

                if (_isRelief)
                {
                    status = "вкл.";
                }

                _caption.text = line + "C  Объём " + status;
            }

            _time = Mathf.Max(0, _time - delta);
            _instructions.alpha = Mathf.Clamp01(_time * 2);
            _root.gameObject.SetActive(input.IsObserving == false);
        }

        private string Mark(string label, bool isActive)
        {
            if (isActive)
            {
                return "<color=#F9C17C>" + label + "</color>";
            }

            return label;
        }
    }
}
