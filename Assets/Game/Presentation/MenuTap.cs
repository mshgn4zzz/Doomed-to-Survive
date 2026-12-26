using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class MenuTap : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private RectTransform _rect;
        private Image _stroke;
        private Text _label;
        private Color _rest;
        private Color _hover;
        private bool _isOver;

        public event Action<MenuTap> Clicked;

        public BookAction Request { get; private set; }
        public int Index { get; private set; }
        public RectTransform Anchor => _rect;

        private void OnDisable()
        {
            if (_isOver)
            {
                Unfocus();
            }
        }

        private void OnDestroy()
        {
            Clicked = null;
        }

        public void Bind(Image surface, Text label, BookAction request, int index, float opacity)
        {
            _label = label;
            _rect = surface.rectTransform;
            _stroke = surface;
            _stroke.raycastTarget = true;
            Request = request;
            Index = index;
            _hover = Color.white;
            SetIntensity(opacity);
        }

        public void SetIntensity(float opacity)
        {
            _rest = Color.white;
            _rest.a = Mathf.Clamp01(opacity);
            _hover.a = Mathf.Clamp(opacity + .28f, .22f, 1);

            if (_isOver == false)
            {
                _stroke.color = _rest;
            }
        }

        public void SetCaption(string caption)
        {
            if (_label != null)
            {
                _label.text = caption;
            }
        }

        public void SetStyle(Sprite background)
        {
            _stroke.sprite = background;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isOver = true;
            _stroke.color = _hover;
            _rect.localScale = Vector3.one * 1.038f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Unfocus();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                Clicked?.Invoke(this);
            }
        }

        private void Unfocus()
        {
            _isOver = false;
            _stroke.color = _rest;
            _rect.localScale = Vector3.one;
        }
    }
}
