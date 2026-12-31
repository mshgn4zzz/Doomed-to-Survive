using UnityEngine;

namespace Landing.World
{
    public class BalconyHands
    {
        public const float StrikeTime = 2.968f;
        private readonly Camera _camera;
        private readonly MeshRenderer _fingers;
        private readonly MaterialPropertyBlock _gesture = new MaterialPropertyBlock();
        private readonly Transform _roll;
        private readonly MeshRenderer _ember;
        private readonly Transform _lighter;
        private readonly Transform _fire;
        private readonly Transform _leftCuff;
        private readonly Light _spark;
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
            _ember = props.Add("Ember", _roll, 0, true).GetComponent<MeshRenderer>();
            _lighter = props.Add("StrikeGrip", eye, 0, true);
            _leftCuff = props.Add("HomeSleeve", eye, 0, true);
            _leftCuff.name = "LeftCuff";
            _fire = props.Add("FlintGlow", _lighter, 0, true);
            _gesture.SetVector("_Gesture", new Vector4(0, 1, 0, 0));
            _fire.GetComponent<MeshRenderer>().SetPropertyBlock(_gesture);
            _spark = new GameObject("Strike").AddComponent<Light>();
            _spark.transform.SetParent(_lighter, false);
            _spark.transform.localPosition = new Vector3(.002f, .015f, -.009f);
            _spark.range = .28f;
            _spark.color = new Color(1, .458f, .126f);
            _spark.enabled = false;
            _sleeve = props.Add("HomeSleeve", eye, 0, true);
            _reach = props.Add("HaltPalm", eye, 0, true);
            _reach.localScale = new Vector3(-1, 1, 1);
            _smoke = new GameObject("Air from the rail").AddComponent<SpriteRenderer>();
            _smoke.sprite = art.Get("Smoke");
            _smoke.transform.SetParent(eye, false);
            _smoke.enabled = false;
            Pack.gameObject.SetActive(false);
            _roll.gameObject.SetActive(false);
            _lighter.gameObject.SetActive(false);
            _leftCuff.gameObject.SetActive(false);
            _reach.gameObject.SetActive(false);
            _sleeve.gameObject.SetActive(false);
        }

        public Transform Pack { get; }
        public bool IsStriking => _spark.enabled;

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
            var position = new Vector3(.186f - .043f * lift - .025f * check + .094f * leave,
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
            if (time < 2.12f || time >= 4.65f)
            {
                Rest();
                return;
            }

            Choose(_roll);
            float raise = Ease(time, 2.12f, 2.8f);
            float inhale = Ease(time, 3.24f, 3.65f);
            float lower = Ease(time, 3.77f, 4.21f);
            float release = Ease(time, 4.23f, 4.65f);
            Vector3 position = Vector3.Lerp(new Vector3(.195f, -.34f, .384f),
                new Vector3(.052f, -.061f, .261f), raise);
            position += new Vector3(-.028f, .001f, -.15f) * inhale;
            position += new Vector3(.093f, -.027f, .191f) * lower;
            position += new Vector3(.047f, -.244f, .067f) * release;
            var angle = new Vector3(12 - 17 * raise + 8 * lower, -22 + 37 * raise + 24 * inhale - 32 * lower,
                -19 + 10 * raise + 6 * lower);
            Pose(position, angle, new Vector3(.083f, -.053f, -.038f), false);
            Vector3 tip = GetTip();
            Strike(time, tip);

            float glow = Ease(time, StrikeTime, StrikeTime + .21f);
            _gesture.SetVector("_Gesture", new Vector4(0, glow, 0, 0));
            _ember.SetPropertyBlock(_gesture);
            float drift = Ease(time, 3.79f, 4.64f);
            _smoke.enabled = drift > 0;
            _smoke.color = new Color(.86f, .87f, .92f, .267f * Mathf.Sin(Mathf.PI * drift));
            float rise = .071f + .072f * drift;
            _smoke.transform.localPosition = tip + new Vector3(-drift * .016f, rise * .49f + .18f * release, 0);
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

            _lighter.gameObject.SetActive(false);
            _leftCuff.gameObject.SetActive(false);
            _spark.enabled = false;
            _pose.gameObject.SetActive(false);
            _sleeve.gameObject.SetActive(false);
            _smoke.enabled = false;
            _pose = null;
        }

        private Vector3 GetTip()
        {
            return _roll.localPosition + _roll.localRotation * new Vector3(-.0528f, -.0006f, .0233f);
        }

        private void Strike(float time, Vector3 tip)
        {
            bool isRaised = time >= 2.45f && time < 3.74f;
            _lighter.gameObject.SetActive(isRaised);
            _leftCuff.gameObject.SetActive(isRaised);

            if (isRaised == false)
            {
                _spark.enabled = false;
                return;
            }

            float lift = Ease(time, 2.45f, 2.97f);
            float pull = Ease(time, 3.22f, 3.74f);
            float flick = Ease(time, StrikeTime - .127f, StrikeTime);
            var grip = new Vector3(-.172f, -.343f, .371f);
            Vector3 nozzle = new Vector3(tip.x - .001f, tip.y - .012f, tip.z + .002f);
            nozzle.z = Mathf.Max(.287f, nozzle.z);
            Vector3 point = Vector3.Lerp(grip, nozzle, lift - pull);
            point.y -= .008f * Mathf.Sin(flick * Mathf.PI);
            Quaternion spin = Quaternion.Euler(7 + pull * 16, -24 + 14 * lift, 14 - 19 * lift + 6 * flick);
            _lighter.SetLocalPositionAndRotation(point, spin);
            Vector3 joint = point + spin * new Vector3(-.063f, -.084f, -.029f);
            AlignCuff(_leftCuff, joint, -.303f);
            float light = Ease(time, StrikeTime, StrikeTime + .052f) - Ease(time, 3.24f, 3.338f);
            float flutter = 1 + .16f * Mathf.Sin(time * 61);
            _spark.enabled = light > 0;
            _spark.intensity = .091f * light * flutter;
            _fire.gameObject.SetActive(light > 0);
            _fire.localScale = new Vector3(1, light * flutter, 1);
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

            AlignCuff(_sleeve, joint, side * aspect);
        }

        private void AlignCuff(Transform cuff, Vector3 joint, float side)
        {
            var elbow = new Vector3(side, -.309f, .042f);
            Vector3 aim = joint - elbow;
            cuff.SetLocalPositionAndRotation(joint, Quaternion.LookRotation(aim, Vector3.up));
            cuff.localScale = new Vector3(1, 1, Mathf.Max(1, aim.magnitude / .296f));
        }

        private float Ease(float time, float start, float end)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));
        }
    }
}
