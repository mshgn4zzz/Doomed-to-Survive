using Landing.World;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class WeaponPanel
    {
        private readonly RectTransform _root;
        private readonly RectTransform _surface;

        public WeaponPanel(PrintView print, PaperHands hands, PlayerSight sight, PlayerMotor motor)
        {
            _root = print.CanvasRoot("Arms • paper pass", 2);
            _surface = print.Place(_root, "Cel", 0, 0, 1600, 900, .5f, 0);
            _surface.anchorMax = new Vector2(.5f, 1);
            _surface.sizeDelta = new Vector2(1600, 0);
            var sizing = _surface.gameObject.AddComponent<AspectRatioFitter>();
            sizing.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            sizing.aspectRatio = 16f / 9;
            var image = _surface.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = hands.Frame;
            Supplies = new UseView(print, _root, _surface, sight, motor);
        }

        public UseView Supplies { get; }

        public void SetVisible(bool isVisible)
        {
            _root.gameObject.SetActive(isVisible);
        }
    }
}
