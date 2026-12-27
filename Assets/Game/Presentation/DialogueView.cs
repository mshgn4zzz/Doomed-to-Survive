using Landing.Application;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class DialogueView
    {
        private const float Step = 82;
        private readonly RectTransform _root;
        private readonly CanvasGroup _main;
        private readonly CanvasGroup _options;
        private readonly Text _speaker;
        private readonly Text _line;
        private readonly Image[] _keys = new Image[3];
        private readonly Text[] _answers = new Text[3];
        private readonly RectTransform[] _regions = new RectTransform[3];
        private readonly Image _mark;
        private readonly Color _gold;
        private readonly Color _ice;
        private readonly Color _parchment;
        private readonly Color _quiet;
        private int _count;
        private int _over = -1;

        public DialogueView(PrintView print)
        {
            _gold = print.Ink("FFD99B");
            _ice = print.Ink("99E1CC");
            _parchment = print.Ink("F8EFE2");
            _quiet = print.Ink("C7C4BB");
            _root = print.CanvasRoot("Face to face", 14);
            _main = _root.gameObject.AddComponent<CanvasGroup>();
            Image shade = print.Shade(_root, Color.white);
            shade.material = print.Art.Caption;
            RectTransform fade = shade.rectTransform;
            fade.anchorMin = new Vector2(.5f, .5f);
            fade.anchorMax = fade.anchorMin;
            fade.localRotation = Quaternion.Euler(0, 0, 90);
            fade.anchoredPosition = new Vector2(585, 0);
            fade.sizeDelta = new Vector2(2600, 1310);
            RectTransform area = print.Place(_root, "Words", 342, 0, 694, 700);
            _speaker = print.Label(area, "", 0, 202, 656, 59, 39, print.Art.Pencil, _ice, TextAnchor.MiddleLeft);
            print.Shadow(_speaker);
            _line = print.Label(area, "", 0, 111, 654, 124, 31, print.Art.Text, Color.white, TextAnchor.UpperLeft);
            _line.lineSpacing = 1.08f;
            print.Shadow(_line, 1.4f);
            RectTransform variants = print.Place(area, "Replies", 0, -89, 724, 316);
            _options = variants.gameObject.AddComponent<CanvasGroup>();
            _mark = print.Picture(variants, "Teal", 0, Step, 740, 96);
            _mark.color = new Color(.41f, .63f, .64f, .72f);

            for (int i = 0; i < _answers.Length; i++)
            {
                RectTransform reply = print.Place(variants, "Reply " + (i + 1), 0, Step * (1 - i), 685, Step);
                _regions[i] = reply;
                _keys[i] = print.Picture(reply, "Cap", -303, 0, 42, 42);
                print.Label(reply, (i + 1).ToString(), -303, 1, 41, 39, 21, print.Art.Mono, print.Ink("171922"));
                _answers[i] = print.Label(reply, "", 22, 0, 568, 75, 24, print.Art.Text, _parchment,
                    TextAnchor.MiddleLeft);
                print.Shadow(_answers[i], 1);
            }

            Text cancel = print.Label(area, "Esc    Закончить разговор", 0, -262, 655, 53, 18, print.Art.Mono,
                _quiet, TextAnchor.MiddleLeft);
            print.Shadow(cancel);
            Hide();
        }

        public void Show(Conversation text)
        {
            _root.gameObject.SetActive(true);
            _speaker.text = "Мила";
            _speaker.color = _ice;
            _line.text = text.Line;
            _count = text.Count;
            _options.alpha = 0;

            for (int i = 0; i < _answers.Length; i++)
            {
                _regions[i].gameObject.SetActive(i < _count);

                if (i < _count)
                {
                    _answers[i].text = text.GetReply(i).Text;
                }
            }

            Highlight(-1);
        }

        public void Answer(string line)
        {
            _options.alpha = 0;
            _speaker.text = "Вы";
            _speaker.color = _gold;
            _line.text = line;
            _count = 0;
            Highlight(-1);
        }

        public void Hide()
        {
            _root.gameObject.SetActive(false);
            _main.alpha = 0;
            _options.alpha = 0;
        }

        public void Fade(float fraction)
        {
            _main.alpha = Mathf.Clamp01(fraction);
        }

        public int Hover(Vector2 pointer, float fraction)
        {
            _options.alpha = Mathf.Clamp01(fraction);
            int next = -1;

            for (int i = 0; i < _count; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(_regions[i], pointer, null))
                {
                    next = i;
                    break;
                }
            }

            if (next != _over)
            {
                Highlight(next);
            }

            return next;
        }

        public Vector2 GetCentre(int index)
        {
            return RectTransformUtility.WorldToScreenPoint(null, _regions[index].position);
        }

        private void Highlight(int index)
        {
            _over = index;
            _mark.enabled = index >= 0;

            if (index >= 0)
            {
                _mark.rectTransform.anchoredPosition = _regions[index].anchoredPosition;
            }

            for (int i = 0; i < _count; i++)
            {
                _keys[i].color = _quiet;
                _answers[i].color = _parchment;

                if (i == index)
                {
                    _keys[i].color = _gold;
                    _answers[i].color = _gold;
                }
            }
        }
    }
}
