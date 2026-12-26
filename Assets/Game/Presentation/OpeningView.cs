using DG.Tweening;
using Landing.World;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class OpeningView
    {
        private readonly PrintView _print;
        private readonly ArtLibrary _art;
        private readonly RectTransform _root;
        private readonly RectTransform _desktop;
        private readonly Text _count;
        private readonly Text _status;
        private readonly Text _speaker;
        private readonly Text _line;
        private readonly Text _choices;
        private readonly Text _tip;
        private readonly Image _fade;
        private readonly CanvasGroup _dialogue;
        private Tween _typeTween;

        public OpeningView(PrintView print)
        {
            _print = print;
            _art = print.Art;
            _root = print.CanvasRoot("Opening • captions", 60);
            _desktop = print.Picture(_root, "Desk", 0, 0, 1600, 900).rectTransform;
            SetDeskScale();
            Color sea = print.Ink("8CDEC8");
            Color grey = print.Ink("B1BFD6");
            print.Label(_desktop, "РАБОТА    /    МОИ ОТКЛИКИ", -123, 212, 420, 40, 16, _art.Mono, grey,
                TextAnchor.MiddleLeft);
            _count = print.Label(_desktop, "99", 273, 202, 105, 78, 54, _art.Mono, sea, TextAnchor.MiddleRight);
            print.Label(_desktop, "Младший программист", -24, 127, 620, 62, 33, _art.Text, Color.white,
                TextAnchor.MiddleLeft);
            print.Label(_desktop, "Без опыта     /     Полная занятость     /     Удалённо", -16, 86, 635, 40, 18,
                _art.Text, grey, TextAnchor.MiddleLeft);
            _status = print.Label(_desktop, "Отправить резюме    [ Пробел ]", -22, 16, 624, 52, 23, _art.Text,
                sea, TextAnchor.MiddleLeft);
            print.Label(_desktop, "Вчера    /    Отказ   ·   Отдел разработки автоматизирован", -11, -56,
                646, 37, 17, _art.Text, grey, TextAnchor.MiddleLeft);

            RectTransform group = print.Place(_root, "Conversation", 0, 106, 1050, 198, .5f, 0);
            _dialogue = group.gameObject.AddComponent<CanvasGroup>();
            _dialogue.alpha = 0;
            _speaker = Caption(group, 55, 18, sea, _art.Mono);
            _line = Caption(group, 12, 30, Color.white, _art.Text);
            _choices = Caption(group, -44, 21, print.Ink("FFE3AA"), _art.Text);
            _tip = print.Label(_root, "ПРОПУСТИТЬ    F10", 0, 0, 412, 42, 15, _art.Mono, Color.white);
            _tip.rectTransform.anchorMin = new Vector2(1, 1);
            _tip.rectTransform.anchorMax = new Vector2(1, 1);
            _tip.rectTransform.anchoredPosition = new Vector2(-204, -37);
            print.Shadow(_tip);
            _fade = print.Shade(_root, Color.black);
        }

        public void SetDeskScale()
        {
            float aspect = (float)Screen.width / Mathf.Max(Screen.height, 1);
            float scale = Mathf.Max(aspect / 1.7778f, 1);
            float height = Mathf.Max(_root.rect.height, 900);
            _desktop.localScale = Vector3.one * Mathf.Max(1, scale * height / 900);
        }

        public void Apply()
        {
            _count.text = "100";
            _status.text = "Резюме отправлено";
            _status.color = _print.Ink("97E1B2");
            _count.transform.DOPunchScale(Vector3.one * .18f, .4f, 4, .45f).SetLink(_root.gameObject);
        }

        public void ShowBalcony()
        {
            _desktop.gameObject.SetActive(false);
            _tip.text = "ДАЛЬШЕ    ПРОБЕЛ      /      F10";
        }

        public void Say(string speaker, string line, string options = "")
        {
            _typeTween?.Kill();
            _speaker.text = speaker;
            _line.text = line;
            _choices.text = options;
            _dialogue.alpha = 0;
            _typeTween = DOTween.To(ReadAlpha, SetAlpha, 1, .2f).SetEase(Ease.OutSine).SetLink(_root.gameObject);
        }

        public void HideLine()
        {
            _typeTween?.Kill();
            _dialogue.alpha = 0;
        }

        public void Fade(float opacity)
        {
            _fade.color = new Color(.015f, .024f, .041f, Mathf.Clamp01(opacity));
        }

        private float ReadAlpha()
        {
            return _dialogue.alpha;
        }

        private void SetAlpha(float alpha)
        {
            _dialogue.alpha = alpha;
        }

        private Text Caption(Transform parent, float y, int size, Color ink, Font font)
        {
            Text label = _print.Label(parent, "", 0, y, 1000, 72, size, font, ink);
            _print.Shadow(label, 2);
            return label;
        }
    }
}
