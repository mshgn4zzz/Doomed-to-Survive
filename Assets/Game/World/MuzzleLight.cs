using UnityEngine;

namespace Landing.World
{
    public class MuzzleLight
    {
        private const float Duration = .067f;
        private const float Intensity = 12.5f;
        private readonly Light _source;
        private MilaFirearm _weapon;
        private float _elapsed = Duration;

        public MuzzleLight(Transform root, string name)
        {
            _source = new GameObject(name).AddComponent<Light>();
            _source.transform.SetParent(root, false);
            _source.color = new Color(1, .57f, .19f);
            _source.range = 5;
            _source.enabled = false;
        }

        public bool IsLit => _source.enabled;
        public Vector3 Position => _source.transform.position;

        public void Show(Vector3 point, MilaFirearm weapon = null)
        {
            _weapon = weapon;
            _elapsed = 0;
            _source.enabled = true;
            _source.intensity = Intensity;
            _source.transform.position = point;
        }

        public void Advance(float dt)
        {
            if (_source.enabled == false)
            {
                return;
            }

            if (_elapsed >= Duration || _weapon != null && _weapon.Frame.gameObject.activeInHierarchy == false)
            {
                _source.enabled = false;
                _weapon = null;
                return;
            }

            if (_weapon != null)
            {
                _source.transform.position = _weapon.Flash.position;
            }

            _source.intensity = Intensity * (1 - _elapsed / Duration);
            _elapsed += dt;
        }
    }
}
