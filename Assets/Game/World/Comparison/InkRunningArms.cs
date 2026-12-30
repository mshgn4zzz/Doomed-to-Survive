using UnityEngine;

namespace Landing.World
{
    public class InkRunningArms
    {
        private readonly InkMount _arm;
        private readonly InkMount _opposite;
        private InkSwing _near;
        private InkSwing _far;
        private bool _isProfile;
        private bool _isFast;
        private bool _isReversed;

        public InkRunningArms(ArtLibrary art, InkPatterns patterns)
        {
            _arm = new InkMount(art, patterns, "Arm");
            _opposite = new InkMount(art, patterns, "Arm");
        }

        public bool CanReplace(bool isRunning, PaperActor ink)
        {
            _isFast = isRunning;
            _isReversed = ink.Current == "Far1";
            if (_isFast)
            {
                _isProfile = ink.Current == "Sprint1";
                if (_isReversed == false && _isProfile == false && ink.Current != "Near1")
                {
                    return false;
                }

                int step = Mathf.FloorToInt(ink.Stride.x + MilaGait.ArmLead);
                if (ink.Views.IsMirrored)
                {
                    step += 2;
                }

                SetSwing(step % 4);
                return true;
            }

            _near = new InkSwing("Near1", 0);
            _far = new InkSwing("Far4", 0);
            return _isReversed;
        }

        public bool IsRear(string name)
        {
            if (_isReversed)
            {
                return name == "Arm";
            }

            return name == "FarArm";
        }

        public Sprite Attach(MaterialPropertyBlock properties, bool isRear, bool isRelief)
        {
            Vector2 ratio = Vector2.one;
            if (_isFast)
            {
                ratio = new Vector2(.76f, .839f);
                if (_isProfile)
                {
                    ratio = Vector2.one;
                    if (isRear)
                    {
                        ratio *= .986f;
                    }
                }
            }

            if (isRear)
            {
                return _opposite.Attach(properties, _far.Source, false, isRelief, size: ratio, isPrecise: _isFast);
            }

            return _arm.Attach(properties, _near.Source, false, isRelief, size: ratio, isPrecise: _isFast);
        }

        public Vector3 GetChange(Vector3 motion, bool isRear)
        {
            InkSwing swing = _near;
            if (isRear)
            {
                swing = _far;
            }

            if (_isFast && motion.x != 0)
            {
                motion.x += Mathf.Sign(motion.x) * .082f;
            }

            motion += (Vector3)swing.Adjustment;
            motion.z += swing.Turn;
            return motion;
        }

        private InkSwing GetSideSwing(int step)
        {
            switch (step)
            {
                case 0:
                    return new InkSwing("Sprint2", .991f);

                case 1:
                    return new InkSwing("Sprint2", .152f);

                case 2:
                    return new InkSwing("Sprint1", .048f);

                default:
                    return new InkSwing("Sprint1", .685f);
            }
        }

        private void SetSwing(int step)
        {
            if (_isProfile)
            {
                _near = GetSideSwing(step);
                InkSwing far = GetSideSwing((step + 2) % 4);
                _far = new InkSwing(far.Source, far.Turn, new Vector2(-53, -41));
                return;
            }

            Vector2 close = new Vector2(6, 0);
            Vector2 back = new Vector2(-11, -22);
            if (_isReversed)
            {
                close = new Vector2(-5, -4);
                back = new Vector2(4, -7);
            }

            switch (step)
            {
                case 0:
                    _near = new InkSwing("Sprint2", 1.183f, close);
                    _far = new InkSwing("Sprint1", .06f, back);
                    break;

                case 1:
                    _near = new InkSwing("Sprint2", .33f, close);
                    _far = new InkSwing("Sprint1", .725f, back);
                    break;

                case 2:
                    _near = new InkSwing("Sprint1", .06f, close);
                    _far = new InkSwing("Sprint2", 1.183f, back);
                    break;

                default:
                    _near = new InkSwing("Sprint1", .725f, close);
                    _far = new InkSwing("Sprint2", .33f, back);
                    break;
            }
        }
    }
}
