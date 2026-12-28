using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class FieldView
    {
        private const float LogPosition = -169;
        private const float DirectionRow = 40;
        private readonly RectTransform _root;
        private readonly Image _tint;
        private readonly CanvasGroup _active;
        private readonly RectTransform _speech;
        private readonly RectTransform _notice;
        private readonly RectTransform _prompt;
        private readonly RectTransform _request;
        private readonly RectTransform _down;
        private readonly CanvasGroup _warning;
        private readonly Text _speechText;
        private readonly Text _noticeText;
        private readonly Text _promptText;
        private readonly Text _rescue;
        private readonly Image _help;
        private readonly Color _night;
        private readonly Color _hurt;

        public FieldView(PrintView print, Wayfinding signage)
        {
            _root = print.CanvasRoot("No. 9 • field instruments", 3);
            _night = print.Ink("08191E");
            _hurt = print.Ink("851400");
            _tint = print.Shade(_root, Color.clear);
            RectTransform play = print.Place(_root, "Live", 0, 0, 1, 1);
            print.Fill(play);
            _active = play.gameObject.AddComponent<CanvasGroup>();
            State = new Readout(print, play);
            Compass = new CompassView(print, play);
            Hints = new HintColumn(print, play);
            Gear = new ArsenalView(print, play);
            Reticle = new Reticle(print, play);
            Color cream = print.Ink("FFF2D3");

            _speech = print.Place(play, "Mila says", 0, 94, 797, 108, .5f, 0);
            print.Picture(_speech, "Brush", 0, 0, 807, 112);
            print.Picture(_speech, "Teal", -273, 43, 149, 53);
            print.Label(_speech, "МИЛА", -273, 43, 140, 50, 23, print.Art.Title, cream);
            _speechText = print.Label(_speech, "", 0, 0, 707, 88, 24, print.Art.Text, cream);

            _notice = print.Place(play, "Log", 0, LogPosition, 681, 99, .5f, 1);
            print.Picture(_notice, "Brush", 0, 0, 654, 93);
            _noticeText = print.Label(_notice, "", 0, 0, 555, 77, 22, print.Art.Text, cream);

            _prompt = print.Place(play, "Inspect", 0, -110, 498, 77);
            print.Picture(_prompt, "Brush", 20, 0, 498, 80);
            print.Picture(_prompt, "Cap", -178, 0, 47, 47);
            print.Label(_prompt, "F", -178, 2, 43, 43, 21, print.Art.Title, print.Ink("231E1C"));
            _promptText = print.Label(_prompt, "", 43, 0, 366, 63, 23, print.Art.Text, cream);

            _request = print.Place(_prompt, "Ask Mila", 4, -59, 356, 70);
            print.Picture(_request, "Teal", 2, 0, 333, 68);
            print.Picture(_request, "Cap", -111, 1, 38, 38);
            print.Label(_request, "G", -111, 3, 37, 37, 19, print.Art.Title, print.Ink("231E1C"));
            print.Label(_request, "Попросить Милу", 23, 1, 213, 55, 22, print.Art.Text, cream);

            _down = print.Place(_root, "Blackout", 0, 25, 906, 223);
            RectTransform sign = print.Place(_down, "Fainting", 0, 40, 709, 137);
            _warning = sign.gameObject.AddComponent<CanvasGroup>();
            print.Picture(sign, "Red", 0, 0, 709, 137);
            print.Label(sign, "ТЫ ТЕРЯЕШЬ СОЗНАНИЕ", 0, 5, 621, 80, 38, print.Art.Title, cream);
            print.Picture(_down, "Brush", 0, -55, 820, 132);
            _rescue = print.Label(_down, "", 0, -51, 710, 84, 23, print.Art.Text, cream);
            _help = print.Picture(_down, "Tape", 0, -99, 465, 15);
            _help.type = Image.Type.Filled;
            _help.fillMethod = Image.FillMethod.Horizontal;
            _speech.gameObject.SetActive(false);
            _notice.gameObject.SetActive(false);
            _down.gameObject.SetActive(false);
            _prompt.gameObject.SetActive(false);
            signage.Hang();
        }

        public Readout State { get; }
        public CompassView Compass { get; }
        public HintColumn Hints { get; }
        public ArsenalView Gear { get; }
        public Reticle Reticle { get; }

        public void SetVisible(bool isVisible)
        {
            if (_root.gameObject.activeSelf != isVisible)
            {
                _root.gameObject.SetActive(isVisible);
            }
        }

        public void Notify(string message, string speech, string prompt, bool isRequestAvailable,
            bool isWatching = false)
        {
            if (_request.gameObject.activeSelf != isRequestAvailable)
            {
                _request.gameObject.SetActive(isRequestAvailable);
            }

            float y = LogPosition;

            if (Compass.IsDestinationActive)
            {
                y -= DirectionRow;
            }

            float promptHeight = -110;
            if (isWatching)
            {
                promptHeight = 178;
            }

            _prompt.anchoredPosition = new Vector2(0, promptHeight);
            _notice.anchoredPosition = new Vector2(0, y);
            ShowLine(_notice, _noticeText, message);
            ShowLine(_speech, _speechText, speech);
            ShowLine(_prompt, _promptText, prompt);
        }

        public void Expose(float shock, float exhaustion, bool isDown, string label, float help)
        {
            Color color = _hurt;
            color.a = Mathf.Min(.39f, shock * .65f);

            if (exhaustion > 0)
            {
                color = _night;
                color.a = Mathf.Clamp01(1.37f - Mathf.Abs(exhaustion - .89f) * 1.72f);
            }

            if (isDown)
            {
                color = _night;
                float lift = Mathf.SmoothStep(0, 1, help / .205f);
                float rise = Mathf.SmoothStep(0, 1, help);
                _warning.alpha = 1 - lift;
                _down.anchorMin = new Vector2(.5f, .5f * (1 - lift));
                _down.anchorMax = _down.anchorMin;
                _down.anchoredPosition = new Vector2(0, Mathf.Lerp(25, 137, lift));
                color.a = .69f - .271f * lift - .31f * rise;
                _active.alpha = .19f - .19f * lift;
                _rescue.text = label;
                _help.fillAmount = Mathf.Clamp01(help);
            }
            else
            {
                _active.alpha = 1 - Mathf.Clamp01(exhaustion * 1.5f);
            }

            if (_down.gameObject.activeSelf != isDown)
            {
                _down.gameObject.SetActive(isDown);
            }

            _tint.color = color;
        }

        private void ShowLine(RectTransform container, Text label, string line)
        {
            bool isVisible = string.IsNullOrEmpty(line) == false;

            if (container.gameObject.activeSelf != isVisible)
            {
                container.gameObject.SetActive(isVisible);
            }

            if (isVisible)
            {
                label.text = line;
            }
        }
    }
}
