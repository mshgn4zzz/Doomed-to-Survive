using Landing.Survival;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class Readout
    {
        private readonly Text _health;
        private readonly Image _blood;
        private readonly Image _breath;
        private readonly Image _stamina;
        private readonly Text _energy;
        private readonly Text[] _needs = new Text[3];
        private readonly Text _ailments;
        private readonly Color _warning;
        private readonly Color _paper;

        public Readout(PrintView print, RectTransform parent)
        {
            _warning = print.Ink("FF755B");
            _paper = print.Ink("FFF1C8");
            RectTransform anchor = print.Place(parent, "Physical state", 190, 99, 360, 178, 0, 0);
            print.Picture(anchor, "Brush", 0, -13, 357, 151);
            _health = print.Label(anchor, "", -75, 22, 83, 52, 30, print.Art.Title, _paper);
            print.Picture(anchor, "Pulse", -129, 22, 35, 34);
            _blood = MakeBar(print, anchor, "Red", 55, 22, 183, 28);
            _stamina = print.Picture(anchor, "Stamina", -129, -17, 26, 34);
            _energy = print.Label(anchor, "", -75, -15, 75, 38, 22, print.Art.Mono, _paper);
            _breath = MakeBar(print, anchor, "Teal", 55, -17, 183, 24);
            string[] icons = { "Food", "Water", "Rest" };

            for (int i = 0; i < _needs.Length; i++)
            {
                float x = -106 + i * 99;
                print.Picture(anchor, icons[i], x - 12, -55, 29, 26).preserveAspect = true;
                _needs[i] = print.Label(anchor, "", x + 23, -55, 56, 38, 20, print.Art.Mono, _paper);
            }

            _ailments = print.Label(anchor, "", 65, 78, 410, 43, 21, print.Art.Narrow, _warning,
                TextAnchor.MiddleLeft);
            print.Shadow(_ailments);
        }

        public void Show(Vitals body, string ailments)
        {
            _health.text = GetNumber(body.Health);
            _energy.text = GetNumber(body.Stamina);
            _health.color = GetInk(body.Health, 36);
            _stamina.color = GetInk(body.Stamina, 23);
            _blood.fillAmount = body.Health * .01f;
            _breath.fillAmount = body.Stamina * .01f;
            _ailments.text = ailments;
            ShowNeed(0, body.Food);
            ShowNeed(1, body.Water);
            ShowNeed(2, body.Rest);
        }

        private Color GetInk(float amount, float threshold)
        {
            if (amount <= threshold)
            {
                return _warning;
            }

            return _paper;
        }

        private void ShowNeed(int index, float amount)
        {
            _needs[index].text = GetNumber(amount);
            _needs[index].color = GetInk(amount, 31);
        }

        private string GetNumber(float value)
        {
            return Mathf.CeilToInt(value).ToString();
        }

        private Image MakeBar(PrintView print, RectTransform parent, string key, float x, float y, float w, float h)
        {
            Image frame = print.Picture(parent, "Tape", x, y, w, h);
            frame.color = new Color(.6f, .68f, .69f, .47f);
            Image bar = print.Picture(parent, key, x, y, w, h);
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Horizontal;
            return bar;
        }
    }
}
