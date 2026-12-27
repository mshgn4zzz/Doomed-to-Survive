using Landing.Application;
using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPawn
    {
        private const float JumpDuration = .64f;
        private readonly Expedition _session;
        private readonly FieldRig _rig;
        private readonly SoundTimer _voice;
        private Vector3 _restFacing;
        private readonly string[] _sprint = { "Sprint1", "Sprint2", "Sprint3", "Sprint4" };
        private readonly string[] _creep = { "Sneak1", "Sneak2", "Sneak3", "Sneak4" };
        private float _jumpTime;
        private float _lift;
        private float _hurt;
        private float _duck;
        private float _lastStep;
        private bool _isFacingLeft;
        private bool _isProfile;
        private bool _isFast;

        public MilaPawn(WalkSurface floor, FieldRig rig, ArtLibrary art, Expedition session, SoundTimer voice)
        {
            _session = session;
            _rig = rig;
            _voice = voice;
            Actor = new Walker("Mila", FieldRig.PartnerLayer, rig.PartnerSpawn, 1.77f, .314f, floor, art, "Idle");
            Actor.Ink.ObserveFrom(rig.Camera.transform);
        }

        public Walker Actor { get; }
        public Vector3 Position => Actor.Position;
        public float HurtTime => _hurt;
        public bool IsCrouching { get; private set; }
        public bool IsJumping { get; private set; }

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
            _restFacing = Vector3.zero;
            Actor.Ink.Views.Reset();
            _hurt = 0;
            IsCrouching = false;
            _duck = 0;
            Actor.Stop();
        }

        public void Advance(float dt)
        {
            Actor.Advance(dt);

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

            if (Actor.IsMoving && Actor.Phase - _lastStep > 1.46f)
            {
                _lastStep = Actor.Phase;
                _voice.Step(Position);
            }
        }

        public void Show(string frame, Vector3 lookAt, bool isCrouching = false)
        {
            IsCrouching = isCrouching;
            Vector3 movement = Actor.Velocity;

            if (movement.sqrMagnitude < .12f || frame == "Aim")
            {
                movement = lookAt - Position;
            }

            Transform camera = _rig.Camera.transform;
            Vector3 eye = camera.position - Position;
            eye.y = 0;
            Vector3 right = Vector3.Cross(eye.normalized, Vector3.up);
            float slide = Vector3.Dot(movement.normalized, right);

            // Choose a heading when she stops. Circling a stationary companion
            // must reveal her profile and back, even when her target is the player.
            bool holding = frame == "Ready" && (_session.Activity == Plan.Guard || _session.Activity == Plan.MoveTo);
            if (Actor.IsMoving || (!holding && frame != "Idle" && frame != "Smile" && !isCrouching))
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
                Actor.SetHeight(.95f);
                Actor.Ink.Show("Down", false, .62f);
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

            if (frame == "Reload" && isCarbine)
            {
                Actor.SetHeight(1.75f);
                Actor.Ink.Show("ReloadRifle", _isFacingLeft);
                return;
            }

            if (frame == "Push" || frame == "Drink" || frame == "Reload" || frame == "Give")
            {
                Actor.SetHeight(1.75f);
                Actor.Ink.Show(frame, frame != "Give" && _isFacingLeft);
                return;
            }

            Actor.SetHeight(1.75f - .46f * _duck);

            if (Actor.IsMoving && frame != "Aim")
            {
                ShowStep(slide, camera);
                return;
            }

            if (isCrouching)
            {
                if (frame == "Aim" && isCarbine)
                {
                    Actor.Ink.Show("KneelRifle", _isFacingLeft, .746f);
                }
                else if (frame == "Aim")
                {
                    Actor.Ink.Show("Kneel", _isFacingLeft, .746f);
                }
                else
                {
                    Actor.Ink.ShowDirection(Actor.Ink.Views.Crouch, _restFacing, camera.position, .646f);
                }

                return;
            }

            if (frame == "Idle" || frame == "Smile")
            {
                Actor.Ink.ShowDirection(Actor.Ink.Views.Standing, _restFacing, camera.position, 1, frame);
                return;
            }

            if (frame == "Ready")
            {
                string[] row = Actor.Ink.Views.Pistol;
                if (isCarbine)
                {
                    row = Actor.Ink.Views.Rifle;
                }

                if (holding)
                {
                    movement = _restFacing;
                }

                Actor.Ink.ShowDirection(row, movement, camera.position);
                return;
            }

            if (isCarbine && frame == "Aim")
            {
                frame = "AimRifle";
            }

            bool isProfile = frame == "Aim" || frame == "AimRifle" || frame == "Side";
            Actor.Ink.Show(frame, isProfile && _isFacingLeft);
        }

        private void Land()
        {
            IsJumping = false;
            _jumpTime = 0;
            _lift = 0;
            Actor.Body.center = Vector3.up * (Actor.Body.height * .5f);
            Actor.Ink.Pivot.localPosition = Vector3.zero;
        }

        private void ShowStep(float slide, Transform camera)
        {
            float speed = Actor.Velocity.sqrMagnitude;
            _isFast = speed > 16 || _isFast && speed > 11;
            _isProfile = Mathf.Abs(slide) > .53f || _isProfile && Mathf.Abs(slide) > .32f;
            float cadence = 2.71f;

            if (_isFast)
            {
                cadence = 1.94f;
            }

            int step = Mathf.FloorToInt(Actor.Phase * cadence) % Actor.Ink.Views.Walking.Length;

            if (IsCrouching)
            {
                Actor.Ink.Show(_creep[step], _isFacingLeft, .736f);
                return;
            }

            if (_isFast && _isProfile)
            {
                Actor.Ink.Show(_sprint[step], _isFacingLeft, .91f);
                return;
            }

            Actor.Ink.ShowDirection(Actor.Ink.Views.Walking[step], Actor.Velocity, camera.position, .982f);
        }
    }
}
