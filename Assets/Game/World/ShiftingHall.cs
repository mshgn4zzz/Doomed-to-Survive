using System;
using UnityEngine;

namespace Landing.World
{
    public class ShiftingHall : IDisposable
    {
        private readonly ShiftingPanel[] _panels = new ShiftingPanel[5];
        private readonly Vector3[][] _layouts =
        {
            new[]
            {
                new Vector3(-2.66f, 0, -.18f), new Vector3(2.64f, 180, .23f), new Vector3(4.21f, 90, 8.36f)
            },
            new[]
            {
                new Vector3(0, 0, .26f), new Vector3(-3.23f, 180, -3.58f), new Vector3(-3.94f, 270, 5.2f),
                new Vector3(3.43f, 0, 7.64f)
            },
            new[]
            {
                new Vector3(-2.74f, 0, -3.26f), new Vector3(1.34f, 180, .74f),
                new Vector3(4.12f, 90, 5.77f), new Vector3(-3.22f, 0, 6.14f),
                new Vector3(-1.32f, 0, 13.42f)
            }
        };
        private readonly ImpactPool _effects;
        private readonly Light _sun;
        private readonly Light _beacon;
        private readonly Color _sunlight;
        private readonly Color _fog;
        private readonly Color _sky;
        private readonly Color _ground;
        private readonly Color _horizon;
        private readonly float _brightness;
        private readonly float _near;
        private readonly float _far;
        private float _night;
        private float _weather;
        private float _duration;
        private int _pending;
        private bool _isEvacuating;

        public ShiftingHall(PanelGeometry geometry, ImpactPool effects, FieldRig rig)
        {
            _effects = effects;

            for (int i = 0; i < _panels.Length; i++)
            {
                _panels[i] = new ShiftingPanel(geometry, i + 1);
            }

            _sun = RenderSettings.sun;
            _brightness = _sun.intensity;
            _sunlight = _sun.color;
            _sky = RenderSettings.ambientSkyColor;
            _ground = RenderSettings.ambientGroundColor;
            _horizon = RenderSettings.ambientEquatorColor;
            _fog = RenderSettings.fogColor;
            _near = RenderSettings.fogStartDistance;
            _far = RenderSettings.fogEndDistance;
            _beacon = new GameObject("Лифт • вызов").AddComponent<Light>();
            _beacon.type = LightType.Point;
            _beacon.transform.position = rig.Exit + new Vector3(0, 2.45f, -.77f);
            _beacon.range = 6;
            _beacon.color = new Color(.26f, 1, .73f);
            _beacon.enabled = false;
        }

        public int Standing { get; private set; }

        public void Rearrange(int wave)
        {
            _night = .67f + .11f * wave;
            _pending = wave;
            _duration = 0;
            _isEvacuating = false;

            foreach (ShiftingPanel item in _panels)
            {
                item.Lower();
            }
        }

        public void LightExit()
        {
            _isEvacuating = true;
            _beacon.enabled = true;
        }

        public void Clear()
        {
            _pending = 0;
            _isEvacuating = false;
            _beacon.enabled = false;
            _night = 0;
            Standing = 0;

            foreach (ShiftingPanel item in _panels)
            {
                item.Hide();
            }

            Physics.SyncTransforms();
        }

        public void Advance(float dt)
        {
            _duration += dt;

            if (_weather != _night)
            {
                _weather = Mathf.MoveTowards(_weather, _night, dt * .79f);
                ApplyWeather(_weather);
            }

            if (_isEvacuating)
            {
                _beacon.intensity = 9 + 2.72f * Mathf.Sin(_duration * 5.3f);
            }

            if (_pending > 0 && _duration >= 1.07f)
            {
                Raise(_layouts[_pending - 1]);
                _pending = 0;
            }

            foreach (ShiftingPanel item in _panels)
            {
                item.Advance(dt);
            }
        }

        public void Dispose()
        {
            if (_sun != null && _sun == RenderSettings.sun)
            {
                ApplyWeather(0);
            }
        }

        private void Raise(Vector3[] layout)
        {
            Standing = 0;
            Physics.SyncTransforms();

            for (int i = 0; i < layout.Length; i++)
            {
                Vector3 at = layout[i];
                float rotation = at.y;
                at.y = 0;

                if (_panels[i].TryRaise(at, rotation) == false)
                {
                    continue;
                }

                Standing++;
                var along = Quaternion.Euler(0, rotation, 0) * Vector3.right;

                for (int plume = -1; plume <= 1; plume++)
                {
                    Vector3 dust = at + along * plume + Vector3.up * .32f;
                    _effects.Emit("Dust", dust, 1.77f, 1.21f, Vector3.up * .76f);
                }
            }

            Physics.SyncTransforms();
        }

        private void ApplyWeather(float weight)
        {
            _sun.intensity = Mathf.Lerp(_brightness, .57f, weight);
            _sun.color = Color.Lerp(_sunlight, new Color(.99f, .34f, .21f), weight);
            RenderSettings.ambientSkyColor = Color.Lerp(_sky, new Color(.42f, .42f, .65f), weight);
            RenderSettings.ambientEquatorColor = Color.Lerp(_horizon, new Color(.29f, .31f, .46f), weight);
            RenderSettings.ambientGroundColor = Color.Lerp(_ground, new Color(.31f, .19f, .29f), weight);
            RenderSettings.fogColor = Color.Lerp(_fog, new Color(.26f, .18f, .26f), weight);
            RenderSettings.fogStartDistance = Mathf.Lerp(_near, 4.65f, weight);
            RenderSettings.fogEndDistance = Mathf.Lerp(_far, 34, weight);
        }
    }
}
