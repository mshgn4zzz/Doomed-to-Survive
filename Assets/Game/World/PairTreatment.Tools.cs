using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class PairTreatment
    {
        private void SetTool(Item item)
        {
            bool isDressing = item == Item.Dressing;
            bool isWrapping = item == Item.Bandage || isDressing;
            _roll.gameObject.SetActive(item == Item.Bandage);
            _dressing.gameObject.SetActive(isDressing);
            _vial.gameObject.SetActive(item == Item.Medkit);
            _case.gameObject.SetActive(item == Item.Tablets);
            float swallow = .781f;
            if (_isSelfCare)
            {
                swallow = .651f;
            }

            _tablet.gameObject.SetActive(item == Item.Tablets && _phase >= .454f && _phase <= swallow);
            _ribbon.gameObject.SetActive(isWrapping && _phase >= .328f && _phase < .724f);
            _wrap.gameObject.SetActive(isWrapping && _phase >= .356f);
            _lock.gameObject.SetActive(isDressing && _phase >= .648f);
            _pinch.gameObject.SetActive(_isPatient == false && isWrapping == false);
            _clasp.gameObject.SetActive(_isPatient == false && isWrapping);
            Tool = _roll;
            float press = Ramp(.198f, .367f) * (1 - Ramp(.716f, .958f));
            var axis = Quaternion.LookRotation(_wrist - _elbow);
            if (_isSelfCare && item == Item.Tablets)
            {
                axis = _offhand.rotation;
                press = Ramp(.152f, .336f) * (1 - Ramp(.455f, .561f));
            }
            Vector3 from = GetStart();

            if (isWrapping)
            {
                if (isDressing)
                {
                    Tool = _dressing;
                }

                WrapArm(axis, press, from);
            }
            else if (item == Item.Tablets)
            {
                OfferDose(axis, press, from);
            }
            else
            {
                ApplyKit(axis, press, from);
            }

            if (_isPatient)
            {
                GuideGlove(isWrapping);
            }
            else
            {
                GuideFingers(isWrapping);
            }
        }

        private Vector3 GetStart()
        {
            if (_isPatient)
            {
                return _eye.position + _frame.TransformDirection(-.134f, -.421f, -.359f);
            }

            if (_isSelfCare)
            {
                return _frame.TransformPoint(_chest + new Vector3(.133f, -.302f, .224f));
            }

            return _frame.TransformPoint(_chest + new Vector3(.187f, -.224f, .221f));
        }

        private void WrapArm(Quaternion axis, float reach, Vector3 start)
        {
            float turn = Ramp(.307f, .676f);
            float finish = Ramp(.647f, .733f);
            float radius = .122f;
            float scale = .838f;

            if (_isSelfCare)
            {
                radius = .091f;
                scale = .489f;
            }
            else if (_isPatient)
            {
                radius = .104f;
                scale = .489f;
            }

            float angle = -Mathf.PI * 2 * turn + .83f;
            var spiral = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0);
            Vector3 axisPoint = _wrist - axis * Vector3.forward * (.012f + .063f * turn);
            Contact = axisPoint + axis * spiral * radius;
            Contact = Vector3.Lerp(Contact, axisPoint + axis * new Vector3(.053f, radius * .59f, 0), finish);
            Quaternion spin = axis * Quaternion.Euler(0, 90, 0);
            Tool.SetPositionAndRotation(Vector3.Lerp(start, Contact, reach), spin);
            Vector3 at = _wrist - axis * Vector3.forward * .009f;
            _wrap.SetPositionAndRotation(at, axis);
            _wrap.localScale = new Vector3(scale, scale, .26f + .981f * turn);
            _lock.SetPositionAndRotation(at, axis);
            _lock.localScale = new Vector3(scale, scale, 1.12f);
            Vector3 lead = axis * spiral;
            Vector3 root = axisPoint + lead * (.068f * scale);
            Vector3 span = Tool.position - root;
            var aim = Quaternion.LookRotation(span, axis * Vector3.forward);
            _ribbon.SetPositionAndRotation(root, aim * Quaternion.Euler(0, 0, 90));
            _ribbon.localScale = new Vector3(.87f, 1, span.magnitude);
        }

        private void OfferDose(Quaternion axis, float reach, Vector3 start)
        {
            Tool = _case;
            float tap = Ramp(.361f, .484f) * (1 - Ramp(.51f, .604f));
            Contact = _wrist + axis * new Vector3(.042f, .117f, .053f);
            Quaternion spin = axis * Quaternion.Euler(-28 - tap * 34, 24, 12);
            Tool.SetPositionAndRotation(Vector3.Lerp(start, Contact, reach), spin);
            Vector3 palm = _wrist + axis * new Vector3(.003f, .037f, .055f);
            float fall = Ramp(.45f, .572f);

            if (_isSelfCare)
            {
                fall = Ramp(.436f, .498f);
                palm = _wrist + axis * new Vector3(.002f, .017f, .086f);
            }

            _tablet.SetPositionAndRotation(Vector3.Lerp(Contact, palm, fall), axis);
        }

        private void ApplyKit(Quaternion axis, float reach, Vector3 start)
        {
            Tool = _vial;
            float press = Ramp(.471f, .632f) * (1 - Ramp(.722f, .801f));
            Contact = _wrist + axis * new Vector3(.036f, .156f - .054f * press, -.038f);
            Quaternion spin = axis * Quaternion.Euler(57 + press * 18, -21, 0);
            Tool.SetPositionAndRotation(Vector3.Lerp(start, Contact, reach), spin);
        }

        private void GuideGlove(bool isWrapping)
        {
            Vector3 grip = Tool.position;
            if (isWrapping)
            {
                grip -= _frame.right * .029f;
            }

            Quaternion spin = _frame.rotation * Quaternion.Euler(3, 188, -17);
            _toolGrip.SetPositionAndRotation(grip, spin);
            _toolGrip.localScale = Vector3.one * .866f;
            Vector3 pivot = _toolGrip.TransformPoint(.119f, -.046f, -.067f);
            BindSleeve(_working, pivot, GetElbow(false));
        }

        private void GuideFingers(bool isWrapping)
        {
            Transform hand = _pinch;
            var socket = new Vector3(.092f, -.032f, -.066f);
            float size = 1;

            if (isWrapping)
            {
                hand = _clasp;
                socket = new Vector3(.055f, -.024f, -.067f);
                size = .829f;
            }

            Quaternion spin = _frame.rotation * Quaternion.Euler(12, -9, 14);
            hand.SetPositionAndRotation(Tool.position, spin);
            hand.localScale = Vector3.one * size;
            _right.ReachFor(_chest + Vector3.right * .127f, hand.TransformPoint(socket), -.18f);
        }
    }
}
