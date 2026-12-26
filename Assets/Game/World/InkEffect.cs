using UnityEngine;

namespace Landing.World
{
    public class InkEffect
    {
        private readonly SpriteRenderer _paint;
        private readonly Transform _camera;
        private float _time;
        private float _life;
        private float _scale;
        private bool _isFixed;
        private Vector3 _drift;
        private float _rotation;
        private Transform _anchor;
        private bool _isAnchored;
        private Vector3 _localPosition;
        private Quaternion _localRotation;

        public InkEffect(Transform root, Transform camera)
        {
            _camera = camera;
            _paint = new GameObject("Impression").AddComponent<SpriteRenderer>();
            _paint.transform.SetParent(root, false);
            _paint.enabled = false;
        }

        public void Show(Sprite sprite, Vector3 position, float size, float life, Vector3 motion,
            Vector3 normal = default, Transform anchor = null)
        {
            _paint.enabled = true;
            _paint.sprite = sprite;
            _paint.transform.position = position;
            _time = 0;
            _life = life;
            _scale = size;
            _drift = motion;
            _isFixed = normal.sqrMagnitude > .5f;
            _rotation = Random.Range(0, 360f);

            if (_isFixed)
            {
                _paint.transform.rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0, 0, _rotation);
            }

            _anchor = anchor;
            _isAnchored = anchor != null;

            if (_isAnchored)
            {
                _localPosition = anchor.InverseTransformPoint(position);
                _localRotation = Quaternion.Inverse(anchor.rotation) * _paint.transform.rotation;
            }

            Advance(0);
        }

        public void Advance(float dt)
        {
            if (_paint.enabled == false)
            {
                return;
            }

            _time += dt;

            if (_time >= _life || _isAnchored && (_anchor == null || _anchor.gameObject.activeInHierarchy == false))
            {
                _paint.enabled = false;
                _anchor = null;
                _isAnchored = false;
                return;
            }

            if (_isAnchored)
            {
                Vector3 position = _anchor.TransformPoint(_localPosition);
                _paint.transform.SetPositionAndRotation(position, _anchor.rotation * _localRotation);
            }

            float t = _time / _life;
            float size = _scale;
            float opacity = Mathf.Clamp01((1 - t) * 5);

            if (_isFixed == false)
            {
                size *= .62f + .78f * Mathf.Sqrt(t);
                opacity = Mathf.Clamp01((1 - t) * 1.55f);
                _paint.transform.position += _drift * dt;
                _paint.transform.rotation = _camera.rotation * Quaternion.Euler(0, 0, _rotation + 25 * t);
            }

            _paint.transform.localScale = Vector3.one * size;
            _paint.color = new Color(1, 1, 1, opacity);
        }
    }
}
