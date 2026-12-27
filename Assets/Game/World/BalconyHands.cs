using UnityEngine;

namespace Landing.World
{
    public class BalconyHands
    {
        private readonly Camera _camera;
        private readonly MeshRenderer _fingers;
        private readonly MaterialPropertyBlock _gesture = new MaterialPropertyBlock();
        private readonly Transform _roll;
        private readonly Transform _lid;
        private readonly Transform _sleeve;
        private readonly Transform _reach;
        private readonly SpriteRenderer _smoke;
        private Transform _pose;

        public BalconyHands(BalconyRig rig, PropLibrary props, ArtLibrary art)
        {
            _camera = rig.Camera;
            Transform eye = _camera.transform;
            props.Expose(.928f);
            Pack = props.Add("HomePack", eye, 0, true);
            _fingers = props.Add("HomeGrip", Pack, 0, true).GetComponent<MeshRenderer>();
            _lid = props.Add("HomeLid", Pack, 0, true);
            _lid.localPosition = new Vector3(0, .022f, .012f);
            _roll = props.Add("SmokeGrip", eye, 0, true);
            _gesture.SetVector("_Gesture", new Vector4(0, 1, 0, 0));
            props.Add("Ember", _roll, 0, true).GetComponent<MeshRenderer>().SetPropertyBlock(_gesture);
            _sleeve = props.Add("HomeSleeve", eye, 0, true);
            _reach = props.Add("HaltPalm", eye, 0, true);
            _reach.localScale = new Vector3(-1, 1, 1);
            _smoke = new GameObject("Air from the rail").AddComponent<SpriteRenderer>();
            _smoke.sprite = art.Get("Smoke");
            _smoke.transform.SetParent(eye, false);
            _smoke.enabled = false;
            Pack.gameObject.SetActive(false);
            _roll.gameObject.SetActive(false);
            _reach.gameObject.SetActive(false);
            _sleeve.gameObject.SetActive(false);
        }

        public Transform Pack { get; }

        public void LiftPack(float time)
        {
            if (time < .36f)
            {
                Rest();
                return;
            }

            Choose(Pack);
            float lift = Ease(time, .38f, 1.36f);
            float check = Ease(time, 1.32f, 1.74f);
            float leave = Ease(time, 1.94f, 2.5f);
            float arc = Mathf.Sin(lift * Mathf.PI);
            var position = new Vector3(.186f - .078f * lift - .025f * check + .094f * leave,
                -.244f + .184f * lift + .024f * check - .181f * leave,
                .432f - .072f * lift - .04f * check + arc * .024f);
            var angle = new Vector3(38 - lift * 30 + 15 * check, 35 - lift * 21 - check * 12,
                -19 + lift * 27 - leave * 35 + check * 6);
            Pose(position, angle, new Vector3(.061f, -.065f, -.031f), false);
            float thumb = Ease(time, .885f, 1.317f) - Ease(time, 1.398f, 1.681f);
            _gesture.SetVector("_Gesture", new Vector4(thumb, 0, 0, 0));
            _fingers.SetPropertyBlock(_gesture);
            float open = Ease(time, 1.238f, 1.446f);
            float shut = Ease(time, 1.876f, 2.054f);
            _lid.localRotation = Quaternion.Euler(105 * (open - shut), 0, 0);
        }

        public void Smoke(float time)
        {
            if (time >= 2.16f)
            {
                Rest();
                return;
            }

            Choose(_roll);
            float lower = Ease(time, .049f, .918f);
            float fall = Ease(time, 1.334f, 2.15f);
            float wrist = Mathf.Sin(lower * Mathf.PI);
            var position = new Vector3(.045f + lower * .072f + .045f * fall,
                -.123f + .062f * lower - .185f * fall + .047f * wrist,
                .215f + .126f * lower + .047f * fall);
            var angle = new Vector3(-3 + 9 * lower - 7 * fall,
                -14 + 19 * lower + 8 * fall, -21 + 19 * lower - 6 * wrist);
            Pose(position, angle, new Vector3(.083f, -.053f, -.038f), false);
            Vector3 ember = _roll.localPosition + _roll.localRotation * new Vector3(-.0454f, -.0012f, .0182f);
            float drift = Ease(time, .211f, 1.948f);
            _smoke.enabled = true;
            _smoke.color = new Color(.86f, .87f, .92f, .267f * Mathf.Sin(Mathf.PI * drift));
            float rise = .071f + .072f * drift;
            _smoke.transform.localPosition = ember + new Vector3(-drift * .016f, rise * .49f + .035f * fall, 0);
            _smoke.transform.localScale = Vector3.one * rise;
            _smoke.transform.localRotation = Quaternion.Euler(0, 0, 4 + drift * 10);
        }

        public void Reach(float time)
        {
            if (time < 3.09f || time > 4.875f)
            {
                Rest();
                return;
            }

            Choose(_reach);
            float lift = Ease(time, 3.133f, 3.613f);
            float settle = Ease(time, 3.632f, 4.076f);
            float lower = Ease(time, 4.23f, 4.856f);
            float shake = .0025f * Mathf.Sin(43 * time);
            var position = new Vector3(-.227f + .067f * lift - .044f * lower + shake,
                -.315f + .197f * lift - .027f * settle - .192f * lower + shake,
                .363f + .107f * lift - .041f * settle);
            var angle = new Vector3(39 - 20 * lift, 47 - 18 * lift - 3 * settle,
                -32 + 11 * lift + 6 * settle - 17 * lower);
            Pose(position, angle, new Vector3(0, -.064f, -.045f), true);
        }

        public void Rest()
        {
            if (_pose == null)
            {
                return;
            }

            _pose.gameObject.SetActive(false);
            _sleeve.gameObject.SetActive(false);
            _smoke.enabled = false;
            _pose = null;
        }

        private void Choose(Transform pose)
        {
            if (_pose == pose)
            {
                return;
            }

            Rest();
            _pose = pose;
            _pose.gameObject.SetActive(true);
            _sleeve.gameObject.SetActive(true);
        }

        private void Pose(Vector3 position, Vector3 angle, Vector3 wrist, bool isLeft)
        {
            float aspect = Mathf.Min(1, _camera.aspect * .642f);
            position.x *= aspect;
            Quaternion rotation = Quaternion.Euler(angle);
            _pose.SetLocalPositionAndRotation(position, rotation);
            Vector3 joint = position + rotation * wrist;
            float side = .318f;

            if (isLeft)
            {
                side = -side;
            }

            var elbow = new Vector3(side * aspect, -.309f, .042f);
            Vector3 aim = joint - elbow;
            _sleeve.SetLocalPositionAndRotation(joint, Quaternion.LookRotation(aim, Vector3.up));
            _sleeve.localScale = new Vector3(1, 1, Mathf.Max(1, aim.magnitude / .296f));
        }

        private float Ease(float time, float start, float end)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));
        }
    }
}
