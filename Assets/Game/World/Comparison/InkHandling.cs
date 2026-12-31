using UnityEngine;

namespace Landing.World
{
    public class InkHandling
    {
        private Vector4 _elbow;
        private Vector4 _shoulder;
        private Vector2 _grip;
        private Vector2 _support;
        private Vector3 _barrel;
        private Vector3 _hand;
        private Vector3 _magazine;
        private float _utensil;
        private bool _isDrinking;
        private bool _isRaising;
        private bool _isInserting;

        public void Sample(InkFrame frame, InkPiece[] parts, string name, float breath, float bounce)
        {
            _elbow = Vector4.zero;
            _shoulder = Vector4.zero;
            _grip = Vector2.zero;
            _support = Vector2.zero;
            InkPiece item = null;
            InkPiece grip = null;
            InkPiece support = null;
            foreach (InkPiece part in parts)
            {
                switch (part.Name)
                {
                    case "Item":
                        item = part;
                        break;

                    case "Grip":
                        grip = part;
                        break;

                    case "Support":
                        support = part;
                        break;
                }
            }

            _isInserting = frame.IsChangingMagazine;
            _isDrinking = name == "Swallow";
            _isRaising = name == "Raise";
            _utensil = 0;
            _magazine = Vector3.zero;
            float lift = .0018f * breath + .0021f * bounce;
            _barrel = new Vector3(0, lift, 0);
            _hand = _barrel;
            if (item == null)
            {
                return;
            }

            _grip = item.Offset;
            if (grip != null)
            {
                _grip = grip.Offset;
            }

            _support = _grip;
            if (support != null)
            {
                _support = support.Offset;
            }

            if (frame.IsArmed && (frame.IsMoving == false || name.StartsWith("Aim", System.StringComparison.Ordinal)))
            {
                if (_isInserting)
                {
                    Exchange(frame.ReloadPhase, name);
                }
                else if (frame.IsBracing == false)
                {
                    Recoil(frame.ShotAge, name);
                }
            }
            else if (name == "StewScoop" || name == "StewEat" || name == "AidKit2" || name == "AidKit3")
            {
                _utensil = .117f * Mathf.Sin(15 * frame.Seconds);
            }
            else if (_isDrinking)
            {
                _elbow = GetBlend(158, 177, 154, 145);
                _grip = item.Offset + new Vector2(-.045f, .021f);
                _barrel.x = -.0018f;
                _barrel.z = .087f * Mathf.Sin(8 * frame.Seconds);
            }
            else if (_isRaising)
            {
                _shoulder = GetBlend(18, 211, 25, 173);
                _barrel.z = .045f * Mathf.Sin(8 * frame.Seconds);
            }
            else if (frame.IsArmed && frame.IsMoving)
            {
                _barrel.z = .015f * bounce;
            }

            if (name == "WatchRifle" || name == "RifleNear")
            {
                _elbow = GetBlend(130, 202, 144, 249);
            }

            if (name == "RifleSide")
            {
                _elbow = GetBlend(103, 199, 136, 255);
            }

            PoseSupplies(name);
            _hand = GetHeldMotion(_support);
        }

        public Vector4 GetBend(string piece)
        {
            if (_isInserting && piece == "Support" && _elbow.z > 0)
            {
                return Vector4.zero;
            }

            switch (piece)
            {
                case "Sleeve":
                case "Grip":
                    return _shoulder;

                case "Offhand":
                case "Support":
                    return _elbow;

                default:
                    return Vector4.zero;
            }
        }

        public Vector3 GetMotion(InkPiece piece)
        {
            if (_isDrinking && (piece.Name == "Grip" || piece.Name == "Sleeve") ||
                _isRaising && (piece.Name == "Support" || piece.Name == "Offhand"))
            {
                return new Vector3(0, _barrel.y, 0);
            }

            switch (piece.Name)
            {
                case "Support":
                    return _hand;

                case "Magazine":
                    return GetHeldMotion(piece.Offset);

                case "Sleeve":
                    if (_shoulder != Vector4.zero)
                    {
                        return Turn(piece.Offset, _grip, _barrel);
                    }

                    return Reach(piece.Offset, _grip, _barrel);

                case "Offhand":
                    if (_elbow != Vector4.zero)
                    {
                        return GetHeldMotion(piece.Offset);
                    }

                    return Reach(piece.Offset, _support, _hand);

                case "Utensil":
                    return new Vector3(0, _barrel.y, _utensil);

                case "Grip":
                    return _barrel;

                default:
                    return Turn(piece.Offset, _grip, _barrel);
            }
        }

        private void PoseSupplies(string name)
        {
            switch (name)
            {
                case "StewOpen":
                case "StewScoop":
                    _shoulder = GetBlend(15, 189, 47, 166);
                    _elbow = GetBlend(150, 191, 131, 224);
                    break;

                case "StewEat":
                    _shoulder = GetBlend(33, 187, 36, 155);
                    _elbow = GetBlend(147, 195, 129, 222);
                    break;

                case "CheckPills":
                    _shoulder = GetBlend(43, 216, 26, 184);
                    break;

                case "Dispense":
                    _shoulder = GetBlend(14, 197, 45, 196);
                    _elbow = GetBlend(141, 197, 129, 227);
                    break;

                case "Dose":
                    _shoulder = GetBlend(20, 190, 41, 154);
                    _elbow = GetBlend(141, 201, 111, 226);
                    break;

                case "AidKit1":
                    _shoulder = GetBlend(27, 207, 53, 202);
                    break;

                case "AidKit2":
                    _shoulder = GetBlend(31, 208, 54, 194);
                    break;

                case "AidKit3":
                    _shoulder = GetBlend(52, 185, 53, 156);
                    break;
            }
        }

