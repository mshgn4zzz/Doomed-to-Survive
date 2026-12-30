using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public class MilaParcel : IHandAction
    {
        private readonly Transform _frame;
        private readonly ParcelModel _prop;

        public MilaParcel(PropLibrary props, Transform rig)
        {
            _frame = new GameObject("Mila • handover").transform;
            _frame.SetParent(rig, false);
            _prop = new ParcelModel(props, _frame, false);
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public Transform Prop => _prop.Current;
        public Vector3 Centre { get; private set; }
        public Quaternion Rotation { get; private set; }

        public void Show(Handover gift, Vector3 palm, float reach)
        {
            _frame.gameObject.SetActive(true);
            var tilt = Quaternion.Euler(4 - 9 * reach, 171 + 8 * reach, 3 * reach - 1);
            if (gift.IsAmmunition)
            {
                tilt = Quaternion.Euler(-20 + 8 * reach, 201 - 14 * reach, 2 * reach);
            }

            Vector3 local = _frame.InverseTransformPoint(palm);
            local.y -= _prop.GetBottom(gift.Item);
            local.z += .036f * reach;
            Centre = _frame.TransformPoint(local);
            Rotation = _frame.rotation * tilt;
            if (gift.IsFromMila != gift.IsAccepted)
            {
                _prop.Show(gift.Item, local, tilt);
            }
            else
            {
                _prop.Hide();
            }
        }

        public void Hide()
        {
            _frame.gameObject.SetActive(false);
            _prop.Hide();
        }
    }
}
