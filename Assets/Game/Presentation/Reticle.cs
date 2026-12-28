using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class Reticle
    {
        private readonly RectTransform[] _rays = new RectTransform[4];
        private readonly Vector2[] _axes = { Vector2.right, Vector2.up, Vector2.left, Vector2.down };
        private readonly CanvasGroup _cross;
        private readonly Text _hit;
        private readonly Text _result;
        private readonly Image _track;
        private readonly Image _hold;
        private readonly Color _crit;
        private readonly Color _death;

        public Reticle(PrintView print, RectTransform parent)
        {
            _crit = print.Ink("FFE495");
            _death = print.Ink("F05B41");
            RectTransform anchor = print.Place(parent, "Aim", 0, 0, 100, 100);
            _cross = anchor.gameObject.AddComponent<CanvasGroup>();

            for (int i = 0; i < _rays.Length; i++)
            {
                Text ray = print.Label(anchor, "–", 0, 0, 24, 21, 13, print.Art.Title, Color.white);
                ray.rectTransform.localRotation = Quaternion.Euler(0, 0, 90 * i);
                print.Shadow(ray, 1);
                _rays[i] = ray.rectTransform;
            }

            Text dot = print.Label(anchor, "•", 0, 0, 22, 22, 14, print.Art.Title, Color.white);
            print.Shadow(dot, 1);
            _hit = print.Label(parent, "×", 0, 0, 70, 88, 42, print.Art.Text, Color.white);
            _result = print.Label(parent, "", 114, 28, 155, 36, 20, print.Art.Title, Color.white,
                TextAnchor.MiddleLeft);
            print.Shadow(_hit);
            print.Shadow(_result);
            _track = print.Picture(parent, "Brush", 0, -116, 254, 50);
            _track.enabled = false;
            _hold = print.Picture(parent, "Tape", 0, -116, 214, 18);
            _hold.color = print.Ink("FFDC91");
            _hold.type = Image.Type.Filled;
            _hold.fillMethod = Image.FillMethod.Horizontal;
        }

        public void Show(float spread, float fade, float progress, bool isHelping)
        {
            if (progress > 0)
            {
                float anchor = .5f;
                float y = -116;

                if (isHelping)
                {
                    anchor = 1;
                    y = -214;
                    fade = 0;
                }

                _track.rectTransform.anchorMin = new Vector2(.5f, anchor);
                _track.rectTransform.anchorMax = _track.rectTransform.anchorMin;
                _track.rectTransform.anchoredPosition = new Vector2(0, y);
                _hold.rectTransform.anchorMin = _track.rectTransform.anchorMin;
                _hold.rectTransform.anchorMax = _track.rectTransform.anchorMax;
                _hold.rectTransform.anchoredPosition = _track.rectTransform.anchoredPosition;
            }

            _cross.alpha = fade;
            _track.enabled = progress > 0;
            _hold.fillAmount = progress;

            for (int i = 0; i < _rays.Length; i++)
            {
                _rays[i].anchoredPosition = _axes[i] * spread;
            }
        }

        public void Mark(int damage, float intensity, bool isWeak, bool isKill)
        {
            if (intensity <= 0)
            {
                _hit.enabled = false;
                _result.enabled = false;
                return;
            }

            _hit.enabled = true;
            _result.enabled = true;
            Color ink = Color.white;
            string label = damage.ToString();

            if (isWeak)
            {
                ink = _crit;
                label = "КРИТ  " + label;
            }

            if (isKill)
            {
                ink = _death;
                label = "−  " + label;
            }

            ink.a = Mathf.Clamp01(intensity * 1.7f);
            _hit.color = ink;
            _hit.rectTransform.localScale = Vector3.one * (.81f + .41f * intensity);
            _result.color = ink;
            _result.text = label;
            _result.rectTransform.anchoredPosition = new Vector2(114, 45 - 22 * intensity);
        }
    }
}