        private void Recoil(float age, string name)
        {
            float kick = Ease(0, .031f, age) - Ease(.033f, .163f, age);
            float settle = Ease(.103f, .151f, age) - Ease(.151f, .269f, age);
            float impulse = kick - .13f * settle;
            if (name == "AimRifle")
            {
                _elbow = GetBlend(155, 188, 184, 150);
                _shoulder = GetBlend(82, 195, 112, 147);
                _barrel += new Vector3(-.0048f, .001f, .042f) * impulse;
            }
            else if (name == "AimRifleSide" || name == "AimRifleFar")
            {
                _elbow = GetBlend(118, 175, 176, 144);
                _shoulder = GetBlend(63, 180, 119, 144);
                _barrel += new Vector3(-.0043f, .001f, .045f) * impulse;
            }
            else if (name == "AimSide" || name == "AimFar")
            {
                _elbow = GetBlend(123, 150, 154, 138);
                _shoulder = GetBlend(78, 157, 151, 145);
                _barrel += new Vector3(-.0038f, .003f, .122f) * impulse;
            }
            else if (name == "Aim")
            {
                _elbow = GetBlend(154, 175, 177, 151);
                _shoulder = GetBlend(90, 138, 146, 138);
                _barrel += new Vector3(-.0038f, .003f, .127f) * impulse;
            }
            else
            {
                _barrel.y += .003f * impulse;
            }
        }

        private void Exchange(float phase, string pose)
        {
            float draw = Ease(.253f, .421f, phase) - Ease(.487f, .647f, phase);
            float seat = Ease(.647f, .688f, phase) - Ease(.705f, .763f, phase);
            _barrel = Vector3.zero;
            if (pose == "Reload")
            {
                _elbow = GetBlend(131, 215, 153, 222);
                _magazine = Vector3.Lerp(new Vector3(-.011f, .022f, .018f), new Vector3(.003f, -.019f, -.062f), draw);
            }
            else if (pose == "ReloadRifle")
            {
                _elbow = GetBlend(117, 170, 142, 204);
                _magazine = Vector3.Lerp(new Vector3(-.023f, .022f, .028f), new Vector3(.009f, -.019f, .079f), draw);
            }
            else
            {
                MoveClip(pose, draw);
            }

            _magazine.y += .004f * seat;
        }

        private void MoveClip(string pose, float draw)
        {
            switch (pose)
            {
                case "ReloadFront":
                    _elbow = GetBlend(144, 186, 128, 191);
                    _magazine = Vector3.Lerp(new Vector3(-.005f, .015f, -.026f),
                        new Vector3(.004f, -.011f, -.024f), draw);
                    break;

                case "ReloadSide":
                    _elbow = GetBlend(99, 208, 126, 201);
                    _magazine = Vector3.Lerp(new Vector3(-.007f, .018f, -.088f),
                        new Vector3(-.002f, -.007f, .023f), draw);
                    break;

                case "ReloadFar":
                    _elbow = GetBlend(112, 213, 147, 205);
                    _magazine = Vector3.Lerp(new Vector3(-.004f, .018f, -.036f),
                        new Vector3(.002f, -.008f, -.011f), draw);
                    break;

                case "ReloadRifleFront":
                    _elbow = GetBlend(155, 194, 139, 203);
                    _magazine = Vector3.Lerp(new Vector3(-.008f, .011f, -.031f),
                        new Vector3(.003f, -.009f, .015f), draw);
                    break;

                case "ReloadRifleSide":
                    _elbow = GetBlend(100, 211, 131, 203);
                    _magazine = Vector3.Lerp(new Vector3(-.011f, .014f, .029f),
                        new Vector3(.006f, -.017f, .031f), draw);
                    break;

                case "ReloadRifleFar":
                    _elbow = GetBlend(118, 206, 154, 216);
                    _magazine = Vector3.Lerp(new Vector3(-.008f, .015f, .024f),
                        new Vector3(.003f, -.008f, .031f), draw);
                    break;
            }
        }

        private Vector4 GetBlend(float startX, float startY, float endX, float endY)
        {
            var elbow = new Vector2(startX, startY);
            Vector2 span = new Vector2(endX, endY) - elbow;
            Vector2 ramp = span * (InkScissors.Height / span.sqrMagnitude);
            return new Vector4(startX / InkScissors.Height, startY / InkScissors.Height, ramp.x, ramp.y);
        }

        private Vector3 GetHeldMotion(Vector2 point)
        {
            Vector2 shift = Turn(point, _support, _magazine);
            Vector3 motion = Turn(point + shift, _grip, _barrel);
            motion += new Vector3(shift.x, shift.y, _magazine.z);
            return motion;
        }

        private Vector3 Reach(Vector2 elbow, Vector2 palm, Vector2 change)
        {
            Vector2 forearm = palm - elbow;
            if (forearm.sqrMagnitude < .0001f)
            {
                return change;
            }

            float angle = Vector2.SignedAngle(forearm, forearm + change) * Mathf.Deg2Rad;
            float turn = Mathf.Clamp(angle, -.26f, .26f);
            Vector2 carried = Turn(palm, elbow, new Vector3(0, 0, turn));
            Vector2 slide = Vector2.ClampMagnitude((change - carried) * .55f, .006f);
            return new Vector3(slide.x, slide.y, turn);
        }

        private Vector3 Turn(Vector2 point, Vector2 pivot, Vector3 movement)
        {
            Vector2 arm = point - pivot;
            Vector2 shift = arm * (Mathf.Cos(movement.z) - 1) + Vector2.Perpendicular(arm) * Mathf.Sin(movement.z);
            return movement + (Vector3)shift;
        }

        private float Ease(float from, float to, float value)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));
        }
    }
}
