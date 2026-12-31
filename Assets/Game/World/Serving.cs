using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class Serving
    {
        private readonly Transform _broth;
        private readonly Transform _sweet;
        private readonly Transform _water;
        private readonly float _side;
        private Transform _fill;

        public Serving(PropLibrary props, Transform frame, float side)
        {
            _side = side;
            Cup = props.AddHeld("MessMug", frame);
            Cup.localScale = Vector3.one * .825f;
            _broth = props.Add("SoupFill", Cup, FieldRig.PartnerLayer);
            _sweet = props.Add("MilkFill", Cup, FieldRig.PartnerLayer);
            _water = props.Add("WaterFill", Cup, FieldRig.PartnerLayer);
            _broth.gameObject.SetActive(false);
            _sweet.gameObject.SetActive(false);
            _water.gameObject.SetActive(false);
        }

        public Transform Cup { get; }
        public float Level { get; private set; }

        public void Hold(Vector3 palm, Item result, float lift, float amount, float lead)
        {
            Vector3 position = palm + Vector3.up * (.029f + lead * .008f);
            float tilt = (1 - lift) * 7;
            Quaternion angle = Quaternion.Euler(2 - tilt, 90 + 56 * _side, tilt * _side);
            Cup.SetPositionAndRotation(position, Cup.parent.rotation * angle);
            Fill(result, amount);
        }

        private void Fill(Item result, float amount)
        {
            Transform next = _broth;
            if (result == Item.Water)
            {
                next = _water;
            }
            else if (result == Item.SweetDrink)
            {
                next = _sweet;
            }

            if (_fill != next)
            {
                if (_fill != null)
                {
                    _fill.gameObject.SetActive(false);
                }

                _fill = next;
            }

            Level = Mathf.Clamp01(amount);
            _fill.gameObject.SetActive(Level > 0);
            float width = Mathf.Lerp(.931f, 1, Level);
            _fill.localScale = new Vector3(width, 1, width);
            _fill.localPosition = Vector3.up * ((Level - 1) * .075f);
            _fill.localRotation = Quaternion.Euler(0, 153 * Level * _side, 0);
        }
    }
}
