using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class Serving
    {
        private readonly Transform _handle;
        private readonly Transform _broth;
        private readonly Transform _sweet;
        private readonly Transform _water;
        private readonly MilaArm _arm;
        private readonly float _side;
        private Transform _fill;

        public Serving(PropLibrary props, Transform frame, MilaArm arm, float side)
        {
            _arm = arm;
            _side = side;
            Cup = props.Add("MessMug", frame, FieldRig.PartnerLayer);
            _broth = props.Add("SoupFill", Cup, FieldRig.PartnerLayer);
            _sweet = props.Add("MilkFill", Cup, FieldRig.PartnerLayer);
            _water = props.Add("WaterFill", Cup, FieldRig.PartnerLayer);
            _handle = props.Add("MilaClasp", frame, FieldRig.PartnerLayer);
            _handle.localScale = new Vector3(side, 1, 1);
            _broth.gameObject.SetActive(false);
            _sweet.gameObject.SetActive(false);
            _water.gameObject.SetActive(false);
        }

        public Transform Cup { get; }
        public float Level { get; private set; }

        public void Hold(Vector3 chest, Item result, float lift, float amount, float lead, float drop)
        {
            var rest = new Vector3(_side * .186f, -.408f, .241f);
            var held = new Vector3(_side * .089f, -.133f + lead * .019f, .416f + .096f * lead - drop * .288f);
            Vector3 position = chest + Vector3.Lerp(rest, held, lift) + Vector3.down * drop;
            float tilt = (1 - lift) * 11;

            Cup.SetLocalPositionAndRotation(position, Quaternion.Euler(2 - tilt, 163 + 37 * _side, tilt * _side));
            Vector3 grasp = position + new Vector3(.012f * _side, -.007f, -.004f);
            Quaternion turn = Quaternion.Euler(-5 - tilt, -6 * _side, 8 * _side);
            _handle.SetLocalPositionAndRotation(grasp, turn);
            Vector3 socket = _handle.TransformPoint(.055f, -.024f, -.067f);
            _arm.ReachFor(chest + Vector3.right * (.127f * _side), socket, .026f);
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
