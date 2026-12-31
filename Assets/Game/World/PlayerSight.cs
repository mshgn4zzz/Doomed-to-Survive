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
        private readonly Vector3 _spawn;
        private Vector2 _kick;
        private Vector2 _glide;
        private Vector2 _stepSpring;
        private Vector3 _strike;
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
        private bool _isWatchingRescue;
        private float _rescueRoll;
        private float _steady;
        private bool _isLookingAway;
        private float _watch;
        private Vector3 _reach;

        public PlayerSight(FieldRig rig, PlayerMotor motor, Expedition expedition, FieldOptions options)
        {
            _expedition = expedition;
            _options = options;
            _motor = motor;
            _camera = rig.Camera;
            _spawn = rig.Spawn;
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

        public void ReturnToLift()
        {
            _motor.Warp(_spawn);
            ResetView();
        }

        public void ResetView()
        {
            _pitch = 3.9f;
            _yaw = 0;
            _down = 0;
            _steady = 0;
            _motor.BraceOnKnee(0);
            _rescueRoll = 0;
            _isWatchingRescue = false;
            _watch = 0;
            _reach = Vector3.zero;
            _isLookingAway = false;
            _kick = Vector2.zero;
            _trauma = 0;
            _glide = Vector2.zero;
            Aim = 0;
            _stepSpring = Vector2.zero;
            _strike = Vector3.zero;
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
            if (isDown || _isLookingAway || _expedition.IsOccupiedTogether() == false &&
                _expedition.IsBeingTreated() == false &&
                (_expedition.PlayerUse.IsActive == false || _expedition.PlayerUse.IsHelping == false))
            {
                _reach = Vector3.MoveTowards(_reach, Vector3.zero, 1.94f * dt);
            }

            float focus = 0;

            if (input.IsAiming && arms.Current.IsMelee == false && (isDown == false || arms.CanDefend()) &&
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
            _strike = Vector3.Lerp(_strike, GetStrikeSway(arms), 1 - Mathf.Exp(-24 * dt));
            _bank = _strike.z;
            _nod = Mathf.Lerp(_nod, GetUsePitch(), 1 - Mathf.Exp(-14 * dt));
            _torch.enabled = _expedition.IsLampOn && isDown == false;
            float run = 0;

            if (_motor.IsRunning)
            {
                run = _motor.Energy * 2.27f;
            }

            float lens = _options.Fov + run - 17 * zoom - .48f * _strike.x * _options.Shake;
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

        public void WatchHands(Vector3 partner, FieldInput input, float dt)
        {
            bool isHelping = _expedition.IsBeingTreated() ||
                _expedition.PlayerUse.IsActive && _expedition.PlayerUse.IsHelping;

            if (isHelping == false && _expedition.IsOccupiedTogether() == false)
            {
                _isLookingAway = false;
                _watch = 0;
                return;
            }

            if (_blendBack > 0)
            {
                return;
            }

            Vector3 point = partner + Vector3.up * 1.228f;
            Vector3 toward = point - Eye.position;
            float alignment = Vector3.Dot(Eye.forward, toward.normalized);
            if (isHelping || _expedition.Cooking.IsActive)
            {
                alignment = Vector3.Dot(Vector3.ProjectOnPlane(Eye.forward, Vector3.up).normalized,
                    Vector3.ProjectOnPlane(toward, Vector3.up).normalized);
            }

            Handover gift = _expedition.Gift;
            bool isTrading = gift.IsActive && gift.IsInventory;
            float tight = Mathf.InverseLerp(72, 54, _options.Fov);
            if (isTrading)
            {
                alignment = 1;
                float inspect = Mathf.SmoothStep(0, 1, gift.Reaction * 5);
                toward.y += .079f + .068f * inspect - (.063f + .043f * inspect) * tight;
            }

            if (toward.sqrMagnitude < .072f || input.Look.sqrMagnitude > 1 ||
                _watch <= 0 && alignment < .655f)
            {
                _isLookingAway = true;
            }

            if (_isLookingAway)
            {
                _watch = 0;
                return;
            }

            float phase = gift.Progress;
            if (_expedition.Cooking.IsActive)
            {
                phase = _expedition.Cooking.Phase;
                toward.y -= .034f;
            }
            else if (_expedition.IsBeingTreated())
            {
                phase = _expedition.MilaUse.Phase;
                toward.y += .014f;
            }
            else if (isHelping)
            {
                phase = _expedition.PlayerUse.Phase;
            }

            Vector3 flat = Vector3.ProjectOnPlane(partner - _motor.Position, Vector3.up);
            Vector3 forward = -flat.normalized;
            toward += forward * .136f;
            float acquire = .297f;
            if (isTrading)
            {
                acquire = .149f;
            }

            if (_expedition.Cooking.IsActive)
            {
                toward.y += .075f;
                float height = Mathf.Max(0, partner.y + 1.511f - Eye.position.y);
                toward.y -= Mathf.Min(.112f, height * .27f);
                acquire = .185f;
            }
            else if (isHelping)
            {
                acquire = .157f;
            }

            _watch = Mathf.SmoothStep(0, 1, phase / acquire) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.745f, .998f, phase)));
            float lean = Mathf.Clamp(flat.magnitude - .911f, 0, .401f);
            if (isTrading)
            {
                lean *= .39f * (1 - tight);
            }

            if (isHelping)
            {
                float crouch = Mathf.Clamp(partner.y + 1.5f - Eye.position.y, 0, .68f);
                toward.y += .012f * tight - .164f * crouch;
                lean *= .576f - .113f * tight;
            }

            float dip = Mathf.Clamp((_motor.EyeHeight - 1.26f) * .418f, 0, .156f);
            Vector3 bend = (-forward + Vector3.down * dip * 2.25f) * (lean * _watch);
            _reach = Vector3.MoveTowards(_reach, bend, dt * 1.69f);
            float engage = _watch * (1 - Mathf.Exp(-8.9f * dt));
            Vector3 angle = Quaternion.LookRotation(toward, Vector3.up).eulerAngles;
            _yaw = Mathf.LerpAngle(_yaw, angle.y, engage);
            _pitch = Mathf.DeltaAngle(0, Mathf.LerpAngle(_pitch, angle.x, engage));
            Present(Mathf.SmoothStep(0, 1, Aim));
        }

        public bool CanReachRescuer(Vector3 partner)
        {
            Vector3 direction = partner + Vector3.up * .781f - Eye.position;
            return IsDefending() == false && Vector3.Dot(direction.normalized, Eye.forward) > .63f;
        }

        public void ReleaseHerHand()
        {
            _steady = .378f;
        }

        public void FinishRescue(FieldInput input)
        {
            if ((_isWatchingRescue || _expedition.History.Latest == SharedMoment.SavedMila) &&
                IsTakingControl(input) == false)
            {
                _steady = .426f;
            }
        }

        private bool IsTakingControl(FieldInput input)
        {
            return input.Look.sqrMagnitude > .92f || input.IsPressed || input.IsHeld || input.IsAiming ||
                input.IsReload || input.IsBash || IsDefending();
        }

        private void ReturnToEyeLevel(Vector3 partner, FieldInput input, float dt)
        {
            if (_steady <= 0)
            {
                return;
            }

            if (IsTakingControl(input) || input.Move.sqrMagnitude > .013f || _expedition.Player.Body.IsDown ||
                _expedition.IsOccupiedTogether() || input.IsUse || _expedition.PlayerUse.IsActive)
            {
                _steady = 0;
                return;
            }

            _steady -= dt;
            float level = 1.232f;
            if (_expedition.Mila.Body.IsDown)
            {
                level = .661f + .571f * Mathf.SmoothStep(0, 1, _steady / .378f);
            }

            Vector3 difference = partner + Vector3.up * level - Eye.position;
            if (difference.sqrMagnitude < .04f || Vector3.Dot(difference.normalized, Eye.forward) < .682f)
            {
                _steady = 0;
                return;
            }

            float angle = Quaternion.LookRotation(difference).eulerAngles.x;
            float approach = Mathf.DeltaAngle(_pitch, angle) * (1 - Mathf.Exp(-21 * dt));
            _pitch += Mathf.Clamp(approach, -133 * dt, 133 * dt);
            Present(Mathf.SmoothStep(0, 1, Aim));
        }

        public void FollowRescue(Vector3 partner, FieldInput input, float seconds, float dt)
        {
            if (_expedition.Player.Body.IsDown == false || seconds <= 0)
            {
                _isWatchingRescue = false;
                _motor.BraceOnKnee(0);
                ReturnToEyeLevel(partner, input, dt);
                if (_down <= 0)
                {
                    _rescueRoll = 0;
                }
                else if (_expedition.Player.Body.IsDown)
                {
                    _rescueRoll = Mathf.MoveTowards(_rescueRoll, 0, dt * 91);
                }

                return;
            }

            if (seconds <= dt * 2)
            {
                _isWatchingRescue = true;
            }

            if (IsTakingControl(input))
            {
                _isWatchingRescue = false;
            }

            float grab = Mathf.SmoothStep(0, 1, seconds / .663f);
            float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.98f, 2.429f, seconds));
            _rescueRoll = 7 * grab + 5 * lift;

            if (_isWatchingRescue)
            {
                _motor.BraceOnKnee(lift);
                float catchUp = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.36f, 1, _down));
                Vector3 point = partner + Vector3.up * (.767f + lift * .437f + .341f * catchUp);
                Vector3 difference = point - Eye.position;
                if (difference.sqrMagnitude > .013f)
                {
                    Vector3 angles = Quaternion.LookRotation(difference).eulerAngles;
                    float pan = 1 - Mathf.Exp(-8.1f * dt);
                    float step = Mathf.Clamp(Mathf.DeltaAngle(_yaw, angles.y) * pan, -183 * dt, 183 * dt);
                    _yaw += step;
                    float follow = 1 - Mathf.Exp(-(8.1f + 6.4f * catchUp) * dt);
                    float limit = (96 + catchUp * 59) * dt;
                    _pitch += Mathf.Clamp(Mathf.DeltaAngle(_pitch, angles.x) * follow, -limit, limit);
                }
            }
            else
            {
                _motor.BraceOnKnee(0);
            }

            Present(Mathf.SmoothStep(0, 1, Aim));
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
            _pitch += Mathf.Clamp(Mathf.DeltaAngle(_pitch, angles.x), -limit, limit);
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

        private bool IsDefending()
        {
            WeaponCycle arms = _expedition.Arms;
            return arms.CanDefend() && (Aim > .02f || arms.Action == WeaponMotion.Reload ||
                arms.Action == WeaponMotion.Fire);
        }

        private Vector3 GetStrikeSway(WeaponCycle arms)
        {
            if (arms.IsAttacking() == false || arms.Action == WeaponMotion.Fire)
            {
                return Vector3.zero;
            }

            var wind = new Vector3(-.84f, 1.15f, 4.7f);
            var cut = new Vector3(1.48f, -1.32f, -2.72f);
            float side = 1;

            if (arms.Action == WeaponMotion.Quick && arms.SwingCount % 2 == 0)
            {
                side = -1;
            }

            switch (arms.Action)
            {
                case WeaponMotion.Shove:
                    wind = new Vector3(-.71f, 1.06f, 3.86f);
                    cut = new Vector3(2.07f, -1.37f, -2.79f);
                    break;

                case WeaponMotion.Heavy:
                    wind = new Vector3(-3.9f, 1.26f, 9.41f);
                    cut = new Vector3(4.17f, -1.62f, -4.13f);

                    if (arms.Current.Id == WeaponId.Knife)
                    {
                        wind = new Vector3(-1.07f, 1.3f, 4.79f);
                        cut = new Vector3(1.81f, -.81f, -2.52f);
                    }

                    break;
            }

            float phase = arms.GetPhase();
            float release = arms.GetSwingPoint();
            float contact = arms.GetContactPoint();
            float ready = Mathf.SmoothStep(0, 1, phase / Mathf.Max(release, .01f));
            float turn = Mathf.InverseLerp(release, contact, phase);
            float returnTime = Mathf.InverseLerp(contact, 1, phase);
            Vector3 angle = Vector3.Lerp(wind * ready, cut, turn * turn);

            if (arms.IsRebounding)
            {
                float spring = Mathf.InverseLerp(arms.ImpactPhase, 1, phase);
                float resistance = .54f;

                if (arms.IsSolidHit)
                {
                    resistance = 1.04f;
                }

                float bounce = Mathf.Sin(Mathf.PI * Mathf.Clamp01(spring * 2.98f));
                angle -= cut * (resistance * bounce);
            }

            angle.z *= side;
            angle.y *= side;
            return angle * (1 - Mathf.SmoothStep(0, 1, returnTime * 1.41f));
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
            offset += _reach;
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
            pitch += (_nod + _strike.x) * shake;
            yaw += _strike.y * shake;
            pitch += sway * (-_stepSpring.y * shake + tremor * Mathf.Sin(_clock * 102.2f) * .81f);
            yaw += sway * (_stepSpring.x * shake + tremor * Mathf.Sin(_clock * 68.3f) * .47f);
            float fall = _down * (15 - _rescueRoll) * (1 - .84f * Aim);
            float roll = -10.8f * _motor.Lean + fall + shake * (_bank - 1.36f * _motor.Tilt);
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
