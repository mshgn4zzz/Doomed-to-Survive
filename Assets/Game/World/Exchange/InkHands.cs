using System;
using UnityEngine;

namespace Landing.World
{
    public class InkHands : IDisposable
    {
        private readonly PaperActor _ink;
        private readonly Material _shade;
        private GesturePage _page;
        private InkLimb _right;
        private InkLimb _left;
        private Vector3 _eye;

        public InkHands(PropLibrary props, Transform frame, PaperActor ink)
        {
            _ink = ink;
            _shade = props.Passing;
            Stage = new GameObject("Mila • present").transform;
            Stage.SetParent(frame, false);
            Stage.gameObject.SetActive(false);
        }

        public Transform Stage { get; }
        public InkGesture Gesture { get; private set; }

        public Vector3 Align(InkGesture gesture, Transform observer)
        {
            if (_page == null)
            {
                _page = new GesturePage(_ink.Surface.sharedMaterial);
                _right = new InkLimb(_page, Stage, _ink.Surface, -1);
                _left = new InkLimb(_page, Stage, _ink.Surface, 1);
            }

            if (Gesture != gesture)
            {
                Hide();
                Gesture = gesture;
                Stage.gameObject.SetActive(true);
                _ink.SetHandsFree(true);
            }

            Vector3 centre = _ink.GetPaintPoint(149, 337, 0, true);
            Quaternion across = Stage.parent.rotation * Quaternion.Euler(0, 180, 0);
            Stage.SetPositionAndRotation(centre, across);
            _eye = Stage.InverseTransformPoint(observer.position);
            return _eye;
        }

        public void Place(float seconds)
        {
            float height = _ink.Pivot.lossyScale.y;
            _right.Place(Gesture, Pin(43, 140), Pin(42, 186), _eye, height, seconds);
            _left.Place(Gesture, Pin(119, 144), Pin(123, 188), _eye, height, seconds);
            _shade.SetTexture("_MilaPrint", _page.Canvas.texture);
            _shade.SetMatrix("_ShadeRight", _right.GetContactShade());
            _shade.SetMatrix("_ShadeLeft", _left.GetContactShade());
        }

        public void Hide()
        {
            if (Gesture == null)
            {
                return;
            }

            Stage.gameObject.SetActive(false);
            Gesture = null;
            if (_shade != null)
            {
                _shade.SetMatrix("_ShadeRight", Matrix4x4.zero);
                _shade.SetMatrix("_ShadeLeft", Matrix4x4.zero);
            }

            _right.Release();
            _left.Release();
            _ink.SetHandsFree(false);
        }

        public void Dispose()
        {
            if (Stage != null)
            {
                Hide();
            }

            _page?.Dispose();
            _page = null;
        }

        private Vector3 Pin(float x, float y)
        {
            float ratio = _ink.Surface.sprite.rect.height / 500;
            Vector3 point = _ink.GetPaintPoint(x * ratio, y * ratio, .013f, true);
            return Stage.InverseTransformPoint(point);
        }
    }
}
