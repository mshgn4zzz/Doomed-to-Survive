using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public class MilaPawn
    {
        private readonly Expedition _session;
        private readonly FieldRig _rig;
        private readonly SoundTimer _voice;
        private readonly string[] _steps = { "Walk1", "Walk2", "Walk3", "Walk4" };
        private readonly string[] _approach = { "Front1", "Front2", "Front3", "Front4" };
        private readonly string[] _depart = { "Away1", "Away2", "Away3", "Away4" };
        private readonly string[] _sprint = { "Sprint1", "Sprint2", "Sprint3", "Sprint4" };
        private readonly string[] _creep = { "Sneak1", "Sneak2", "Sneak3", "Sneak4" };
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
        }

        public Walker Actor { get; }
        public Vector3 Position => Actor.Position;
        public float HurtTime => _hurt;
        public bool IsCrouching { get; private set; }

        public Vector3 GetChest()
        {
            if (_session.Mila.Body.IsDown)
            {
                return Position + Vector3.up * .634f;
            }

            return Position + Vector3.up * Mathf.Min(1.24f - .42f * _duck, Actor.Body.height * .73f);
        }

        public bool TryDamage(float damage, float web, float poison, float bleed)
        {
            if (_session.Mila.Body.Hurt(damage, web, poison, bleed) == false)
            {
                return false;
            }

            _hurt = 2.67f;
            Actor.Ink.Flash();
            return true;
        }

        public void Reset()
        {
            _hurt = 0;
            IsCrouching = false;
            _duck = 0;
            Actor.Stop();
        }

        public void Advance(float dt)
        {
            Actor.Advance(dt);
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
            float slide = Vector3.Dot(movement.normalized, camera.right);

            if (Mathf.Abs(slide) > .09f)
            {
                _isFacingLeft = slide < 0;
            }

            if (_session.Mila.Body.IsDown || frame == "Down")
            {
                Actor.SetHeight(.95f);
                Actor.Ink.Show("Down", _isFacingLeft, .616f);
                return;
            }

            if (frame == "Sleep")
            {
                Actor.SetHeight(1.09f);
                Actor.Ink.Show(frame, _isFacingLeft, .663f);
                return;
            }

            if (frame == "Care" || frame == "Scavenge")
            {
                Actor.SetHeight(1.19f);
                Actor.Ink.Show(frame, _isFacingLeft, .715f);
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
                Actor.Ink.Show(frame, _isFacingLeft);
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
                    Actor.Ink.Show("Crouch", _isFacingLeft, .71f);
                }

                return;
            }

            if (isCarbine && frame == "Ready")
            {
                frame = "WatchRifle";
            }
            else if (isCarbine && frame == "Aim")
            {
                frame = "AimRifle";
            }

            Actor.Ink.Show(frame, _isFacingLeft);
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

            int step = Mathf.FloorToInt(Actor.Phase * cadence) % _steps.Length;

            if (IsCrouching)
            {
                Actor.Ink.Show(_creep[step], _isFacingLeft, .736f);
                return;
            }

            if (_isProfile == false)
            {
                string[] cycle = _approach;

                if (Vector3.Dot(camera.forward, Actor.Velocity) > 0)
                {
                    cycle = _depart;
                }

                Actor.Ink.Show(cycle[step], false, .965f);
                return;
            }

            if (_isFast)
            {
                Actor.Ink.Show(_sprint[step], _isFacingLeft, .91f);
                return;
            }

            Actor.Ink.Show(_steps[step], _isFacingLeft);
        }
    }
}
