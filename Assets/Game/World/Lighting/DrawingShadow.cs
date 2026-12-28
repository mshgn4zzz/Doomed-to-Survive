using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.World
{
    public class DrawingShadow
    {
        private readonly ShadowBank _bank;
        private readonly SpriteRenderer _paint;
        private readonly DirectionalFrames _views;
        private readonly MeshFilter _shape;
        private readonly MeshRenderer _caster;
        private readonly string[] _steps = { "Front1Armed", "Front2Armed", "Front3Armed", "Front4Armed" };
        private readonly MaterialPropertyBlock _motion = new MaterialPropertyBlock();
        private string _key;
        private Vector4 _lastStride;
        private Vector4 _lastStance;
        private Transform _observer;

        public DrawingShadow(ShadowBank bank, SpriteRenderer paint, DirectionalFrames views)
        {
            _bank = bank;
            _paint = paint;
            _views = views;
            var volume = new GameObject(bank.Label + " • shadows only");
            volume.transform.SetParent(paint.transform, false);
            volume.layer = paint.gameObject.layer;
            _shape = volume.AddComponent<MeshFilter>();
            _caster = volume.AddComponent<MeshRenderer>();
            _caster.sharedMaterial = bank.Material;
            _caster.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            _caster.receiveShadows = false;
            _caster.lightProbeUsage = LightProbeUsage.Off;
            _caster.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _caster.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        public float Radius { get; private set; }

        public void ObserveFrom(Transform eye)
        {
            _observer = eye;
        }

        public void Flinch(Vector4 pulse)
        {
            _motion.SetVector("_MilaPulse", pulse);
            _caster.SetPropertyBlock(_motion);
        }

        public void Show(string pose, string[] row, Vector3 forward, bool isEnabled, Vector4 stride, Vector4 stance)
        {
            if (isEnabled == false)
            {
                _caster.enabled = false;
                _paint.shadowCastingMode = ShadowCastingMode.On;
                return;
            }

            if (stride != _lastStride || stance != _lastStance)
            {
                _motion.SetVector("_MilaStride", stride);
                _motion.SetVector("_MilaStance", stance);
                _lastStance = stance;
                _caster.SetPropertyBlock(_motion);
                _lastStride = stride;
            }

            string name;
            float mirror = 1;

            if (row != null)
            {
                name = row[0];

                if (stance.w > 0)
                {
                    name = "IdleArmed";

                    if (row == _views.Crouch)
                    {
                        name = "LowFrontArmed";
                    }
                    else if (stride.y > 0)
                    {
                        name = _steps[Mathf.FloorToInt(stride.x)];
                    }
                }
            }
            else
            {
                name = pose;
                forward = GetBearing();

                if (_bank.Contains(name) == false)
                {
                    string[] set = GetDirections(name);
                    float angle = 180f * Array.IndexOf(set, name) / (set.Length - 1);

                    if (_paint.flipX)
                    {
                        angle = -angle;
                    }

                    forward = Quaternion.AngleAxis(-angle, Vector3.up) * forward;
                    name = set[0];
                }
                else if (_paint.flipX)
                {
                    mirror = -1;
                }
            }

            if (_key != name)
            {
                _shape.sharedMesh = _bank.Get(name);
                Bounds bounds = _shape.sharedMesh.bounds;
                float width = Mathf.Max(Mathf.Abs(bounds.min.x), bounds.max.x);
                float depth = Mathf.Max(Mathf.Abs(bounds.min.z), bounds.max.z);
                Radius = Mathf.Sqrt(width * width + depth * depth);
                _key = name;
            }

            if (_caster.enabled == false || _paint.shadowCastingMode != ShadowCastingMode.Off)
            {
                _caster.enabled = true;
                _paint.shadowCastingMode = ShadowCastingMode.Off;
            }

            _shape.transform.rotation = Quaternion.LookRotation(-forward, Vector3.up);
            _shape.transform.localScale = new Vector3(mirror, 1, 1);
        }

        private Vector3 GetBearing()
        {
            if (_observer != null)
            {
                Vector3 ray = _observer.position - _paint.transform.position;
                ray.y = 0;

                if (ray.sqrMagnitude > .0001f)
                {
                    return ray.normalized;
                }
            }

            return Vector3.back;
        }

        private string[] GetDirections(string name)
        {
            foreach (string[] phase in _views.Walking)
            {
                if (Array.IndexOf(phase, name) >= 0)
                {
                    return phase;
                }
            }

            if (Array.IndexOf(_views.Standing, name) >= 0)
            {
                return _views.Standing;
            }

            if (Array.IndexOf(_views.Crouch, name) >= 0)
            {
                return _views.Crouch;
            }

            if (Array.IndexOf(_views.Pistol, name) >= 0)
            {
                return _views.Pistol;
            }

            if (Array.IndexOf(_views.Rifle, name) >= 0)
            {
                return _views.Rifle;
            }

            throw new ArgumentException($"No shadow volume for {name}.");
        }
    }
}
