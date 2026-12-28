using UnityEngine;

namespace Landing.World
{
    public class HandProjection
    {
        private readonly Camera _scene;

        public HandProjection(Camera scene, Camera lens)
        {
            _scene = scene;
            Lens = lens;
        }

        public Camera Lens { get; }

        public Vector3 GetViewport(Vector3 world)
        {
            Vector3 view = _scene.WorldToViewportPoint(world);
            view.x = .5f + (view.x - .5f) * _scene.aspect / Lens.aspect;
            return view;
        }

        public float GetDepth(float distance)
        {
            return distance * Mathf.Tan(_scene.fieldOfView * Mathf.Deg2Rad * .5f) /
                Mathf.Tan(Lens.fieldOfView * Mathf.Deg2Rad * .5f);
        }

        public Vector3 GetWorldPoint(Vector3 hand)
        {
            Vector3 point = Lens.WorldToViewportPoint(hand);
            point.x = .5f + (point.x - .5f) * Lens.aspect / _scene.aspect;
            return _scene.ViewportToWorldPoint(point);
        }
    }
}
