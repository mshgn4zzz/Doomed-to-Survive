using UnityEngine;

namespace Landing.World
{
    public class InkMotion
    {
        private readonly InkHandling _handling = new InkHandling();
        private ParcelAct _exchange;
        private float _breath;
        private float _step;
        private float _bounce;
        private float _swing;
        private float _tail;
        private float _arm;
        private float _farArm;
        private bool _isSeparated;
        private bool _isLeading;
        private bool _isNearTail;
        private bool _isArmed;
        private bool _isPushing;
        private bool _isRearFoot;
        private bool _isLow;

        public void Sample(InkFrame frame, Vector4 stride, bool isFlipped, string name,
            InkPiece[] parts)
        {
            _exchange = frame.Exchange;
            _breath = Mathf.Sin(frame.Seconds * Mathf.PI * .5f);
            _step = 0;
            _bounce = 0;
            _swing = 0;
            _isSeparated = frame.IsSeparated;
            _isArmed = frame.IsArmed;
            if (stride.y > 0)
            {
                float phase = stride.x * Mathf.PI * .5f;
                _step = Mathf.Sin(phase - .3f);
                _bounce = Mathf.Sin(2 * phase - .4f);
                _swing = Mathf.Sin(phase);
                if (isFlipped)
                {
                    _step *= -1;
                    _swing *= -1;
                }
            }

            if (_isSeparated)
            {
                _isPushing = name == "Push";
                _isLow = name == "LowSide";
                _isRearFoot = name == "LowFar";
                _isLeading = GetCentre(parts, "Arm") > GetCentre(parts, "FarArm");
                _isNearTail = GetCentre(parts, "Tail") > 0;
                return;
            }

            SetArms(frame, name);
            _handling.Sample(frame, parts, name, _breath, _bounce);
        }

        public Vector4 GetBend(string name)
        {
            if (_isSeparated)
            {
                return Vector4.zero;
            }

            if (_exchange != null && name == "Head")
            {
                return new Vector4(0, .254f, 0, -17f);
            }

            return _handling.GetBend(name);
        }

        public Vector3 GetChange(InkPiece piece)
        {
            string name = piece.Name;
            if (_isSeparated)
            {
                return GetOffset(piece);
            }

            if (_exchange != null)
            {
                switch (name)
                {
                    case "Head":
                        return _exchange.Head;

                    case "Tail":
                        return new Vector3(0, 0, _exchange.Tail);

                    default:
                        return Vector3.zero;
                }
            }

            switch (name)
            {
                case "Head":
                    return new Vector3(0, .0015f * _breath - .0021f * _bounce, -.023f * _step - .016f * _breath);

                case "Tail":
                    return new Vector3(0, 0, _tail);

                case "Arm":
                    return new Vector3(0, 0, _arm);

                case "FarArm":
                    return new Vector3(0, 0, _farArm);

                case "Utensil":
                case "Magazine":
                case "Item":
                case "Grip":
                case "Support":
                case "Sleeve":
                case "Offhand":
                    return _handling.GetMotion(piece);

                default:
                    return Vector3.zero;
            }
        }

        private void SetArms(InkFrame frame, string name)
        {
            _tail = -.089f * _step + .055f * _breath;
            _arm = -.033f * _swing - .006f * _breath;
            _farArm = -_arm;
            if (frame.IsCrouching)
            {
                _arm *= .19f;
                _farArm *= .19f;
            }
            else if (name == "Far1" && frame.IsRunning == false)
            {
                _arm = -.014f;
                _farArm = -.103f + .118f * _swing;
            }
            else if (name == "Far2" || name == "Far4" || name == "Near2" || name == "Near4" ||
                name == "Sprint2" || name == "Sprint4" || name == "Walk4" || name == "Walk2")
            {
                _tail *= .24f;
                _arm *= .169f;
                _farArm *= .169f;
            }
        }

        private float GetCentre(InkPiece[] parts, string name)
        {
            foreach (InkPiece part in parts)
            {
                if (part.Name == name)
                {
                    return part.Offset.x + part.Drawing.bounds.center.x;
                }
            }

            return 0;
        }

        private Vector3 GetOffset(InkPiece piece)
        {
            Vector2 centre = piece.Offset + (Vector2)piece.Drawing.bounds.center;
            switch (piece.Name)
            {
                case "Head":
                    return new Vector3(0, .092f);

                case "Arm":
                case "FarArm":
                    if (_isPushing)
                    {
                        float rise = .096f;
                        if (piece.Name == "FarArm")
                        {
                            rise = -.102f;
                        }

                        return new Vector3(.198f, rise);
                    }

                    if ((piece.Name == "Arm") == _isLeading)
                    {
                        return new Vector3(.209f, .104f);
                    }

                    return new Vector3(-.209f, .104f);

                case "Sleeve":
                case "Grip":
                    return new Vector3(-.242f, .064f);

                case "Offhand":
                case "Support":
                    return new Vector3(.229f, -.041f);

                case "Leg":
                case "FarLeg":
                    if (_isLow)
                    {
                        if (piece.Name == "Leg")
                        {
                            return new Vector3(-.263f, 0);
                        }

                        return new Vector3(.263f, 0);
                    }

                    if ((piece.Name == "Leg") == _isRearFoot)
                    {
                        return new Vector3(.096f, 0);
                    }

                    return new Vector3(-.096f, 0);

                case "Shorts":
                    return new Vector3(0, .025f);

                case "Tail":
                    if (_isLow)
                    {
                        return new Vector3(-.182f, .059f);
                    }

                    if (_isNearTail && _isArmed == false)
                    {
                        return new Vector3(.309f - centre.x, -.051f);
                    }

                    return new Vector3(-.309f - centre.x, -.051f);

                case "Magazine":
                    return new Vector3(.465f - centre.x, .534f - centre.y);

                case "Utensil":
                    return new Vector3(.429f - centre.x, .627f - centre.y);

                case "Item":
                    if (_isArmed)
                    {
                        return new Vector3(.323f - centre.x, .776f - centre.y);
                    }

                    return new Vector3(.293f - centre.x, .764f - centre.y);

                case "Jersey":
                case "Torso":
                    return new Vector3(0, .058f);

                default:
                    return Vector3.zero;
            }
        }
    }
}
