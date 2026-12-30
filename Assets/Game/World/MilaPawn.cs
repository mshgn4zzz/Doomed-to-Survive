using System;
using Landing.Application;
using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPawn : IDisposable
    {
        private const float JumpDuration = .64f;
        private readonly Expedition _session;
        private readonly FieldRig _rig;
        private readonly SoundTimer _voice;
        private readonly MilaGait _gait;
        private readonly MilaLayers _layers;
        private float _layerTime;
        private Vector3 _restFacing;
        private float _jumpTime;
        private float _lift;
        private float _hurt;
        private float _duck;
        private float _distance;
        private bool _isFacingLeft;

        public MilaPawn(WalkSurface floor, FieldRig rig, ArtLibrary art, Expedition session, SoundTimer voice,
            PropLibrary props, PlayerAssist assist)
        {
            _session = session;
            Assist = assist;
            _rig = rig;
            _voice = voice;
            Actor = new Walker("Mila", FieldRig.PartnerLayer, rig.PartnerSpawn, 1.77f, .314f, floor, art, "Idle");
            Poses = new MilaPoses(props, Actor.Ink, rig.Camera.transform);
            _gait = new MilaGait(Actor.Ink);
            _layers = new MilaLayers(Actor.Ink, art);
            Carry = new MilaStowage(props, Actor.Ink, Poses, session.PartnerArms);
            Actor.Ink.ObserveFrom(rig.Camera.transform);
        }

        public Walker Actor { get; }
        public PlayerAssist Assist { get; }
        public MilaPoses Poses { get; }
        public MilaStowage Carry { get; }
        public Vector3 Position => Actor.Position;
        public float HurtTime => _hurt;
        public bool IsCrouching { get; private set; }
        public bool IsJumping { get; private set; }
        public int Footfalls => _gait.Contacts;
        public bool IsLayered => _layers.IsEnabled;

        public void ToggleLayers()
        {
            _layers.SetEnabled(_layers.IsEnabled == false);
        }

        public void AlignDrawing(float delta)
        {
            Carry.Align();
            if (_layers.IsEnabled == false)
            {
                return;
            }

            _layerTime += delta;
            var frame = new InkFrame(Actor.Ink, Poses, _layerTime, true);
            _layers.Draw(frame, _rig.Camera.transform.position);
        }

        public void Dispose()
        {
            _layers.Dispose();
        }

        public Vector3 GetFeet()
        {
            return Position + Vector3.up * _lift;
        }

        public bool TryJump()
        {
            if (IsJumping || _session.Mila.Body.Stun > 0 || _session.Mila.Body.TryExert(13) == false)
            {
                return false;
            }

            IsCrouching = false;
            IsJumping = true;
            _jumpTime = 0;
            return true;
        }

        public void ShowJump()
        {
            float phase = _jumpTime / JumpDuration;
            string pose = "Spring";
            float height = .95f;

            if (phase > .72f)
            {
                pose = "Land";
                height = .886f;
            }
            else if (phase > .21f)
            {
                pose = "Tuck";
                height = .732f;
            }

            _lift = 4 * phase * (1 - phase) * .94f;
            Actor.SetHeight(1.77f * height);
            Actor.Body.center = Vector3.up * (Actor.Body.height * .5f + _lift);
            Actor.Ink.Pivot.localPosition = Vector3.up * _lift;
            Actor.Ink.Show(pose, _isFacingLeft, height);
        }

        public Vector3 GetChest()
        {
            if (_session.Mila.Body.IsDown)
            {
                return Position + Vector3.up * .634f;
            }

            if (_isUnrolling && Actor.Ink.Current == "Camp")
            {
                return Position + Actor.Body.center;
            }

            return GetFeet() + Vector3.up * Mathf.Min(1.24f - .42f * _duck, Actor.Body.height * .73f);
        }

        public bool TryDamage(float damage, float stun, float poison, float bleed)
        {
            if (_session.Mila.Body.Hurt(damage, stun, poison, bleed) == false)
            {
                return false;
            }

            _hurt = 2.67f;
            Actor.Ink.Flash();
            return true;
        }

        public void Reset()
        {
            Land();
            _isUnrolling = false;
            Actor.Ink.Flinch(Vector4.zero);
            _restFacing = Vector3.zero;
            Actor.Ink.Views.Reset();
            _gait.Reset();
            Poses.Reset();
            _distance = Actor.Phase;
            _hurt = 0;
            IsCrouching = false;
            _duck = 0;
            Actor.Stop();
        }

        public void Advance(float dt)
        {
            Actor.Advance(dt);
            Poses.Advance(dt);
            if (_session.MilaUse.IsCamping == false)
            {
                _isUnrolling = false;
            }

            if (IsJumping)
            {
                _jumpTime += dt;

                if (_jumpTime >= JumpDuration || _session.Mila.Body.IsDown)
                {
                    Land();
                }
            }

            _hurt = Mathf.Max(0, _hurt - dt);
            float demand = 0;

            if (IsCrouching)
            {
                demand = 1;
            }

            _duck = Mathf.MoveTowards(_duck, demand, dt * 6.1f);

            float travelled = Actor.Phase - _distance;
            _distance = Actor.Phase;

            if (IsJumping || Actor.IsMoving == false)
            {
                _gait.Settle(dt);
            }
            else if (_gait.Advance(travelled, Actor.Velocity.sqrMagnitude, IsCrouching))
            {
                _voice.Step(Position, IsCrouching, _gait.IsFast);
            }
        }

        public void Aim(Vector3 target, bool isLow, float readiness)
        {
            _restFacing = Vector3.zero;
            IsCrouching = isLow;
            float height = 1.75f;

            if (isLow)
            {
                height = 1.246f;
            }

            Actor.SetHeight(height);
            bool isCarbine = _session.PartnerArms.IsCarbineEquipped();
            if (Actor.IsMoving)
            {
                var stride = _gait.GetStride(Actor.Velocity, target - Position, isLow);
                Poses.Aim(target, isLow, isCarbine, readiness, stride, _gait.Pace);
                return;
            }

            Poses.Aim(target, isLow, isCarbine, readiness, GetStoppingStep(isLow), _gait.Pace);
        }

        public void ChangeWeapon(Vector3 target, float phase)
        {
            IsCrouching = false;
            _restFacing = Vector3.zero;
            Actor.SetHeight(1.75f);
            Poses.Transition(target, _session.PartnerArms.IsCarbineEquipped(), phase);
        }

        public void Defend(Vector3 direction, float phase)
        {
            IsCrouching = false;
            _restFacing = Vector3.zero;
            Actor.SetHeight(1.75f);
            Poses.Defend(Position + direction * 2, _session.PartnerArms.IsCarbineEquipped(), phase);
        }

        public void Reload(Vector3 target, float phase, bool isDry = true)
        {
            _restFacing = Vector3.zero;
            float height = 1.75f;

            if (IsCrouching)
            {
                height = 1.246f;
            }

            Actor.SetHeight(height);
            Poses.Reload(target, IsCrouching, _session.PartnerArms.IsCarbineEquipped(), phase, isDry);
        }

        public void Show(string frame, Vector3 lookAt, bool isCrouching = false)
        {
            IsCrouching = isCrouching;
            Vector3 movement = Actor.Velocity;

            if (movement.sqrMagnitude < .12f)
            {
                movement = lookAt - Position;
            }

            Transform camera = _rig.Camera.transform;
            Vector3 eye = camera.position - Position;
            eye.y = 0;
            Vector3 right = Vector3.Cross(eye.normalized, Vector3.up);
            float slide = Vector3.Dot(movement.normalized, right);

            bool isHolding = frame == "Ready" && (_session.Activity == Plan.Guard || _session.Activity == Plan.MoveTo);
            bool isTurning = isHolding == false && frame != "Idle" && frame != "Smile" && isCrouching == false;

            if (Actor.IsMoving || isTurning)
            {
                _restFacing = Vector3.zero;
            }
            else if (_restFacing == Vector3.zero)
            {
                _restFacing = Vector3.ProjectOnPlane(lookAt - Position, Vector3.up).normalized;
                if (_restFacing == Vector3.zero)
                {
                    _restFacing = eye.normalized;
                }
            }

            if (Mathf.Abs(slide) > .09f)
            {
                _isFacingLeft = slide < 0;
            }

            if (_session.Mila.Body.IsDown || frame == "Down")
            {
                float elapsed = _session.Mila.Body.DownSeconds;
                Actor.SetHeight(.95f);
                if (elapsed < .103f)
                {
                    Actor.Ink.Show("Alarm", _isFacingLeft, .963f);
                }
                else if (elapsed < .24f)
                {
                    Actor.Ink.Show("LowFront", false, .747f);
                }
                else
                {
                    Actor.Ink.Show("Down", false, .62f);
                }

                return;
            }

            if (frame == "Sleep")
            {
                Actor.SetHeight(1.09f);
                Actor.Ink.Show(frame, false, .663f);
                return;
            }

            if (frame == "Care" || frame == "Scavenge")
            {
                Actor.SetHeight(1.19f);
                Actor.Ink.Show(frame, frame == "Scavenge" && _isFacingLeft, .729f);
                return;
            }

            bool isCarbine = _session.PartnerArms.IsCarbineEquipped();

            if (frame == "Push" || frame == "Drink" || frame == "Give")
            {
                Actor.SetHeight(1.75f);
                Actor.Ink.Show(frame, frame != "Give" && _isFacingLeft);
                return;
            }

            float lowHeight = 1.14f;

            if (Actor.IsMoving)
            {
                lowHeight = 1.29f;
            }

            Actor.SetHeight(Mathf.Lerp(1.75f, lowHeight, _duck));

            if (Actor.IsMoving)
            {
                _gait.Show(Actor.Velocity, camera.position, _layers.IsEnabled);
                return;
            }

            if (frame == "Ready")
            {
                if (isHolding)
                {
                    movement = _restFacing;
                }

                Vector4 step = GetStoppingStep(isCrouching);
                Poses.Guard(Position + movement, isCarbine, isCrouching, isHolding, step, _gait.Pace);
                return;
            }

            if (_gait.IsFinishingStep() && Actor.Ink.Stance.w == 0 && (frame == "Idle" || frame == "Smile"))
            {
                _gait.Show(Actor.Ink.Heading, camera.position, _layers.IsEnabled);
                return;
            }

            if (isCrouching)
            {
                Actor.Ink.ShowDirection(Actor.Ink.Views.Crouch, _restFacing, camera.position, .646f);
                return;
            }

            if (frame == "Idle" || frame == "Smile")
            {
                Actor.Ink.ShowDirection(Actor.Ink.Views.Standing, _restFacing, camera.position, 1, frame);
                return;
            }

            Actor.Ink.Show(frame, frame == "Side" && _isFacingLeft);
        }

        private Vector4 GetStoppingStep(bool isLow)
        {
            Vector4 stride = Actor.Ink.Stride;
            if (_gait.IsFinishingStep() && isLow == (stride.y == 3))
            {
                return stride;
            }

            return Vector4.zero;
        }

        private void Land()
        {
            IsJumping = false;
            _jumpTime = 0;
            _lift = 0;
            Actor.Body.center = Vector3.up * (Actor.Body.height * .5f);
            Actor.Ink.Pivot.localPosition = Vector3.zero;
        }
    }
}
