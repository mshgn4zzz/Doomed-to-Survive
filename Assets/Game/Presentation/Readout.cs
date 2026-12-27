using Landing.Survival;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class Readout
    {
        private readonly Text _health;
        private readonly Image _blood;
        private readonly RectTransform _effort;
        private readonly Image _breath;
        private readonly Image _spent;
        private readonly Text[] _needs = new Text[3];
        private readonly Text _ailments;
        private readonly Color _warning;
        private readonly Color _paper;
        private readonly Color _tired;
        private float _linger;

        public Readout(PrintView print, RectTransform parent)
        {
            _warning = print.Ink("FF755B");
            _paper = print.Ink("FFF1C8");
            _tired = print.Ink("FFA680");
            RectTransform anchor = print.Place(parent, "Physical state", 190, -71, 360, 132, 0, 1);
            print.Picture(anchor, "Brush", 0, 0, 357, 125);
            _health = print.Label(anchor, "", -75, 15, 83, 52, 30, print.Art.Title, _paper);
            print.Picture(anchor, "Pulse", -129, 15, 35, 34);
            _blood = MakeBar(print, anchor, "Red", 55, 15, 183, 28);
            string[] icons = { "Food", "Water", "Rest" };

            for (int i = 0; i < _needs.Length; i++)
            {
                float x = -106 + i * 99;
                print.Picture(anchor, icons[i], x - 12, -21, 29, 26).preserveAspect = true;
                _needs[i] = print.Label(anchor, "", x + 23, -21, 56, 38, 20, print.Art.Mono, _paper);
            }

            _ailments = print.Label(anchor, "", 65, -77, 410, 43, 21, print.Art.Narrow, _warning,
                TextAnchor.MiddleLeft);
            print.Shadow(_ailments);
            _effort = print.Place(parent, "Exertion", 0, -49, 171, 18);
            _spent = MakeBar(print, _effort, "Tape", 0, 0, 167, 13);
            _spent.color = print.Ink("FFD396");
            _breath = print.Picture(_effort, "Teal", 0, 0, 167, 13);
            _breath.type = Image.Type.Filled;
            _breath.fillMethod = Image.FillMethod.Horizontal;
            _effort.gameObject.SetActive(false);
        }

        public void Show(Vitals body, string ailments)
        {
            _health.text = GetNumber(body.Health);
            _health.color = GetInk(body.Health, 36);
            _blood.fillAmount = body.Health * .01f;
            _ailments.text = ailments;
            ShowNeed(0, body.Food);
            ShowNeed(1, body.Water);
            ShowNeed(2, body.Rest);
        }

        public void ShowEffort(Vitals body, float cost, float dt)
        {
            const float HoldTime = .143f;
            const float BurnSpeed = 1.77f;
            float stamina = Mathf.Clamp01(body.Stamina * .01f);
            bool isVisible = body.IsDown == false && stamina < 1;

            if (_effort.gameObject.activeSelf != isVisible)
            {
                _effort.gameObject.SetActive(isVisible);
            }

            if (isVisible == false)
            {
                _spent.fillAmount = stamina;
                _breath.fillAmount = stamina;
                _linger = 0;
                return;
            }

            if (stamina < _breath.fillAmount - .029f)
            {
                _linger = HoldTime;
            }

            _linger -= dt;
            _breath.fillAmount = stamina;
            _breath.color = Color.white;

            if (body.IsExhausted || body.Stamina < cost)
            {
                _breath.color = _tired;
            }

            if (_linger <= 0)
            {
                _spent.fillAmount = Mathf.MoveTowards(_spent.fillAmount, stamina, BurnSpeed * dt);
            }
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
