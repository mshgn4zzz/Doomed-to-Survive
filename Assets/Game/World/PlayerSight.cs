using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class PlayerSight
    {
        private readonly Expedition _expedition;
        private readonly FieldOptions _options;
        private readonly PlayerMotor _motor;
        private readonly Camera _camera;
        private readonly Light _torch;
        private Vector2 _kick;
        private Vector2 _glide;
        private Vector2 _stepSpring;
        private float _returnDelay;
        private float _trauma;
        private float _clock;
        private float _bank;
        private float _down;
        private float _pitch;
        private float _yaw;
        private float _nod;
        private Quaternion _portraitRotation;
        private float _portraitLens;
        private float _blendBack;

        public PlayerSight(FieldRig rig, PlayerMotor motor, Expedition expedition, FieldOptions options)
        {
            _expedition = expedition;
            _options = options;
            _motor = motor;
            _camera = rig.Camera;
            var bulb = new GameObject("Pocket torch");
            bulb.transform.SetParent(_camera.transform, false);
            bulb.transform.localPosition = new Vector3(.087f, -.072f, .09f);
            _torch = bulb.AddComponent<Light>();
            _torch.enabled = false;
            _torch.type = LightType.Spot;
            _torch.spotAngle = 53;
            _torch.innerSpotAngle = 27;
            _torch.color = new Color(.93f, .946f, 1);
            _torch.intensity = 36;
            _torch.range = 24;
            _torch.shadowBias = .032f;
            _torch.shadowNormalBias = .19f;
            _torch.shadows = LightShadows.Soft;
            ResetView();
        }

        public Transform Eye => _camera.transform;
        public Quaternion Bore { get; private set; }
        public float Yaw => _yaw;
        public float Pitch => _pitch;
        public float Aim { get; private set; }
        public Vector2 Sway => _glide;
        public float Retreat { get; private set; }
        public float Bank => _bank;

        public void ResetView()
        {
            _pitch = 3.9f;
            _yaw = 0;
            _down = 0;
            _kick = Vector2.zero;
            _trauma = 0;
            _glide = Vector2.zero;
            Aim = 0;
            _stepSpring = Vector2.zero;
            _returnDelay = 0;
            _bank = 0;
            _nod = 0;
            Advance(default, 0);
        }

        public void Advance(FieldInput input, float dt)
        {
            WeaponCycle arms = _expedition.Arms;
            bool isDown = _expedition.Player.Body.IsDown;
            _clock += dt;
            float focus = 0;

            if (input.IsAiming && arms.Current.IsMelee == false && isDown == false &&
                (arms.Action == WeaponMotion.Ready || arms.Action == WeaponMotion.Fire))
            {
                focus = 1;
            }

            Aim = Mathf.MoveTowards(Aim, focus, dt * 5.96f);
            _down = Mathf.MoveTowards(_down, System.Convert.ToSingle(isDown), dt * 2.71f);
            float zoom = Mathf.SmoothStep(0, 1, Aim);
            Vector2 change = Vector2.ClampMagnitude(input.Look, 720) * (_options.Sensitivity * (1 - .34f * zoom));
            _yaw = Mathf.Repeat(_yaw + change.x, 360);
            _pitch = Mathf.Clamp(_pitch - change.y, -85, 84);
            _glide = Vector2.Lerp(_glide, Vector2.ClampMagnitude(change / Mathf.Max(dt, .006f), 478),
                1 - Mathf.Exp(-8.5f * dt));
            bool isReady = arms.Action == WeaponMotion.Ready && input.IsHeld == false;
            _motor.Move(input, _yaw, isReady, dt);
            _returnDelay -= dt;
            _stepSpring = Vector2.Lerp(_stepSpring, Vector2.zero, 1 - Mathf.Exp(-22 * dt));

            if (_returnDelay <= 0)
            {
                _kick = Vector2.Lerp(_kick, Vector2.zero, 1 - Mathf.Exp(-7.3f * dt));
            }

            _trauma = Mathf.Max(0, _trauma - dt * 5);
            _bank = Mathf.Lerp(_bank, GetRoll(arms), 1 - Mathf.Exp(-20 * dt));
            _nod = Mathf.Lerp(_nod, GetUsePitch(), 1 - Mathf.Exp(-14 * dt));
            _torch.enabled = _expedition.IsLampOn && isDown == false;
            float run = 0;

            if (_motor.IsRunning)
            {
                run = _motor.Energy * 2.27f;
            }

            float lens = _options.Fov + run - 17 * zoom;
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, lens, 1 - Mathf.Exp(-13 * dt));

            if (dt == 0)
            {
                _camera.fieldOfView = lens;
            }

            Present(zoom);

            if (_blendBack <= 0)
            {
                return;
            }

            if (input.IsAiming || input.IsPressed || input.IsHeld || input.Look.sqrMagnitude > 1 || dt <= 0)
            {
                _blendBack = 0;
                _camera.fieldOfView = lens;
                return;
            }

            _blendBack = Mathf.MoveTowards(_blendBack, 0, dt * 5.34f);
            float back = Mathf.SmoothStep(0, 1, _blendBack);
            Eye.rotation = Quaternion.Slerp(Eye.rotation, _portraitRotation, back);
            _camera.fieldOfView = Mathf.Lerp(lens, _portraitLens, back);
        }

        public void ResumeLook()
        {
            _blendBack = 1;
        }

        public void WatchSpeaker(Vector3 feet, float elapsed)
        {
            Vector3 point = feet + Vector3.up * 1.29f;
            Vector3 direction = point - Eye.position;
            float fraction = Mathf.SmoothStep(0, 1, elapsed / .49f);
            float distance = Mathf.Max(.23f, direction.magnitude);
            float tangent = .692f / distance;
            float lens = Mathf.Clamp(2 * Mathf.Rad2Deg * Mathf.Atan(tangent), 24, 89);
            float aspect = Mathf.Min(1.84f, _camera.aspect);
            float angle = Mathf.Atan(.387f * aspect * Mathf.Tan(lens * Mathf.Deg2Rad * .5f));
            Quaternion pan = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.up);
            Quaternion gaze = Quaternion.LookRotation(pan * direction, Vector3.up);
            Eye.rotation = Quaternion.Slerp(Eye.rotation, gaze, fraction);
            _camera.fieldOfView = Mathf.Lerp(_options.Fov, lens, fraction);
            _portraitRotation = Eye.rotation;
            _portraitLens = _camera.fieldOfView;
            _blendBack = 0;
        }

        public void Face(Vector3 point, float dt)
        {
            Vector3 direction = point - Eye.position;

            if (direction.sqrMagnitude < .01f || Vector3.Dot(direction.normalized, Eye.forward) < .846f)
            {
                return;
            }

            const float DegreesPerSecond = 34;
            Vector3 angles = Quaternion.LookRotation(direction).eulerAngles;
            float limit = DegreesPerSecond * dt;
            _yaw = Mathf.MoveTowardsAngle(_yaw, angles.y, limit);
            _pitch = Mathf.MoveTowardsAngle(_pitch, angles.x, limit);
            Present(Mathf.SmoothStep(0, 1, Aim));
        }

        public void Fire(Kick kick, float weight)
        {
            float control = 1 - Aim * .17f;

            if (_motor.IsDucked)
            {
                control *= .78f;
            }

            Vector2 impulse = new Vector2(kick.Side, kick.Rise) * control;
            _kick += impulse;
            _kick.y = Mathf.Min(23, _kick.y);
            _stepSpring += new Vector2(impulse.x * .6f, impulse.y * .42f);
            _returnDelay = .136f;
            Shake(weight);
            Present(Aim);
        }

        public void Shake(float strength)
        {
            _trauma = Mathf.Min(1.7f, _trauma + strength);
        }

        private float GetRoll(WeaponCycle arms)
        {
            if (arms.IsAttacking() == false || arms.Action == WeaponMotion.Fire)
            {
                return 0;
            }

            float side = 1;

            if (arms.SwingCount % 2 == 0)
            {
                side = -1;
            }

            float phase = arms.GetPhase();
            float near = arms.GetContactPoint();
            float wind = Mathf.SmoothStep(0, 1, phase / (near * .68f));
            float slash = Mathf.SmoothStep(0, 1, (phase - near * .68f) / (near * .6f));
            float settle = Mathf.SmoothStep(0, 1, (phase - near * 1.28f) / (1 - near * 1.28f));
            float intensity = 4.7f;

            switch (arms.Action)
            {
                case WeaponMotion.Shove:
                    intensity = 3.3f;
                    break;

                case WeaponMotion.Heavy:
                    intensity = 9.6f;
                    break;
            }

            return side * intensity * (wind - slash * 1.48f + settle * .48f);
        }

        private float GetUsePitch()
        {
            ItemUse use = _expedition.PlayerUse;

            if (use.IsActive == false)
            {
                return 0;
            }

            float phase = use.Phase;
            float bow = Mathf.Sin(Mathf.PI * phase);

            switch (use.Item)
            {
                case Item.Water:
                case Item.SweetDrink:
                case Item.Milk:
                    float tip = Mathf.InverseLerp(.37f, .83f, phase);
                    return 2.3f * bow - 6.6f * Mathf.Sin(Mathf.PI * tip);

                case Item.Rattle:
                    return 2.8f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.21f, .61f, phase)) -
                        1.8f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.61f, .9f, phase));

                case Item.Bedroll:
                    return 15 * bow;

                case Item.Dressing:
                case Item.Bandage:
                case Item.Medkit:
                    return 5.2f * bow;

                default:
                    return 1.7f * bow;
            }
        }

        private void Present(float zoom)
        {
            float speed = _motor.Energy;
            float time = _motor.Phase;
            float shake = _options.Shake;
            float bob = speed * shake * (1 - .78f * zoom);
            float tremor = _trauma * _trauma * shake;
            float rise = Mathf.Sin(2 * time) * .017f * bob + Mathf.Sin(_clock * 2.13f) * .0028f;
            rise -= _motor.Impact * .074f * shake;
            Vector3 offset = Quaternion.Euler(0, _yaw, 0) * Vector3.right *
                (.414f * _motor.Lean + .016f * Mathf.Cos(time) * bob);
            Vector3 eye = _motor.Position + Vector3.up * (_motor.EyeHeight + rise);

            if (offset.sqrMagnitude > .0001f && Physics.SphereCast(eye, .076f, offset.normalized,
                out RaycastHit wall, offset.magnitude + .014f, FieldRig.BuildingMask, QueryTriggerInteraction.Ignore))
            {
                offset = offset.normalized * Mathf.Max(0, wall.distance - .014f);
            }

            Eye.position = eye + offset;
            float pitch = Mathf.Clamp(_pitch - _kick.y, -88, 88);
            float yaw = _yaw + _kick.x;
            Bore = Quaternion.Euler(pitch, yaw, 0);
            float sway = 1 - .68f * zoom;
            pitch += _nod * shake;
            pitch += sway * (-_stepSpring.y * shake + tremor * Mathf.Sin(_clock * 102.2f) * .81f);
            yaw += sway * (_stepSpring.x * shake + tremor * Mathf.Sin(_clock * 68.3f) * .47f);
            float roll = -10.8f * _motor.Lean + _down * 31 + shake * (_bank - 1.36f * _motor.Tilt);
            roll += tremor * Mathf.Sin(_clock * 83.3f) * .86f + bob * Mathf.Sin(time) * .41f;
            Eye.rotation = Quaternion.Euler(Mathf.Clamp(pitch, -88, 88), yaw, roll);
            Retreat = 0;

            if (Physics.Raycast(Eye.position, Eye.forward, out RaycastHit objectHit, .96f, FieldRig.BuildingMask))
            {
                Retreat = Mathf.Clamp01((.9f - objectHit.distance) * 1.82f);
            }
        }
    }
}
