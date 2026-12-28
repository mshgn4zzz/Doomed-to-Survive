using UnityEngine;

namespace Landing.World
{
    public class MilaHarness
    {
        private readonly Transform _frame;
        private readonly Transform _gear;
        private readonly Transform _long;
        private readonly Transform _short;
        private readonly Transform _buckle;
        private readonly Transform _loop;
        private readonly Transform _chest;
        private readonly Transform _neck;
        private readonly Transform _side;
        private readonly Transform _hip;
        private readonly Transform _rear;
        private readonly Transform _tail;

        public MilaHarness(PropLibrary props, Transform frame)
        {
            _frame = frame;
            _gear = new GameObject("Mila • harness").transform;
            _gear.SetParent(frame, false);
            Pocket = props.Add("SidePocket", _gear, FieldRig.PartnerLayer);
            Pocket.localScale = Vector3.one * .839f;
            _long = props.Add("SlingStrip", _gear, FieldRig.PartnerLayer);
            _short = props.Add("SlingStrip", _gear, FieldRig.PartnerLayer);
            _buckle = props.Add("SlingHook", _gear, FieldRig.PartnerLayer);
            _loop = props.Add("SlingHook", _gear, FieldRig.PartnerLayer);
            _chest = props.Add("SlingStrip", _gear, FieldRig.PartnerLayer);
            _neck = props.Add("SlingHook", _gear, FieldRig.PartnerLayer);
            _side = props.Add("SlingStrip", _gear, FieldRig.PartnerLayer);
            _hip = props.Add("SlingHook", _gear, FieldRig.PartnerLayer);
            _rear = props.Add("SlingStrip", _gear, FieldRig.PartnerLayer);
            _tail = props.Add("SlingHook", _gear, FieldRig.PartnerLayer);
            SetFront(false);
            Hide();
        }

        public Transform Pocket { get; }
        public bool IsVisible => _gear.gameObject.activeInHierarchy;
        public Vector3 SlingPoint { get; private set; }
        public Quaternion SlingAngle { get; private set; }

        public void Hide()
        {
            if (_gear.gameObject.activeSelf)
            {
                _gear.gameObject.SetActive(false);
            }
        }

        public void Align(Vector3 chest, bool isLow, float sway)
        {
            if (_gear.gameObject.activeSelf == false)
            {
                _gear.gameObject.SetActive(true);
            }

            var belt = new Vector3(.199f, -.401f, -.024f);
            var position = new Vector3(.047f, -.249f, .163f);
            var across = new Vector3(57 + sway * 3, -73, 24 + sway * 2);
            float pitch = 76;
            if (isLow)
            {
                belt = new Vector3(.207f, -.36f, -.159f);
                pitch = 13;
                position = new Vector3(.008f, -.18f, .172f);
                across = new Vector3(16, -71, 23);
            }

            Pocket.SetLocalPositionAndRotation(chest + belt, Quaternion.Euler(pitch, -8, -9));
            SlingAngle = Quaternion.Euler(across);
            SlingPoint = chest + position + new Vector3(-.004f * sway, 0, .009f * sway);
        }

        public void Strap(Vector3 chest, Transform carbine)
        {
            SetFront(false);
            Vector3 collar = chest + new Vector3(-.116f, .029f, .063f);
            Vector3 swivel = carbine.TransformPoint(-.028f, .021f, -.224f);
            Vector3 guard = carbine.TransformPoint(-.041f, .084f, .308f);
            Fit(_short, _loop, _frame.TransformPoint(chest + new Vector3(.114f, .034f, .031f)), swivel);
            Fit(_long, _buckle, _frame.TransformPoint(collar), guard);
        }

        public void WearAcrossBack(Vector3 chest, Vector3 hip, Transform carbine, bool isLow)
        {
            SetFront(true);
            Vector3 shoulder = chest + new Vector3(-.115f, .045f, .016f);
            Vector3 near = chest + new Vector3(-.074f, -.072f, .163f);
            Vector3 far = hip + new Vector3(.135f, .109f, .143f);
            if (isLow)
            {
                near.y -= .024f;
                near.z -= .082f;
                far.z -= .019f;
            }

            Vector3 back = hip + new Vector3(.174f, .081f, -.042f);
            Vector3 ring = carbine.TransformPoint(.01f, .074f, .254f);
            Vector3 swivel = carbine.TransformPoint(.006f, .014f, -.183f);
            Vector3 collar = _frame.TransformPoint(shoulder);
            Vector3 upper = _frame.TransformPoint(near);
            Vector3 lower = _frame.TransformPoint(far);
            Vector3 belt = _frame.TransformPoint(back);
            Fit(_short, _loop, swivel, collar);
            Fit(_side, _hip, collar, upper);
            Fit(_chest, _neck, upper, lower);
            Fit(_long, _buckle, lower, belt);
            Fit(_rear, _tail, belt, ring);
        }

        private void SetFront(bool isVisible)
        {
            if (_chest.gameObject.activeSelf == isVisible)
            {
                return;
            }

            _chest.gameObject.SetActive(isVisible);
            _neck.gameObject.SetActive(isVisible);
            _side.gameObject.SetActive(isVisible);
            _hip.gameObject.SetActive(isVisible);
            _rear.gameObject.SetActive(isVisible);
            _tail.gameObject.SetActive(isVisible);
        }

        private void Fit(Transform strip, Transform hook, Vector3 start, Vector3 end)
        {
            Vector3 delta = end - start;
            float length = Mathf.Max(.0005f, delta.magnitude);
            Vector3 axis = Vector3.ProjectOnPlane(_frame.forward, delta);
            if (axis.sqrMagnitude < .001f)
            {
                axis = Vector3.ProjectOnPlane(_frame.up, delta);
            }

            Quaternion turn = Quaternion.LookRotation(delta, axis);
            strip.SetPositionAndRotation(start, turn);
            strip.localScale = new Vector3(1, 1, length);
            hook.SetPositionAndRotation(end - turn * Vector3.forward * Mathf.Min(.028f, length * .31f), turn);
        }
    }
}
