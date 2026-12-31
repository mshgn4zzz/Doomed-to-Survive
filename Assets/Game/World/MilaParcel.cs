using Landing.Application;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public class MilaParcel : IHandAction
    {
        private readonly InkHands _hands;
        private readonly ExchangeDisplay _show;
        private Transform _holstered;
        private Transform _slung;

        public MilaParcel(PropLibrary props, InkHands hands)
        {
            _hands = hands;
            _show = new ExchangeDisplay(props, hands.Stage);
        }

        public bool IsVisible => IsExchanging && _hands.Stage.gameObject.activeInHierarchy;
        public bool IsExchanging => _hands.Gesture == Act;
        public ParcelAct Act { get; } = new ParcelAct();
        public Transform Prop => _show.Received;
        public Vector3 Centre { get; private set; }
        public Quaternion Rotation { get; private set; }

        public void BindStowage(Transform holstered, Transform slung)
        {
            _holstered = holstered;
            _slung = slung;
        }

        public void Exchange(Handover gift, Transform observer)
        {
            Vector3 eye = _hands.Align(Act, observer);
            Act.Sample(gift, eye, GetStoragePose(gift));
            if (Act.IsPresent)
            {
                _show.Present(gift, Act);
            }
            else if (Act.IsStowed)
            {
                _show.Hide();
            }

            PlaceArms(gift.Elapsed);
        }

        public void ContinueMeal(ItemUse use, Transform observer, Vector3 mouth)
        {
            Vector3 eye = _hands.Align(Act, observer);
            Act.TakeBite(use, eye, _hands.Stage.InverseTransformPoint(mouth));
            _show.Serve(use.Item, Act);
            PlaceArms(Act.MealSeconds);
        }

        public Transform Offer(Handover gift, Transform hand, Vector3 position, Quaternion spin, float size,
            float sway)
        {
            return _show.Offer(gift, hand, position, spin, size, sway);
        }

        public void Withdraw()
        {
            _show.Withdraw();
        }

        public void Hide()
        {
            _show.Hide();
            if (IsExchanging)
            {
                _hands.Hide();
            }
        }

        private Pose GetStoragePose(Handover gift)
        {
            if (gift.IsWeapon == false)
            {
                return Pose.identity;
            }

            Transform mount;
            switch (gift.Weapon.Id)
            {
                case WeaponId.Pistol:
                    mount = _holstered;
                    break;

                case WeaponId.Carbine:
                    mount = _slung;
                    break;

                default:
                    return Pose.identity;
            }

            Vector3 position = _hands.Stage.InverseTransformPoint(mount.position);
            Quaternion rotation = Quaternion.Inverse(_hands.Stage.rotation) * mount.rotation;
            return new Pose(position, rotation);
        }

        private void PlaceArms(float seconds)
        {
            Centre = _hands.Stage.TransformPoint(Act.Centre);
            Rotation = _hands.Stage.rotation * Act.Spin;
            _hands.Place(seconds);
        }
    }
}
