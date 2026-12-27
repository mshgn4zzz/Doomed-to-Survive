using System;
using DG.Tweening;
using Landing.Survival;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class FieldBook : IDisposable
    {
        private readonly Stationery _pen;
        private readonly RectTransform _root;
        private readonly RectTransform _ledger;
        private readonly Text _report;
        private readonly RectTransform[] _pages = new RectTransform[5];
        private readonly MenuTap[] _tabs = new MenuTap[5];
        private Tween _turn;
        private float _size;
        private float _spread;

        public FieldBook(Stationery pen, Workshop workshop)
        {
            _pen = pen;
            var events = new GameObject("Notebook • pointer", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<EventSystem>().sendNavigationEvents = false;
            PrintView print = pen.Print;
            _root = print.CanvasRoot("Field journal", 20, true);
            print.Shade(_root, new Color(.032f, .046f, .067f, .82f));
            _ledger = print.Place(_root, "Binding", 0, 0, 1410, 892);
            RectTransform lining = print.Place(_ledger, "Page lining", 0, -20, 1188, 704);
            print.Shade(lining, print.Ink("FFE8C5"));
            print.Picture(_ledger, "Notebook", 0, -49, 1343, 848);
            string[] labels = { "Tab   Вещмешок", "C   Мила", "K   Арсенал", "F1   Полигон", "Esc   Пауза" };

            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i] = print.Place(_ledger, labels[i], 0, 0, 1300, 738);
                _tabs[i] = pen.Command(_ledger, BookAction.Page, i + 1, labels[i], -444 + i * 208, 381, 214,
                    73, "Brush", 19);
            }

            Pack = new PackView(pen, _pages[0], workshop);
            Partner = new PartnerView(pen, _pages[1]);
            Armory = new ArmoryView(pen, _pages[2]);
            Exercises = new ExerciseView(pen, _pages[3]);
            Pause = new PauseView(pen, _pages[4]);
            pen.Command(_ledger, BookAction.Close, 0, "×", 558, 382, 64, 59, "Cap", 32);
            Image foot = print.Picture(_ledger, "Brush", 0, -394, 908, 81);
            _report = print.Label(foot.transform, "", 0, 0, 812, 68, 20, pen.Art.Text, pen.White);
            _root.gameObject.SetActive(false);
            Canvas.willRenderCanvases += Fit;
        }

        public PackView Pack { get; }
        public PartnerView Partner { get; }
        public ExerciseView Exercises { get; }
        public ArmoryView Armory { get; }
        public PauseView Pause { get; }

        public void Show(BookPage page)
        {
            if (page == BookPage.Closed)
            {
                _turn?.Kill();
                _root.gameObject.SetActive(false);
                return;
            }

            bool isFirst = _root.gameObject.activeSelf == false;
            _root.gameObject.SetActive(true);

            for (int i = 0; i < _pages.Length; i++)
            {
                bool isCurrent = i == (int)page - 1;
                _pages[i].gameObject.SetActive(isCurrent);
                string key = "Brush";

                if (isCurrent)
                {
                    key = "Red";
                }

                _tabs[i].SetStyle(_pen.Art.Get(key));
            }

            _turn?.Kill();
            _spread = .984f;

            if (isFirst)
            {
                _spread = .884f;
            }

            _size = 0;
            Fit();
            _turn = DOTween.To(ReadSpread, Apply, 1, .17f).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        public void Write(string report)
        {
            _report.text = report;
        }

        public void Dispose()
        {
            Canvas.willRenderCanvases -= Fit;
            _turn?.Kill();
        }

        private void Fit()
        {
            if (_root == null || _root.gameObject.activeSelf == false)
            {
                return;
            }

            float size = Mathf.Min(_root.rect.width / 1372f, _root.rect.height / 887f);

            if (Mathf.Approximately(size, _size) == false)
            {
                _size = size;
                Apply(_spread);
            }
        }

        private float ReadSpread()
        {
            return _spread;
        }

        private void Apply(float size)
        {
            _spread = size;
            _ledger.localScale = Vector3.one * _size * size;
        }
    }
}
