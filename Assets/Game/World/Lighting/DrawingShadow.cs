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
        private readonly MaterialPropertyBlock _motion = new MaterialPropertyBlock();
        private string _key;
        private Transform _observer;
        private float _extent;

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

        public void Show(string pose, string[] row, Vector3 forward, bool isEnabled, float scale)
        {
            if (isEnabled == false)
            {
                _caster.enabled = false;
                _paint.shadowCastingMode = ShadowCastingMode.On;
                return;
            }

            string name;
            float mirror = 1;

            if (row != null)
            {
                name = row[0];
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
                _extent = Mathf.Sqrt(width * width + depth * depth);
                _key = name;
            }

            if (_caster.enabled == false || _paint.shadowCastingMode != ShadowCastingMode.Off)
            {
                _caster.enabled = true;
                _paint.shadowCastingMode = ShadowCastingMode.Off;
            }

            _shape.transform.rotation = Quaternion.LookRotation(-forward, Vector3.up);
            Radius = _extent * scale;
            _shape.transform.localScale = new Vector3(mirror, 1, 1) * scale;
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
            string[] set = FindStep(_views.Walking, name);
            if (set == null)
            {
                set = FindStep(_views.Scout, name);
            }

            if (set == null)
            {
                set = FindStep(_views.Patrol, name);
            }

            if (set == null)
            {
                set = FindStep(_views.Running, name);
            }

            if (set == null)
            {
                set = FindStep(_views.Creeping, name);
            }

            if (set == null)
            {
                set = FindStep(_views.Landing, name);
            }

            if (set != null)
            {
                return set;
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

            if (Array.IndexOf(_views.Sight, name) >= 0)
            {
                return _views.Sight;
            }

            if (Array.IndexOf(_views.SightRifle, name) >= 0)
            {
                return _views.SightRifle;
            }

            if (Array.IndexOf(_views.Reload, name) >= 0)
            {
                return _views.Reload;
            }

            if (Array.IndexOf(_views.ReloadRifle, name) >= 0)
            {
                return _views.ReloadRifle;
            }

            if (Array.IndexOf(_views.Brace, name) >= 0)
            {
                return _views.Brace;
            }

            if (Array.IndexOf(_views.BraceRifle, name) >= 0)
            {
                return _views.BraceRifle;
            }

            throw new ArgumentException($"No shadow volume for {name}.");
        }

        private string[] FindStep(string[][] phases, string name)
        {
            foreach (string[] phase in phases)
            {
                if (Array.IndexOf(phase, name) >= 0)
                {
                    return phase;
                }
            }

            return null;
        }
    }
}
