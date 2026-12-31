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
        public Vector3 LeftElbow => Stage.TransformPoint(_left.Elbow);
        public Vector3 LeftWrist => Stage.TransformPoint(_left.Wrist);
        public InkGesture Gesture { get; private set; }

        public Vector3 Align(InkGesture gesture, Transform observer, bool isFacingShelf = false)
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
            }

            Vector3 centre = _ink.GetPaintPoint(149, 337, 0, true);
            Quaternion across = Stage.parent.rotation * Quaternion.Euler(0, 180, 0);
            if (isFacingShelf)
            {
                Vector3 line = Vector3.ProjectOnPlane(_ink.Pivot.position - observer.position, Vector3.up);
                if (line.sqrMagnitude > .0001f)
                {
                    across = Quaternion.LookRotation(line);
                }

                if (gesture is ShelfGrip shelf && shelf.IsProfile)
                {
                    Sprite sheet = _ink.Surface.sprite;
                    centre = _ink.GetPaintPoint(sheet.pivot.x, sheet.rect.height * .368f, 0, true);
                }
                else if (_ink.Current == "Back")
                {
                    centre = _ink.GetPaintPoint(137, 337, 0, true);
                }
            }

            Stage.SetPositionAndRotation(centre, across);
            _eye = Stage.InverseTransformPoint(observer.position);
            return _eye;
        }

        public void Place(float seconds)
        {
            float height = _ink.Pivot.lossyScale.y;
            if (Gesture is ShelfGrip low && low.IsGathering)
            {
                height *= 1.107f / _ink.PoseScale;
            }

            if (Gesture is ShelfGrip)
            {
                _ink.SetHandsFree(Gesture.Reach > 0 || Gesture.Support > 0, false);
            }
            else
            {
                _ink.SetHandsFree(Gesture.Reach > 0, Gesture.Support > 0);
            }

            float lift = Gesture.SleeveLift;
            if (Gesture is ShelfGrip shelf && shelf.IsProfile)
            {
                _right.Place(Gesture, shelf.Shoulder, shelf.Seam, _eye, height, seconds);
                _left.Place(Gesture, shelf.Shoulder, shelf.Seam, _eye, height, seconds);
            }
            else if (_ink.Current == "Back")
            {
                _right.Place(Gesture, Pin(33, 143), Pin(34, 190), _eye, height, seconds);
                _left.Place(Gesture, Pin(108, 142), Pin(117 + 29 * lift, 184 - 23 * lift), _eye, height, seconds);
            }
            else
            {
                _left.Place(Gesture, Pin(119, 144), Pin(123, 188), _eye, height, seconds);
                if (Gesture is MilaCraft craft && craft.IsBinding)
                {
                    craft.WindAround(_left.Wrist, _left.Elbow);
                }

                _right.Place(Gesture, Pin(43, 140), Pin(42 - 31 * lift, 186 - 21 * lift), _eye, height, seconds);
            }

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
            _ink.SetHandsFree(false, false);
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
