using UnityEngine;

namespace Landing.World
{
    public class MilaBedding : IHandAction
    {
        private readonly Transform _rig;
        private readonly Transform _roll;
        private readonly Transform _straps;
        private readonly Transform _mat;
        private readonly Transform _hand;
        private readonly Transform _hold;
        private readonly MilaArm _right;
        private readonly MilaArm _left;

        public MilaBedding(PropLibrary props, Transform frame, MilaArm right, MilaArm left)
        {
            _rig = new GameObject("Mila • bedroll").transform;
            _rig.SetParent(frame, false);
            _right = right;
            _left = left;
            _roll = props.Add("SleepingRoll", _rig, FieldRig.PartnerLayer);
            _straps = props.Add("RollStraps", _rig, FieldRig.PartnerLayer);
            _mat = props.Add("BedSheet", _rig, FieldRig.PartnerLayer);
            _hand = props.Add("MilaPinch", _rig, FieldRig.PartnerLayer);
            _hold = props.Add("MilaOpen", _rig, FieldRig.PartnerLayer);
            _hold.localScale = new Vector3(-1, 1, 1);
            Hide();
        }

        public bool IsVisible => _rig.gameObject.activeInHierarchy;
        public bool IsUnfastened => _straps.gameObject.activeInHierarchy == false;
        public Transform Roll => _roll;
        public Transform Sheet => _mat;

        public void Hide()
        {
            _rig.gameObject.SetActive(false);
        }

        public void Place(Vector3 chest, float phase, float length)
        {
            _rig.gameObject.SetActive(true);
            float open = Ramp(phase, .051f, .34f);
            float carry = Ramp(phase, .248f, .589f);
            float stretch = Ramp(phase, .53f, .937f);
            float letGo = Ramp(phase, .525f, .721f);
            float scale = 1.516f;
            float radius = Mathf.Lerp(.129f, .039f, stretch);
            var held = new Vector3(.003f, -.153f, .252f);
            var ground = new Vector3(0, .074f + radius, .511f);
            ground.z += length * stretch;
            Vector3 at = Vector3.Lerp(chest + held, ground, carry);
            at.y += Mathf.Sin(carry * Mathf.PI) * .043f;
            Quaternion angle = Quaternion.Euler(-14 + carry * 26 + stretch * 694, 0, (1 - carry) * 5);
            _roll.SetLocalPositionAndRotation(at, angle);
            _roll.localScale = new Vector3(scale, radius / .085f, radius / .085f);
            _straps.gameObject.SetActive(open < .963f);
            Vector3 offset = new Vector3(.039f, .024f, .006f) * open;
            _straps.SetLocalPositionAndRotation(at + offset, angle * Quaternion.Euler(17 * open, 6 * open, 9 * open));
            _straps.localScale = Vector3.one * (scale + .096f * open);

            _mat.gameObject.SetActive(stretch > .007f);
            Vector3 head = new Vector3(0, .022f, .451f);
            _mat.SetLocalPositionAndRotation(head, Quaternion.identity);
            _mat.localScale = new Vector3(scale, 1.406f, Mathf.Max(.001f, (at.z - head.z) / .634f));
            var buckle = new Vector3(.151f + .043f * open, .043f, -.116f);
            Vector3 grip = Vector3.Lerp(at + buckle, new Vector3(.161f, .268f, .452f), letGo);
            grip.y += .093f * open * (1 - carry);
            Quaternion spin = Quaternion.Euler(11 - 36 * open + 71 * carry, -13, -43 + 41 * carry);
            _hand.SetLocalPositionAndRotation(grip, spin);
            Vector3 wrist = _hand.TransformPoint(.086f, -.033f, -.069f);
            _right.ReachFor(chest + Vector3.right * .119f, wrist, -.233f);

            Vector3 delta = Vector3.Lerp(new Vector3(-.172f, -.122f, -.052f),
                new Vector3(-.173f, .027f, -.087f), carry);
            Vector3 hold = Vector3.Lerp(at + delta, new Vector3(-.153f, .268f, .513f), letGo);
            hold.y += .053f * letGo;
            _hold.SetLocalPositionAndRotation(hold, Quaternion.Euler(-8 + 34 * carry, 19, 138 * carry));
            _left.ReachFor(chest - Vector3.right * .119f, _hold.position, -.105f);
        }

        private float Ramp(float phase, float start, float end)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, phase));
        }
    }
}
