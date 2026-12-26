using System;
using Landing.Application;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class ChartView : IDisposable
    {
        private const float Width = 1240;
        private const float Height = 798;
        private readonly RectTransform _root;
        private readonly Canvas _canvas;
        private readonly RectTransform _carrier;
        private readonly RectTransform _left;
        private readonly RectTransform _right;
        private readonly FoldingPaper _paper;
        private readonly FoldingPaper _shade;
        private readonly Material _surface;
        private readonly Material _under;
        private readonly CanvasGroup _writing;
        private readonly CanvasGroup _keys;
        private readonly ChartInk _plan;
        private readonly ChartLabels _labels;
        private float _clock;

        public ChartView(PrintView print)
        {
            Texture2D texture = Resources.Load<Texture2D>("Paper/FieldPaper");
            Shader shader = Resources.Load<Shader>("Paper/Survey");

            if (shader == null || texture == null)
            {
                throw new MissingReferenceException("The folding paper needs its print shader and texture.");
            }

            _surface = new Material(shader);
            _under = new Material(shader);
            _under.SetFloat("_Shadow", 1);
            _plan = new ChartInk(_surface);
            _root = print.CanvasRoot("Measured floor plans", 4);
            _canvas = _root.GetComponent<Canvas>();
            print.Shade(_root, new Color(.06f, .046f, .043f, .19f));
            _carrier = print.Place(_root, "Grip", 0, 0, Width, Height);
            _carrier.anchorMin = new Vector2(.5f, 0);
            _carrier.anchorMax = new Vector2(.5f, .5f);
            _carrier.sizeDelta = new Vector2(Width, Height - 450);
            _shade = print.Place(_carrier, "Contact", -4, -12, Width + 9, Height + 7)
                .gameObject.AddComponent<FoldingPaper>();
            _paper = print.Place(_carrier, "Folded sheet", 0, 0, Width, Height).gameObject.AddComponent<FoldingPaper>();
            _shade.SetPaper(texture, _under);
            _paper.SetPaper(texture, _surface);
            RectTransform notes = print.Place(_carrier, "Pencil", 0, 0, Width, Height);
            _writing = notes.gameObject.AddComponent<CanvasGroup>();
            _labels = new ChartLabels(print, notes);
            _left = print.Picture(_carrier, "GripLeft", -588, -309, 416, 555).rectTransform;
            _right = print.Picture(_carrier, "GripRight", 588, -307, 427, 569).rectTransform;
            _left.anchorMin = new Vector2(.5f, 0);
            _right.anchorMin = _left.anchorMin;
            _left.pivot = new Vector2(.5f, 1);
            _right.pivot = _left.pivot;
            _left.sizeDelta = new Vector2(416, 156);
            _right.sizeDelta = new Vector2(427, 170);
            RectTransform hints = print.Place(_root, "Fold controls", 0, -169, 1167, 77, .5f, .25f);
            _keys = hints.gameObject.AddComponent<CanvasGroup>();
            print.Picture(hints, "Brush", 0, 0, 1096, 79);
            const string Caption = "КОЛЕСО   масштаб      ЛКМ   сдвиг      ПРОБЕЛ   весь лист      М   свернуть";
            Text guide = print.Label(hints, Caption,
                0, 1, 983, 48, 20, print.Art.Mono, print.Ink("F8E8C6"));
            print.Shadow(guide);
            _root.gameObject.SetActive(false);
        }

        public float Density => _canvas.scaleFactor;

        public void Display(ChartPage page, ChartBook book, Vector2 centre, float scale, Vector3 position,
            float angle)
        {
            _plan.Draw(page, centre, scale, page == book.Current, position, angle);
            _labels.Show(page, book, scale, centre);
        }

        public void Animate(float progress, float dt, float movement, float turn, bool isShowingHints)
        {
            if (_root.gameObject.activeSelf == false)
            {
                _root.gameObject.SetActive(true);
                _clock = 0;
            }

            _clock += dt;
            float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .61f, progress));
            float finish = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.78f, .97f, progress));
            float sway = Mathf.Sin(_clock * 2.26f) * 2.48f;
            float stride = Mathf.Sin(_clock * 7.24f) * movement;
            float settle = Mathf.Sin(progress * Mathf.PI);
            float x = 26 * settle + sway + stride * 3;
            float y = Mathf.Lerp(-1016, 24, rise) + sway + stride * 5 + 13.7f * settle;
            float roll = -1.05f + sway * .108f + stride * .54f + (1 - rise) * 8.6f - 3.6f * settle;
            _carrier.anchoredPosition = new Vector2(x, y + 225);
            _carrier.localRotation = Quaternion.Euler(0, 0, roll - Mathf.Clamp(turn * .05f, -1.4f, 1.4f));
            _shade.Spread(progress);
            _paper.Spread(progress);
            _surface.SetFloat("_Draw", Mathf.SmoothStep(.81f, 1, rise));
            _writing.alpha = finish;
            _keys.alpha = 0;

            if (isShowingHints)
            {
                _keys.alpha = finish;
            }

            _left.anchoredPosition = new Vector2(-_paper.LeftGrip + 37, -36 - 18 * settle);
            _right.anchoredPosition = new Vector2(_paper.RightGrip - 44, -16 + 9 * settle);
            _left.localRotation = Quaternion.Euler(0, 0, -3.1f - 12 * (1 - progress));
            _right.localRotation = Quaternion.Euler(0, 0, 3.4f + 14 * (1 - progress));
        }

        public void Lower()
        {
            _root.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            _plan.Dispose();
            UnityEngine.Object.Destroy(_surface);
            UnityEngine.Object.Destroy(_under);

            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root.gameObject);
            }
        }
    }
}
