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
            Pocket.localScale = new Vector3(1.1f, 1.078f, 1.068f) * MilaStowage.PistolScale;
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

        public void Hide()
        {
            if (_gear.gameObject.activeSelf)
            {
                _gear.gameObject.SetActive(false);
            }
        }

        public void Align(Vector3 chest, bool isLow)
        {
            if (_gear.gameObject.activeSelf == false)
            {
                _gear.gameObject.SetActive(true);
            }

            var belt = new Vector3(.199f, -.401f, -.024f);
            float pitch = 76;
            if (isLow)
            {
                belt = new Vector3(.207f, -.36f, -.159f);
                pitch = 13;
            }

            Pocket.SetLocalPositionAndRotation(chest + belt, Quaternion.Euler(pitch, -8, -9));
        }

        public void SetSling(bool isVisible)
        {
            _short.gameObject.SetActive(isVisible);
            _loop.gameObject.SetActive(isVisible);
            _long.gameObject.SetActive(isVisible);
            _buckle.gameObject.SetActive(isVisible);
            SetFront(isVisible);
        }

        public void WearAcrossBack(Vector3 chest, Vector3 hip, Transform carbine, bool isLow, float tension = 1)
        {
            Vector3 shoulder = chest + new Vector3(-.115f, .07f, -.014f);
            Vector3 near = chest + new Vector3(-.074f, -.072f, .097f);
            Vector3 far = hip + new Vector3(.083f, .184f, .103f);
            if (isLow)
            {
                near.y -= .024f;
                near.z = .081f;
                far.z = .124f;
            }

            Vector3 back = hip + new Vector3(.096f, .189f, -.042f);
            Vector3 ring = carbine.TransformPoint(.01f, .074f, .254f);
            Vector3 swivel = carbine.TransformPoint(.006f, .014f, -.183f);
            Vector3 collar = _frame.TransformPoint(shoulder);
            Vector3 upper = _frame.TransformPoint(near);
            Vector3 lower = _frame.TransformPoint(far);
            Vector3 belt = _frame.TransformPoint(back);
            if (tension < 1)
            {
                float grip = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.123f, .773f, tension));
                float shoulderTurn = Mathf.Min(1, tension * 1.523f);
                float flip = Mathf.Sin(shoulderTurn * Mathf.PI);
                Vector3 raise = _frame.forward * (-.057f * flip) + Vector3.up * (.124f * flip);
                Vector3 loose = Vector3.down * (.061f * Mathf.Sin(Mathf.PI * tension));
                collar = Vector3.Lerp(Vector3.Lerp(swivel, ring, .166f), collar, shoulderTurn) + raise;
                upper = Vector3.Lerp(Vector3.Lerp(swivel, ring, .321f), upper, grip) + loose * .752f;
                lower = Vector3.Lerp(Vector3.Lerp(swivel, ring, .569f), lower, tension) + loose;
                belt = Vector3.Lerp(Vector3.Lerp(swivel, ring, .822f), belt, tension) + loose * .637f;
                Vector3 shoulderGap = carbine.right * (1 - Mathf.SmoothStep(0, 1, tension * 1.65f));
                collar += shoulderGap * .077f;
                upper += shoulderGap * .117f;
                lower += shoulderGap * .108f;
                belt += shoulderGap * .095f;
                Vector3 buckle = carbine.InverseTransformPoint(belt);
                float rise = Mathf.InverseLerp(.112f, .036f, buckle.x);
                float round = Mathf.InverseLerp(.028f, -.072f, buckle.y);
                buckle.z += Mathf.Max(0, .282f - buckle.z) * rise * round;
                belt = carbine.TransformPoint(buckle);
            }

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
