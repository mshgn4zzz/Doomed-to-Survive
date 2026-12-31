using Landing.Application;
using Landing.Audio;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class PlayerMotor
    {
        private const float NormalHeight = 1.82f;
        private const float DuckHeight = 1.145f;
        private const float LowHeight = .65f;
        private const float StepAllowance = .33f;
        private const float BaseSpeed = 4.12f;
        private const float RunSpeed = 7.07f;
        private const float AirTime = .116f;
        private const float Radius = .295f;
        private readonly Soundstage _audio;
        private readonly Vitals _body;
        private readonly CharacterController _controller;
        private readonly FieldFeedback _feedback;
        private readonly Transform _pivot;
        private Vector3 _velocity;
        private Vector3 _impulse;
        private float _vertical;
        private float _groundMemory;
        private float _jumpMemory;
        private float _stepDistance;
        private float _effort;
        private int _step;
        private bool _isGrounded;
        private float _timeAloft;
        private float _impact;
        private float _eye;
        private float _support;
        private float _energy;

        public PlayerMotor(FieldRig rig, Soundstage audio, Expedition expedition, FieldFeedback feedback)
        {
            _audio = audio;
            _feedback = feedback;
            _body = expedition.Player.Body;
            var root = new GameObject("You • capsule");
            root.layer = FieldRig.PlayerLayer;
            _pivot = root.transform;
            _controller = root.AddComponent<CharacterController>();
            _controller.radius = Radius;
            _controller.skinWidth = .036f;
            _controller.stepOffset = StepAllowance;
            _controller.slopeLimit = 49;
            _controller.minMoveDistance = 0;
            Warp(rig.Spawn);
        }

        public Vector3 Position => _pivot.position;
        public Vector3 Velocity => _velocity;
        public float Phase { get; private set; }
        public float Energy => _energy;
        public float Tilt { get; private set; }
        public float Lean { get; private set; }
        public float Impact => _impact;
        public float EyeHeight => _eye;
        public bool IsRunning { get; private set; }
        public bool IsDucked { get; private set; }
        public bool IsGrounded => _isGrounded;

        public void BraceOnKnee(float support)
        {
            _support = Mathf.Clamp01(support);
        }

        public void Warp(Vector3 foot)
        {
            _support = 0;
            _controller.enabled = false;
            _pivot.position = foot;
            _controller.height = NormalHeight;
            _controller.center = Vector3.up * (NormalHeight / 2);
            _controller.enabled = true;
            _eye = NormalHeight - .154f;
            _vertical = -1;
            _velocity = Vector3.zero;
            _impulse = Vector3.zero;
            _isGrounded = true;
            _timeAloft = 0;
            _groundMemory = AirTime;
            _jumpMemory = 0;
            _impact = 0;
            _energy = 0;
            IsDucked = false;
            IsRunning = false;
            Tilt = 0;
            _stepDistance = 0;
            Lean = 0;
        }

        public void Push(Vector3 direction)
        {
            _impulse = Vector3.ProjectOnPlane(direction, Vector3.up).normalized * 9.2f;
        }

        public void Move(FieldInput input, float yaw, bool isReadyToRun, float delta)
        {
            if (_body.IsDown)
            {
                input = default;
            }

            UpdatePosture(input, yaw, delta);
            Vector2 axis = Vector2.ClampMagnitude(input.Move, 1);
            Vector3 direction = _pivot.rotation * new Vector3(axis.x, 0, axis.y);
            float speed = GetSpeed(input, isReadyToRun);
            float acceleration = 10.1f;

            if (_isGrounded)
            {
                acceleration = 35.2f;

                if (axis.sqrMagnitude < .04f || Vector3.Dot(_velocity, direction) < -.1f)
                {
                    acceleration = 48.5f;
                }
            }

            _velocity = Vector3.MoveTowards(_velocity, direction * speed, acceleration * delta);
            UpdateJump(input.IsJump, delta);
            Vector3 previous = Position;
            CollisionFlags flags = _controller.Move((_velocity + _impulse + Vector3.up * _vertical) * delta);
            _impulse *= Mathf.Exp(-6.3f * delta);

            if ((flags & CollisionFlags.Above) != 0 && _vertical > 0)
            {
                _vertical = -.2f;
            }

            Vector3 moved = Position - previous;
            float horizontal = new Vector2(moved.x, moved.z).magnitude;

            if (IsRunning && _isGrounded && delta > 0)
            {
                float progress = Mathf.Clamp01(horizontal / (delta * BaseSpeed));
                IsRunning = progress > .05f && _body.TrySprint(delta * progress);
            }

            UpdateSteps(flags, horizontal, delta);
            UpdateEyeHeight(moved.y, delta);
            Tilt = Mathf.Lerp(Tilt, axis.x, 1 - Mathf.Exp(-8 * delta));
        }

        private void UpdateEyeHeight(float rise, float dt)
        {
            float target = _controller.height - .154f;

            if (_vertical <= 0 && rise > 0 && rise <= StepAllowance + .03f)
            {
                _eye = Mathf.Max(target - .36f, _eye - rise);
            }

            _eye = Mathf.Lerp(_eye, target, 1 - Mathf.Exp(-16.5f * dt));
            _eye = Mathf.Min(_eye, _controller.height - .085f);
        }

        private void UpdatePosture(FieldInput input, float yaw, float dt)
        {
            _pivot.rotation = Quaternion.Euler(0, yaw, 0);
            IsDucked = input.IsCrouch || _body.IsDown;
            float desired = NormalHeight;

            if (IsDucked)
            {
                desired = DuckHeight;
            }

            if (_body.IsDown)
            {
                desired = Mathf.Lerp(LowHeight, DuckHeight, _support);
            }

            if (desired > _controller.height && IsObstructed(desired))
            {
                desired = _controller.height;
                IsDucked = true;
            }

            float height = Mathf.MoveTowards(_controller.height, desired, dt * 5.85f);
            float allowance = StepAllowance;

            if (IsDucked)
            {
                allowance = .095f;
            }

            if (Mathf.Abs(_controller.stepOffset - allowance) > .001f)
            {
                _controller.stepOffset = allowance;
            }

            if (Mathf.Abs(height - _controller.height) > .0001f)
            {
                _controller.height = height;
                _controller.center = Vector3.up * (height / 2);
            }

            Vector3 direction = _pivot.right * input.Lean;
            float lean = input.Lean;
            Vector3 eye = Position + Vector3.up * Mathf.Min(_eye, height - .1f);

            if (input.Lean != 0 && Physics.SphereCast(eye, .11f, direction, out RaycastHit wall, .455f,
                FieldRig.BuildingMask, QueryTriggerInteraction.Ignore))
            {
                lean *= Mathf.Clamp01((wall.distance - .032f) / .455f);
            }

            Lean = Mathf.Lerp(Lean, lean, 1 - Mathf.Exp(-14 * dt));
        }

        private bool IsObstructed(float proposed)
        {
            float bottom = Mathf.Max(Radius, _controller.height - Radius);
            Vector3 low = Position + Vector3.up * bottom;
            Vector3 high = Position + Vector3.up * (proposed - Radius);
            return Physics.CheckCapsule(low, high, Radius - .012f, FieldRig.BuildingMask,
                QueryTriggerInteraction.Ignore);
        }

        private float GetSpeed(FieldInput input, bool isReady)
        {
            IsRunning = isReady && input.IsSprint && input.Move.y > .18f && IsDucked == false &&
                input.Lean == 0 && input.IsAiming == false && _body.Stun <= 0 && _body.IsExhausted == false;
            float speed = BaseSpeed;

            if (IsRunning)
            {
                speed = RunSpeed;
            }
            else if (IsDucked)
            {
                speed = 2.26f;
            }
            else if (input.IsAiming || input.Lean != 0)
            {
                speed = 2.84f;
            }
            else if (input.Move.y < 0)
            {
                speed *= .84f;
            }

            return speed * _body.GetMovementFactor();
        }

        private void UpdateJump(bool isJumping, float dt)
        {
            _jumpMemory -= dt;
            _groundMemory -= dt;

            if (_isGrounded)
            {
                _groundMemory = AirTime;
                _vertical = -3.2f;
            }

            if (isJumping)
            {
                _jumpMemory = .145f;
            }

            if (_jumpMemory > 0 && _groundMemory > 0 && IsDucked == false && _body.TryExert(13))
            {
                _jumpMemory = 0;
                _groundMemory = 0;
                _vertical = 6.93f;
                _audio.Play("cloth2", .31f);
            }

            _vertical = Mathf.Max(-33, _vertical - 21.3f * dt);
        }

        private void UpdateSteps(CollisionFlags flags, float distance, float dt)
        {
            bool isLanding = (flags & CollisionFlags.Below) != 0;
            _impact = Mathf.MoveTowards(_impact, 0, dt * 4.2f);
            _effort = Mathf.Max(0, _effort - dt);

            if (isLanding && _isGrounded == false && _timeAloft > .18f)
            {
                _impact = Mathf.Clamp01(-_vertical * .104f);
                _audio.Play("Fall", .22f + .47f * _impact);
                _feedback.Hear(Position, _impact * 14);
                _timeAloft = 0;
            }

            _isGrounded = isLanding;
            float target = Mathf.Clamp(distance / Mathf.Max(.001f, dt * BaseSpeed), 0, 1.52f);

            if (isLanding == false)
            {
                _timeAloft += dt;
                target = 0;
            }
            else
            {
                _timeAloft = 0;
                Phase += distance * 2.41f;
                _stepDistance += distance;
            }

            _energy = Mathf.Lerp(_energy, target, 1 - Mathf.Exp(-12 * dt));

            if (_body.IsExhausted && _effort <= 0)
            {
                _audio.Play("Breath", .61f, .96f, Bus.Voice);
                _effort = 3.9f;
            }

            if (_stepDistance < 1.65f)
            {
                return;
            }

            _stepDistance -= 1.65f;
            float radius = 7.4f;

            if (IsRunning)
            {
                radius = 17;
            }
            else if (IsDucked)
            {
                radius = 2.5f;
            }

            _feedback.Hear(Position, radius);
            _step = (_step + 1) % 4;
            _audio.Play("Step" + _step, .068f + radius * .021f, Random.Range(.94f, 1.05f));
        }
    }
}
