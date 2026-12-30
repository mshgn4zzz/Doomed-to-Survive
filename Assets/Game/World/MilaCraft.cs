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
            Vector3 toCamera = _frame.forward;
            if (isWater)
            {
                Vector3 rim = ink.GetPaintPoint(70, 219, .116f);
                Vector3 grip = ink.GetPaintPoint(179, 187, .123f);
                Pour(rim, grip, toCamera);
                return;
            }

            _pour.gameObject.SetActive(false);
            if (craft.Plan.Result != Item.Filter)
            {
                return;
            }

            Vector3 spot = ink.GetPaintPoint(72, 218, .102f);
            if (ink.Current == "OfferAid")
            {
                spot = ink.GetPaintPoint(136, 265, .124f);
            }
            else if (ink.Current == "Bind")
            {
                spot = ink.GetPaintPoint(166, 285, .129f);
            }

            _filter.SetPositionAndRotation(spot, _frame.rotation * Quaternion.Euler(-8, 24, 4));
        }

        private void Pour(Vector3 rim, Vector3 grasp, Vector3 forward)
        {
            float aim = Ramp(.14f, .303f) * (1 - Ramp(.749f, .897f));
            float wet = Ramp(.313f, .381f) * (1 - Ramp(.687f, .748f));
            Quaternion spin = Quaternion.LookRotation(forward) *
                Quaternion.Euler(5, 0, 7 + 108 * aim + 3.2f * Mathf.Sin(_phase * 27) * wet);
            _filter.SetPositionAndRotation(rim, _frame.rotation * Quaternion.Euler(0, 15, 0));
            _bottle.SetPositionAndRotation(rim - Vector3.up * .153f, _frame.rotation);
            Vector3 lip = rim + Vector3.up * .134f;
            Vector3 grip = Vector3.Lerp(grasp, lip - spin * new Vector3(0, .132f, 0), aim);
            _raw.SetPositionAndRotation(grip, spin);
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
