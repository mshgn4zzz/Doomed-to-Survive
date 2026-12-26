using System;
using UnityEngine;
using UnityEngine.UI;
using Landing.World;

namespace Landing.Presentation
{
    public class PrintView
    {
        private readonly ArtLibrary _art;

        public PrintView(ArtLibrary art)
        {
            _art = art;
        }

        public ArtLibrary Art => _art;

        public RectTransform CanvasRoot(string name, int order, bool isInteractive = false)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            if (isInteractive)
            {
                root.AddComponent<GraphicRaycaster>();
            }

            return root.GetComponent<RectTransform>();
        }

        public RectTransform Place(Transform parent, string name, float x, float y, float width, float height,
            float anchorX = .5f, float anchorY = .5f)
        {
            var element = new GameObject(name, typeof(RectTransform));
            var rect = element.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(anchorX, anchorY);
            rect.anchorMax = rect.anchorMin;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        public void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public Image Picture(Transform parent, string key, float x, float y, float width, float height,
            float anchorX = .5f, float anchorY = .5f)
        {
            RectTransform rect = Place(parent, key, x, y, width, height, anchorX, anchorY);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = _art.Get(key);
            image.raycastTarget = false;
            return image;
        }

        public Image Shade(Transform parent, Color color)
        {
            RectTransform rect = Place(parent, "Exposure", 0, 0, 1, 1);
            Fill(rect);
            var shade = rect.gameObject.AddComponent<Image>();
            shade.raycastTarget = false;
            shade.color = color;
            return shade;
        }

        public Text Label(Transform parent, string caption, float x, float y, float width, float height, int size,
            Font font, Color ink, TextAnchor align = TextAnchor.MiddleCenter)
        {
            RectTransform rect = Place(parent, "Type", x, y, width, height);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.color = ink;
            label.fontSize = size;
            label.alignment = align;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.supportRichText = true;
            label.text = caption;
            return label;
        }

        public void Shadow(Text label, float size = 1.5f)
        {
            Shadow shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.028f, .05f, .067f, .93f);
            shadow.effectDistance = new Vector2(size, -size);
        }

        public Color Ink(string value)
        {
            if (ColorUtility.TryParseHtmlString("#" + value, out Color color) == false)
            {
                throw new ArgumentException("Invalid ink color.");
            }

            return color;
        }
    }
}
