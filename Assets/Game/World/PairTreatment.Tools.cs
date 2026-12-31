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
            _tablet.gameObject.SetActive(item == Item.Tablets && _phase >= .454f && _phase <= .781f);
            _ribbon.gameObject.SetActive(isWrapping && _phase >= .328f && _phase < .724f);
            _wrap.gameObject.SetActive(isWrapping && _phase >= .356f);
            _lock.gameObject.SetActive(isDressing && _phase >= .648f);
            Tool = _roll;
            float press = Ramp(.198f, .367f) * (1 - Ramp(.716f, .958f));
            var axis = Quaternion.LookRotation(_wrist - _elbow);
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
        }

        private Vector3 GetStart()
        {
            if (_isPatient)
            {
                return _eye.position + _frame.TransformDirection(-.134f, -.421f, -.359f);
            }

            return _wrist + _frame.TransformDirection(.088f, -.045f, .03f);
        }

        private void WrapArm(Quaternion axis, float reach, Vector3 start)
        {
            float turn = Ramp(.307f, .676f);
            float finish = Ramp(.647f, .733f);
            float radius = .093f;
            float scale = .641f;
            float size = .82f;

            if (_isPatient)
            {
                radius = .104f;
                scale = .489f;
                size = 1;
            }

            Tool.localScale = Vector3.one * size;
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
            _ribbon.localScale = new Vector3(.87f * size, 1, span.magnitude);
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
                grip -= _frame.right * .057f;
            }

            Quaternion spin = _frame.rotation * Quaternion.Euler(3, 188, -17);
            _toolGrip.SetPositionAndRotation(grip, spin);
            _working.Reach(_toolGrip, new Vector3(.119f, -.046f, -.067f), .866f);
        }
    }
}
