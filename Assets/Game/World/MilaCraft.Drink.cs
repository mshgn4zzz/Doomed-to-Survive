using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaCraft
    {
        public bool CanDrink(ItemUse use)
        {
            return _isReadyToDrink && IsVisible && use.Item == Item.Water && use.IsAutomatic;
        }

        public void Drink(ItemUse use, Transform stage, Vector3 eye, Vector3 mouth)
        {
            _phase = use.Phase;
            _frame.SetPositionAndRotation(stage.position, stage.rotation);
            _raw.gameObject.SetActive(false);
            _pour.gameObject.SetActive(false);
            float sip = Step(.339f, .569f) * (1 - Step(.686f, .794f));
            float swallow = Step(.586f, .628f) * (1 - Step(.659f, .706f));
            float lift = Step(.052f, .374f);
            var rest = GetSeat(0) - Vector3.up * FilterHeight;
            var grab = new Vector3(.047f, .027f, -.202f);
            Quaternion spin = Quaternion.Euler(0, 22 - lift * 16, -lift * 3);
            Vector3 point = Vector3.Lerp(rest, grab, lift);
            Vector3 rim = point + spin * (Vector3.up * .136f);
            float nod = -.007f + .014f * sip - .006f * swallow;
            Vector3 lips = Vector3.MoveTowards(stage.InverseTransformPoint(mouth) +
                Vector3.up * (nod - .004f), eye, .076f);
            Quaternion tip = Quaternion.Euler(72 + 7 * swallow, -33, -4);
            spin = Quaternion.Slerp(spin, tip, sip);
            Vector3 centre = Vector3.Lerp(rim, lips, sip) - spin * (Vector3.up * .136f);
            centre -= Vector3.forward * (.023f * Mathf.Sin(Mathf.PI * sip));
            _leftTuck = Mathf.InverseLerp(.774f, .993f, _phase);
            centre = GetPocketPosition(centre, 1, _leftTuck);
            _bottle.SetLocalPositionAndRotation(centre, spin);
            Vector3 socket = new Vector3(.009f * lift, .04f - .069f * lift, -.003f);
            var grasp = new WristPose(GripDrawing.Fist, centre + spin * socket, 33 + 29 * sip, .045f);
            Left = GetPocketGrip(grasp, 1, _leftTuck);
            LiftFilter(point + Vector3.up * FilterHeight);
            Spread = .116f + .153f * lift;
            FollowTools(rim, _phase, 1 - .95f * sip, lift);
            Head = new Vector3(0, nod, -.011f - .073f * sip);
            IsBlinking = _phase > .579f && _phase < .698f;
            Feeling = Mood.Relieved;
        }

        private void LiftFilter(Vector3 seat)
        {
            float grab = Step(0, .144f);
            float lift = Step(.147f, .228f);
            float clear = Step(.198f, .332f);
            float lower = Step(.196f, .453f);
            Vector3 centre = seat + Vector3.up * (.087f * lift);
            centre.x = Mathf.Lerp(centre.x, -.083f, clear);
            centre.y = Mathf.Lerp(centre.y, -.082f, lower);
            centre.z -= .044f * Mathf.Sin(Mathf.PI * lower);
            _rightTuck = Mathf.InverseLerp(.365f, .573f, _phase);
            centre = GetPocketPosition(centre, -1, _rightTuck);
            _filter.gameObject.SetActive(_rightTuck < .92f);
            float turn = Step(.193f, .433f);
            Quaternion spin = Quaternion.Euler(12 * turn, 340 - 132 * turn, 12 * lower);
            _filter.SetLocalPositionAndRotation(centre, spin);
            Vector3 grip = _frame.InverseTransformPoint(_filter.TransformPoint(-.111f, .026f, 0));
            var handle = new WristPose(GripDrawing.Pinch, grip, 26, .022f);
            var rest = GetPocketGrip(handle, -1, 1);
            Right = rest.MoveTo(GetPocketGrip(handle, -1, _rightTuck), grab);
        }
    }
}
