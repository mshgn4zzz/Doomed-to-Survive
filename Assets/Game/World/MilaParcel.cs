using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaParcel : IHandAction
    {
        private readonly Transform _frame;
        private readonly Transform _palm;
        private readonly Transform _clasp;
        private readonly Transform _free;
        private readonly ParcelModel _prop;
        private readonly MilaArm _right;
        private readonly MilaArm _left;

        public MilaParcel(PropLibrary props, Transform rig, MilaArm right, MilaArm left)
        {
            _frame = new GameObject("Mila • handover").transform;
            _frame.SetParent(rig, false);
            _palm = props.Add("MilaOpen", _frame, FieldRig.PartnerLayer);
            _clasp = props.Add("MilaClasp", _frame, FieldRig.PartnerLayer);
            _free = props.Add("MilaOpen", _frame, FieldRig.PartnerLayer);
            _free.localScale = new Vector3(-1, 1, 1);
            _pinch = props.Add("MilaPinch", _frame, FieldRig.PartnerLayer);
            _spoon = props.Add("DiningSpoon", _frame, FieldRig.PartnerLayer);
            _meat = props.Add("StewBite", _frame, FieldRig.PartnerLayer);
            _soup = props.Add("SoupBite", _frame, FieldRig.PartnerLayer);
            PutAwayCutlery();
            _prop = new ParcelModel(props, _frame, false);
            _right = right;
            _left = left;
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public Transform Prop => _prop.Current;
        public Vector3 Centre { get; private set; }
        public Quaternion Rotation { get; private set; }

        public void Show(Handover gift, Vector3 chest, float lift, float release)
        {
            _frame.gameObject.SetActive(true);
            if (_isEating)
            {
                PutAwayCutlery();
            }

            bool isCarrying = gift.IsFromMila != gift.IsAccepted;
            float reach = lift * (1 - release);
            var held = new Vector3(-.048f, -.151f, .263f);
            var toward = new Vector3(-.016f, -.027f, .507f);
            var local = chest + Vector3.Lerp(held, toward, reach);
            local.y += .041f * Mathf.Sin(Mathf.PI * reach);
            local.y += .026f * release;
            local.x -= .042f * release;
            local.z += .02f * release;

            var turn = Quaternion.Euler(4 - 9 * reach, 171 + 8 * reach, 3 * reach - 1);
            if (gift.IsAmmunition)
            {
                turn = Quaternion.Euler(-20 + 8 * reach, 201 - 14 * reach, 2 * reach);
            }

            Centre = _frame.TransformPoint(local);
            Rotation = _frame.rotation * turn;

            if (isCarrying)
            {
                _prop.Show(gift.Item, local, turn);
            }
            else
            {
                _prop.Hide();
            }

            float gap = 0;
            if (isCarrying == false)
            {
                gap = (1 - reach) * .123f;
            }

            float bottom = _prop.GetBottom(gift.Item);
            var wrist = new Vector3(.075f + gap * .57f, bottom - .025f - gap * .72f, -.083f);
            var spin = Quaternion.Euler(8 * reach - 10, -31, -15 * reach);
            _palm.SetLocalPositionAndRotation(local + wrist, spin);
            _right.ReachFor(chest + Vector3.right * .127f, _palm.position, -.069f);
            ShowLeftHand(gift, chest, local, gap, reach, bottom);
        }

        public void Hide()
        {
            if (_frame.gameObject.activeSelf)
            {
                _frame.gameObject.SetActive(false);
                _prop.Hide();
            }
        }

        private void ShowLeftHand(Handover gift, Vector3 chest, Vector3 local, float gap, float reach, float bottom)
        {
            bool isCup = gift.Item == Item.Broth || gift.Item == Item.SweetDrink;
            bool isOpen = gift.IsAmmunition || gap > .04f;
            _clasp.gameObject.SetActive(isOpen == false);
            _free.gameObject.SetActive(isOpen);
            Vector3 wrist;

            if (isOpen)
            {
                var delta = new Vector3(-.105f - gap * .64f, bottom - .017f - gap, -.054f);
                _free.SetLocalPositionAndRotation(local + delta, Quaternion.Euler(-5, 47, 21));
                wrist = _free.position;
            }
            else
            {
                Vector3 contact = local + new Vector3(-gap, -.012f, 0);
                float size = 1;
                if (isCup)
                {
                    contact.x -= .013f;
                }
                else if (gift.Item == Item.Water)
                {
                    size = .936f;
                }

                _clasp.localScale = new Vector3(-size, size, size);
                _clasp.SetLocalPositionAndRotation(contact, Quaternion.Euler(4 - 7 * reach, -6, -7));
                wrist = _clasp.TransformPoint(.055f, -.024f, -.067f);
            }

            _left.ReachFor(chest - Vector3.right * .127f, wrist, -.113f);
        }
    }
}
