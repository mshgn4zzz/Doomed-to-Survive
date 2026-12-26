using UnityEngine;

namespace Landing.World
{
    public class WebBolt
    {
        private readonly SpriteRenderer _paint;
        private readonly Vector3 _direction;
        private readonly Transform _camera;
        private float _time;

        public WebBolt(ArtLibrary art, Vector3 start, Vector3 goal, Transform camera)
        {
            _paint = new GameObject("Spindle").AddComponent<SpriteRenderer>();
            _paint.sprite = art.Get("Web");
            _paint.transform.localScale = Vector3.one * .618f;
            _paint.transform.position = start;
            _direction = (goal - start).normalized;
            _camera = camera;
        }

        public Vector3 Position => _paint.transform.position;
        public bool IsExpired { get; private set; }

        public bool TryLand(float dt, out RaycastHit contact)
        {
            _time += dt;
            float length = dt * 10.1f;

            if (Physics.SphereCast(Position, .194f, _direction, out contact, length, FieldRig.HostileMask,
                QueryTriggerInteraction.Collide))
            {
                IsExpired = true;
                return true;
            }

            _paint.transform.position += _direction * length;
            _paint.transform.rotation = _camera.rotation * Quaternion.Euler(0, 0, _time * 305);
            IsExpired = _time > 3.75f;
            return false;
        }

        public void Remove()
        {
            Object.Destroy(_paint.gameObject);
        }
    }
}
