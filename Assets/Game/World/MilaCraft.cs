using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class MilaCraft : IHandAction
    {
        private readonly Transform _frame;
        private readonly Transform _raw;
        private readonly Transform _filter;
        private readonly Transform _bottle;
        private readonly Transform _pour;
        private float _phase;

        public MilaCraft(PropLibrary props, Transform frame)
        {
            _frame = new GameObject("Mila • field repairs").transform;
            _frame.SetParent(frame, false);
            _raw = props.Add("PipeWater", _frame, FieldRig.PartnerLayer);
            _bottle = props.Add("WaterBottle", _frame, FieldRig.PartnerLayer);
            _pour = props.Add("PourStream", _frame, FieldRig.PartnerLayer);
            _filter = props.Add("DrinkingFilter", _frame, FieldRig.PartnerLayer);
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public bool IsPouring => _pour.gameObject.activeInHierarchy;
        public Vector3 Outlet => _pour.position;
        public Vector3 Grip => _raw.TransformPoint(0, -.044f, 0);
        public Vector3 Mouth => _raw.TransformPoint(0, .132f, 0);
        public Vector3 End => _pour.TransformPoint(0, 1, 0);
        public Vector3 Funnel => _filter.TransformPoint(0, .025f, 0);

        public void Hide()
        {
            _frame.gameObject.SetActive(false);
        }

        public void Show(FieldCraft craft, PaperActor ink)
        {
            _phase = craft.Phase;
            _frame.gameObject.SetActive(true);
            bool isWater = craft.Plan.Result == Item.Water;
            _raw.gameObject.SetActive(isWater);
            _bottle.gameObject.SetActive(isWater);
            _filter.gameObject.SetActive(isWater || craft.Plan.Result == Item.Filter);
            if (isWater)
            {
                Vector3 rim = ink.GetPalm(-.069f, .546f, .157f);
                Vector3 grip = ink.GetPalm(.071f, .541f, .169f);
                if (ink.Current == "PourWatch")
                {
                    grip = ink.GetPalm(.023f, .681f, .148f);
                }
                else if (ink.Current == "PourTilt")
                {
                    grip = ink.GetPalm(.026f, .692f, .154f);
                }

                Pour(rim, grip);
                return;
            }

            _pour.gameObject.SetActive(false);
            if (craft.Plan.Result != Item.Filter)
            {
                return;
            }

            Vector3 spot = ink.GetPalm(-.087f, .585f, .135f);
            if (ink.Current == "WeighSmall")
            {
                spot = ink.GetPalm(-.052f, .646f, .132f);
            }

            _filter.SetPositionAndRotation(spot, _frame.rotation * Quaternion.Euler(-8, 24, 4));
        }

        private void Pour(Vector3 rim, Vector3 grasp)
        {
            float aim = 0;
            if (_phase >= .13f && _phase < .879f)
            {
                aim = .41f;
                if (_phase >= .28f && _phase <= .77f)
                {
                    aim = 1;
                }
            }

            float wet = Ramp(.313f, .381f) * (1 - Ramp(.687f, .748f));
            Quaternion facing = Quaternion.LookRotation(Vector3.Cross(Vector3.up, rim - grasp));
            float tilt = 6 + 107 * aim;
            Quaternion spin = facing * Quaternion.Euler(0, 0, tilt);
            _filter.SetPositionAndRotation(rim, facing * Quaternion.Euler(0, 15, 0));
            _bottle.SetPositionAndRotation(rim - Vector3.up * .153f, facing);
            _raw.SetPositionAndRotation(grasp + spin * new Vector3(0, .044f, 0), spin);
            _pour.gameObject.SetActive(wet > .008f);
            if (wet > .008f)
            {
                Vector3 stream = Funnel - Mouth;
                _pour.SetPositionAndRotation(Mouth, Quaternion.FromToRotation(Vector3.up, stream));
                _pour.localScale = new Vector3(.816f * wet, stream.magnitude, .816f * wet);
            }
        }

        private float Ramp(float start, float end)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, _phase));
        }
    }
}
