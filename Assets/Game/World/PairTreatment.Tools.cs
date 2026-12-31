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
            if (item != Item.Tablets)
            {
                _tablet.gameObject.SetActive(false);
            }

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

            return _ready;
        }

        private void WrapArm(Quaternion axis, float reach, Vector3 start)
        {
            float turn = Ramp(.307f, .676f);
            float finish = Ramp(.647f, .733f);
            float radius = .088f;
            float scale = .789f;
            float size = .81f;

            if (_isPatient)
            {
                radius = .089f;
                scale = .431f;
                size = .941f;
            }

            float edge = 1 - .681f * turn;
            Tool.localScale = new Vector3(size, size * edge, size * edge);
            float angle = -Mathf.PI * 2 * turn + .83f;
            radius -= .017f * turn;
            var spiral = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0);
            float length = Mathf.Min(.097f, Vector3.Distance(_wrist, _elbow) * .667f);
            Vector3 axisPoint = _wrist - axis * Vector3.forward * (.013f + length * .631f * turn);
            Contact = axisPoint + axis * spiral * radius;
            Contact = Vector3.Lerp(Contact, axisPoint + axis * new Vector3(.053f, radius * .59f, 0), finish);
            Quaternion spin = axis * Quaternion.Euler(0, 90, 0) * Quaternion.Euler(353 * turn, 0, 0);
            Tool.SetPositionAndRotation(Vector3.Lerp(start, Contact, reach), spin);
            Vector3 at = _wrist - axis * Vector3.forward * .009f;
            _wrap.SetPositionAndRotation(at, axis);
            float width = length / .076f;
            _wrap.localScale = new Vector3(scale, scale, width * (.417f + .583f * turn));
            _lock.SetPositionAndRotation(at, axis);
            _lock.localScale = new Vector3(scale, scale, width * .937f);
            Vector3 lead = axis * spiral;
            Vector3 root = axisPoint + lead * (.068f * scale);
            float thickness = .034f * size * edge;
            Vector3 span = Tool.position - lead * thickness - root;
            var aim = Quaternion.LookRotation(span, axis * Vector3.forward);
            _ribbon.SetPositionAndRotation(root, aim * Quaternion.Euler(0, 0, 90));
            _ribbon.localScale = new Vector3(.87f * size, 1, span.magnitude);
        }

        private void OfferDose(Quaternion axis, float reach, Vector3 start)
        {
            Tool = _case;
            Tool.localScale = Vector3.one * .753f;
            if (_isPatient)
            {
                OfferPill(axis, start);
                return;
            }

            _tablet.gameObject.SetActive(_phase >= .383f && _phase <= .839f);
            float tap = Ramp(.297f, .423f) * (1 - Ramp(.449f, .546f));
            Contact = _wrist + axis * new Vector3(.029f, .083f, .053f);
            Quaternion spin = axis * Quaternion.Euler(-28 - tap * 34, 24, 12);
            Tool.SetPositionAndRotation(Vector3.Lerp(start, Contact, reach), spin);
            Vector3 palm = RaiseDose();
            _tablet.SetPositionAndRotation(Vector3.Lerp(Contact, palm, Ramp(.383f, .517f)), _glove.rotation);
        }

        private Vector3 RaiseDose()
        {
            float lift = Ramp(.54f, .837f);
            float lower = Ramp(.839f, .959f);
            var grip = new Vector3(.009f, -.039f, .08f);
            Quaternion spin = _eye.rotation * Quaternion.Euler(-22, 118, 144);
            Vector3 target = _eye.TransformPoint(.007f - .125f * lower, -.08f - .296f * lower, .133f + .184f * lower);
            target -= spin * grip * _glove.localScale.x;
            Vector3 hand = Vector3.Lerp(_glove.position, target, lift);
            hand += _eye.right * (-.056f * Mathf.Sin(Mathf.PI * lift));
            Quaternion angle = Quaternion.Slerp(_glove.rotation, spin, lift);
            _glove.SetPositionAndRotation(hand, angle);
            _support.OfferWrist(_glove);
            return _glove.TransformPoint(grip);
        }

        private void OfferPill(Quaternion axis, Vector3 start)
        {
            float tap = Ramp(.249f, .321f) * (1 - Ramp(.348f, .421f));
            float reach = Ramp(.106f, .27f) * (1 - .24f * Ramp(.343f, .487f)) * (1 - Ramp(.674f, .922f));
            Contact = _wrist + axis * new Vector3(.021f, .059f, .026f);
            Quaternion spin = axis * Quaternion.Euler(-28 - tap * 17, -19, 13);
            Vector3 draw = -_frame.right * (.152f * Ramp(.333f, .481f) * (1 - Ramp(.667f, .906f)));
            Tool.SetPositionAndRotation(Vector3.Lerp(start, Contact, reach) + draw, spin);
            _tablet.gameObject.SetActive(_phase >= .31f && _phase <= .65f);
            Quaternion tilt = _frame.rotation * Quaternion.Euler(10, 0, 27);
            _tablet.SetPositionAndRotation(Vector3.Lerp(Contact, _ready, Ramp(.31f, .397f)), tilt);
        }

        private void ApplyKit(Quaternion axis, float reach, Vector3 start)
        {
            Tool = _vial;
            float press = Ramp(.471f, .632f) * (1 - Ramp(.722f, .801f));
            float depth = .048f;
            if (_isPatient)
            {
                depth = .031f;
            }

            Tool.localScale = Vector3.one * .963f;
            Vector3 normal = (axis * Vector3.up + _frame.forward * .315f).normalized;
            Vector3 touch = _wrist - axis * Vector3.forward * .027f + normal * depth;
            Quaternion spin = Quaternion.LookRotation(-normal, axis * Vector3.forward);
            Contact = touch + normal * (.052f + .025f * (1 - press));
            Tool.SetPositionAndRotation(Vector3.Lerp(start, Contact, reach), spin);
        }

        private void GuideGlove(bool isWrapping)
        {
            Vector3 grip = Tool.position;
            if (isWrapping)
            {
                grip -= _frame.right * .02f;
            }

            Quaternion spin = _frame.rotation * Quaternion.Euler(3, 188, -17);
            _toolGrip.SetPositionAndRotation(grip, spin);
            _working.Reach(_toolGrip, new Vector3(.119f, -.046f, -.067f), .866f);
        }
    }
}
