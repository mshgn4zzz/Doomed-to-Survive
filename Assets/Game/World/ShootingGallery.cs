using UnityEngine;

namespace Landing.World
{
    public class ShootingGallery
    {
        private readonly Vector3[] _stands =
        {
            new Vector3(-14.45f, 1.48f, .52f),
            new Vector3(-11.45f, 1.64f, 5.52f),
            new Vector3(-8.45f, 1.6f, 15.52f),
            new Vector3(12.32f, 1.63f, 16.03f),
            new Vector3(-.72f, 1.64f, 17.89f)
        };

        private readonly Transform[] _targets;
        private readonly float[] _bounce;
        private float _clock;

        public ShootingGallery(ArtLibrary art)
        {
            _targets = new Transform[_stands.Length];
            _bounce = new float[_stands.Length];
            var rack = new GameObject("Practice lane").transform;

            for (int i = 0; i < _targets.Length; i++)
            {
                var target = new GameObject("Paper bullseye");
                target.layer = FieldRig.TargetLayer;
                _targets[i] = target.transform;
                _targets[i].SetParent(rack, false);
                _targets[i].position = _stands[i];
                var surface = target.AddComponent<SpriteRenderer>();
                surface.sprite = art.Get("Bull");
                var collider = target.AddComponent<BoxCollider>();
                collider.size = new Vector3(.94f, .94f, .046f);
                collider.isTrigger = true;
            }
        }

        public void Advance(float dt)
        {
            _clock += dt;

            for (int i = 0; i < _targets.Length; i++)
            {
                _bounce[i] = Mathf.MoveTowards(_bounce[i], 0, dt * 4);
                _targets[i].localRotation = Quaternion.Euler(21 * _bounce[i], 0, 0);
            }

            _targets[1].position = _stands[1] + Vector3.right * (Mathf.Sin(_clock * 1.35f) * .81f);
            _targets[3].position = _stands[3] + Vector3.up * (.33f * Mathf.Sin(_clock * 2.71f));
        }

        public bool Score(RaycastHit hit)
        {
            for (int i = 0; i < _targets.Length; i++)
            {
                if (_targets[i] == hit.transform)
                {
                    _bounce[i] = 1;
                    return (_targets[i].position - hit.point).sqrMagnitude <= .035f;
                }
            }

            return false;
        }
    }
}
