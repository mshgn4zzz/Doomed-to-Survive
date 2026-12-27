using Landing.World;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class StudyLabels
    {
        private const float HintDuration = 10f;
        private const float StandingTag = 1.94f;
        private const float CrouchingTag = 1.72f;
        private readonly Camera _camera;
        private readonly RectTransform _root;
        private readonly RectTransform _sprite;
        private readonly RectTransform _model;
        private readonly CanvasGroup _instructions;
        private readonly Text _caption;
        private readonly Color _paper;
        private readonly string[] _actions = { "Стойка", "Шаг", "Шорох", "Присед" };
        private float _time = HintDuration;
        private StudyMotion _motion;
        private StudyLayout _nextLayout = StudyLayout.Sprite;

        public StudyLabels(PrintView print, FieldRig rig)
        {
            _camera = rig.Camera;
            _root = print.CanvasRoot("Mila • comparison", 3);
            _paper = print.Ink("FFF0D4");
            _sprite = CreateLabel(print, "2D");
            _model = CreateLabel(print, "3D");
            var band = print.Place(_root, "Controls", 0, 58, 950, 100, .5f, 0);
            _instructions = band.gameObject.AddComponent<CanvasGroup>();
            print.Picture(band, "Brush", 0, 0, 1018, 118);
            const string Second = "V   Обход     Колесо   Ракурс     R   Вращение     F   Свет     T   Фонарь" +
                "     F9   Сброс     Z   Клавиши";
            _caption = print.Label(band, "", 0, 16, 918, 34, 20, print.Art.Title, _paper);
            print.Label(band, Second, 0, -16, 920, 30, 18, print.Art.Text, print.Ink("CFDBD8"));
            ShowSelection();
        }

        public void Refresh(FieldInput input, StudyFloor floor, StudyPlayback playback, float delta)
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

            StudyLayout next = playback.GetNextLayout(input.IsHeld);

            if (playback.Motion != _motion || next != _nextLayout)
            {
                _motion = playback.Motion;
                _nextLayout = next;
                ShowSelection();
            }

            _time = Mathf.Max(0, _time - delta);
            _instructions.alpha = Mathf.Clamp01(_time * 2);
            _root.gameObject.SetActive(input.IsObserving == false);
            float elevation = StandingTag;

            if (playback.Motion == StudyMotion.Crouch)
            {
                elevation = CrouchingTag;
            }

            PlaceLabel(_sprite, floor.Illustration, elevation);
            PlaceLabel(_model, floor.Model, elevation);

            if (_sprite.gameObject.activeSelf && _model.gameObject.activeSelf &&
                Vector2.Scale(_sprite.anchorMin - _model.anchorMin, _root.rect.size).magnitude < 70f)
            {
                _sprite.gameObject.SetActive(false);
                _model.gameObject.SetActive(false);
            }
        }

        private RectTransform CreateLabel(PrintView print, string name)
        {
            RectTransform label = print.Place(_root, name, 0, 0, 64, 34);
            print.Picture(label, "Brush", 0, 0, 84, 40);
            print.Label(label, name, 0, 0, 55, 30, 20, print.Art.Title, _paper);
            return label;
        }

        private void PlaceLabel(RectTransform label, Transform target, float height)
        {
            Vector3 point = target.position + Vector3.up * height;
            Vector3 position = _camera.WorldToViewportPoint(point);
            bool isVisible = target.gameObject.activeSelf && position.z > 0 && position.z < 10 &&
                position.x > .025f && position.x < .975f && position.y > .05f && position.y < .98f &&
                Physics.Linecast(_camera.transform.position, point, FieldRig.BuildingMask,
                    QueryTriggerInteraction.Ignore) == false;
            label.gameObject.SetActive(isVisible);

            if (isVisible)
            {
                Vector2 pointOnScreen = new Vector2(position.x, position.y);
                label.anchorMin = pointOnScreen;
                label.anchorMax = pointOnScreen;
            }
        }

        private void ShowSelection()
        {
            string line = "";

            for (int i = 0; i < _actions.Length; i++)
            {
                string item = (i + 1) + "   " + _actions[i];

                if (i == (int)_motion)
                {
                    item = "<color=#F9C17C>" + item + "</color>";
                }

                line += item + "       ";
            }

            line += "ЛКМ   Стоп-кадр       ";

            switch (_nextLayout)
            {
                case StudyLayout.Sprite:
                    _caption.text = line + "C   Только 2D";
                    break;

                case StudyLayout.Model:
                    _caption.text = line + "C   Только 3D";
                    break;

                default:
                    _caption.text = line + "C   Обе рядом";
                    break;
            }
        }
    }
}
