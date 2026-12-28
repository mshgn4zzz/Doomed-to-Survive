using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaArms
    {
        private bool _isEquipped;
        private bool _isSlideOpen;

        public void SetLoadout(CompanionArms arms)
        {
            _isEquipped = arms.IsCarbineAvailable;
            _isSlideOpen = arms.IsPistolEmpty();
        }

        public void Guard(Vector3 target, bool isCarbine, bool isLow, bool isCalm)
        {
            float shift = Mathf.Sin(_breath * .5f);
            FaceTarget(target, isLow, isCarbine, .025f + shift * .002f, -.009f, .018f, isPassive: isCalm);
            Vector3 at = new Vector3(.028f, -.077f, .353f);
            Vector3 tilt = new Vector3(24, -23, -8);
            if (isCarbine)
            {
                at = new Vector3(.099f, -.017f, .268f);
                tilt = new Vector3(16, -42, -4);
            }

            if (isLow)
            {
                at += new Vector3(0, .086f, .041f);
                tilt.x -= 9;
                tilt.y += 14;
            }

            tilt.y += shift * 3.04f;
            at.y += Mathf.Sin(_breath) * .006f;
            Weapon.SetBore(_base + at, Quaternion.Euler(tilt));
            ResetAccessories(Weapon);
            ShowHands(0, -.086f);
        }

        public void Transition(Vector3 target, bool isArmingCarbine, float phase)
        {
            float toSidearm = phase;
            if (isArmingCarbine)
            {
                toSidearm = 1 - phase;
            }

            float sling = Ramp(toSidearm, 0, .537f);
            float grasp = Ramp(toSidearm, .184f, .412f);
            float draw = Ramp(toSidearm, .384f, .981f);
            float brace = Ramp(toSidearm, .537f, .893f);
            float dip = Mathf.Sin(phase * Mathf.PI);
            float lean = .043f + dip * .026f;
            FaceTarget(target, false, toSidearm < .311f, lean, -.016f - .046f * dip, .016f + .043f * dip);

            Harness.Align(_base, false, Mathf.Sin(_breath) * .48f);
            _pistol.Frame.gameObject.SetActive(true);
            _carbine.Frame.gameObject.SetActive(true);
            _brace.gameObject.SetActive(brace > .586f);
            _cradle.gameObject.SetActive(brace <= .586f);
            _racker.gameObject.SetActive(false);
            _loader.gameObject.SetActive(false);
            ResetAccessories(_carbine);
            ResetAccessories(_pistol);

            Vector3 aim = new Vector3(.078f, .115f, .329f);
            Quaternion rifle = TurnToward(target, aim);
            _carbine.SetBore(_base + aim, rifle);
            Vector3 carry = Vector3.Lerp(_carbine.Frame.localPosition, Harness.SlingPoint, sling);
            carry.z += .048f * Mathf.Sin(sling * Mathf.PI);
            Quaternion hang = Quaternion.Slerp(rifle, Harness.SlingAngle, sling);
            _carbine.Frame.SetLocalPositionAndRotation(carry, hang);
            Harness.Strap(_base, _carbine.Frame);

            Vector3 raised = new Vector3(.018f, .115f, .568f);
            Quaternion fire = TurnToward(target, raised);
            _pistol.SetBore(_base + raised, fire);
            Vector3 pull = Vector3.Lerp(Harness.Pocket.localPosition, _pistol.Frame.localPosition, draw);
            float clear = Mathf.Sin(draw * Mathf.PI);
            pull += clear * new Vector3(.052f, .103f, -.029f);
            Quaternion sidearm = Quaternion.Slerp(Harness.Pocket.localRotation, fire, Ramp(draw, .119f, .857f));
            _pistol.Frame.SetLocalPositionAndRotation(pull, sidearm);
            MoveTrigger(carry, hang, pull, sidearm, grasp, dip);
            MoveSupport(brace, dip);
        }

        private void MoveTrigger(Vector3 carry, Quaternion hang, Vector3 pull, Quaternion raise, float take, float dip)
        {
            Vector3 position = Vector3.Lerp(carry, pull, take);
            position += Vector3.right * (.109f * Mathf.Sin(take * Mathf.PI));
            _trigger.SetLocalPositionAndRotation(position, Quaternion.Slerp(hang, raise, take));
            _trigger.localScale = Vector3.one * Mathf.Lerp(.839f, .82f, take);
            Vector3 grip = _trigger.TransformPoint(.037f, -.031f, -.099f);
            _right.ReachFor(_base + Vector3.right * .127f, grip, .054f + .26f * dip);
        }

        private void MoveSupport(float brace, float dip)
        {
            Transform support = _cradle;
            var socket = new Vector3(-.032f, -.059f, -.092f);

            if (brace > .586f)
            {
                support = _brace;
                socket = new Vector3(-.053f, -.046f, -.091f);
            }

            Vector3 start = _carbine.Frame.TransformPoint(_carbine.Support);
            Vector3 end = _pistol.Frame.TransformPoint(_pistol.Support);
            Vector3 offset = _frame.TransformDirection(-.063f, .092f, .044f) * Mathf.Sin(brace * Mathf.PI);
            Quaternion turn = Quaternion.Slerp(_carbine.Frame.rotation, _pistol.Frame.rotation, brace);
            support.SetPositionAndRotation(Vector3.Lerp(start, end, brace) + offset, turn);
            support.localScale = Vector3.one * Mathf.Lerp(.839f, .82f, brace);
            _left.ReachFor(_base - Vector3.right * .127f, support.TransformPoint(socket), -.063f + .151f * dip);
        }

        private Quaternion TurnToward(Vector3 target, Vector3 line)
        {
            Vector3 axis = _frame.InverseTransformPoint(target) - _base - line;
            axis.z = Mathf.Max(.19f, axis.z);
            axis.y = Mathf.Clamp(axis.y, -axis.z * .737f, axis.z * .934f);
            return Quaternion.LookRotation(axis);
        }

        private void ResetAccessories(MilaFirearm gun)
        {
            gun.Magazine.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            float travel = 0;
            if (gun.IsCarbine == false && _isSlideOpen)
            {
                travel = 1;
            }

            gun.SetSlide(travel);
        }

        private void CarryReserve()
        {
            if (_isEquipped == false)
            {
                Harness.Hide();
                if (_pistol.Frame.gameObject.activeSelf && _carbine.Frame.gameObject.activeSelf)
                {
                    _pistol.Frame.gameObject.SetActive(Weapon.IsCarbine == false);
                    _carbine.Frame.gameObject.SetActive(Weapon.IsCarbine);
                }

                return;
            }

            Harness.Align(_base, _isLow, Mathf.Sin(_breath));
            if (Weapon.IsCarbine)
            {
                if (_pistol.Frame.gameObject.activeSelf == false)
                {
                    _pistol.Frame.gameObject.SetActive(true);
                }

                ResetAccessories(_pistol);
                _pistol.Frame.SetLocalPositionAndRotation(Harness.Pocket.localPosition, Harness.Pocket.localRotation);
            }
            else
            {
                if (_carbine.Frame.gameObject.activeSelf == false)
                {
                    _carbine.Frame.gameObject.SetActive(true);
                }

                ResetAccessories(_carbine);
                _carbine.Frame.SetLocalPositionAndRotation(Harness.SlingPoint, Harness.SlingAngle);
            }

            Harness.Strap(_base, _carbine.Frame);
        }
    }
}
