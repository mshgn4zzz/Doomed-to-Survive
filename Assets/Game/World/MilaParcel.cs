using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class MilaParcel : IHandAction
    {
        private readonly PaperActor _ink;
        private readonly Transform _stage;
        private readonly ExchangeDisplay _show;

        public MilaParcel(PropLibrary props, Transform frame, PaperActor ink)
        {
            _ink = ink;
            _stage = new GameObject("Mila • present").transform;
            _stage.SetParent(frame, false);
            _stage.localRotation = Quaternion.Euler(0, 180, 0);
            _show = new ExchangeDisplay(props, _stage);
            Hide();
        }

        public bool IsVisible => IsExchanging && _stage.gameObject.activeInHierarchy;
        public bool IsExchanging { get; private set; }
        public ParcelAct Act { get; } = new ParcelAct();
        public Transform Prop => _show.Received;
        public Vector3 Centre { get; private set; }
        public Vector3 Contact { get; private set; }
        public Quaternion Rotation => _stage.rotation * Act.Spin;

        public void Exchange(Handover gift)
        {
            IsExchanging = true;
            _stage.gameObject.SetActive(true);
            Act.Inspect(gift, _ink.Current);
            bool isBroad = gift.IsBundle || gift.IsWeapon || gift.Item == Item.Bedroll;
            float depth = .136f;
            if (isBroad)
            {
                depth = .218f;
            }

            Vector2 point = Locate(_ink.Current);
            if (gift.IsBundle)
            {
                point.y += .014f;
            }

            Contact = _ink.GetPalm(point.x, point.y, depth);
            Vector3 offset;
            if (gift.IsWeapon)
            {
                offset = Act.GetWeaponSeat(gift.Weapon.Id, _ink.Current);
            }
            else
            {
                offset = _show.GetSeat(Act.Spin, Act.Size);
            }

            Centre = Contact - _stage.rotation * offset;
            if (Act.IsPresent)
            {
                _show.Present(gift, Act, _stage.InverseTransformPoint(Centre));
            }
            else if (Act.IsStowed)
            {
                _show.Hide();
            }
        }

        public void ContinueMeal(ItemUse use)
        {
            string pose = _ink.Current;
            if (use.IsReceived == false)
            {
                _stage.gameObject.SetActive(true);
                IsExchanging = true;
                if (Act.IsStowed == false)
                {
                    _show.PrepareCup(use.Item);
                }
            }

            Act.Sip(use.Item, pose);
            Vector2 point = Locate(pose);
            Contact = _ink.GetPalm(point.x, point.y, .138f);
            Vector3 offset = _show.GetSeat(Act.Spin, Act.Size);
            if (use.Item == Item.Water && pose == "PourCheck")
            {
                offset = Act.Spin * Vector3.down * .083f;
            }
            else if (pose == "TasteSmall" || pose == "SipSmall")
            {
                float height = .052f;
                if (use.Item == Item.Water)
                {
                    height = .123f;
                }

                offset = Act.Spin * Vector3.up * height;
            }

            Centre = Contact - _stage.rotation * offset;
            _show.Serve(use.Item, Act, _stage.InverseTransformPoint(Centre), pose);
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
            IsExchanging = false;
            _stage.gameObject.SetActive(false);
        }

        private Vector2 Locate(string pose)
        {
            switch (pose)
            {
                case "GetGrip":
                    return new Vector2(-.047f, .591f);

                case "StudyGrip":
                    return new Vector2(-.146f, .718f);

                case "FakeShot":
                    return new Vector2(-.035f, .699f);

                case "Grin":
                    return new Vector2(-.057f, .573f);

                case "AcceptSmall":
                    return new Vector2(-.087f, .559f);

                case "WeighSmall":
                    return new Vector2(-.053f, .627f);

                case "InspectSmall":
                    return new Vector2(-.053f, .703f);

                case "ApproveSmall":
                    return new Vector2(-.063f, .566f);

                case "SortSmall":
                    return new Vector2(-.012f, .588f);

                case "PourCheck":
                    return new Vector2(-.051f, .726f);

                case "TasteSmall":
                    return new Vector2(-.014f, .775f);

                case "SipSmall":
                    return new Vector2(-.025f, .792f);

                case "TiltStock":
                    return new Vector2(-.001f, .615f);

                case "SightStock":
                case "TeaseStock":
                    return new Vector2(0, .653f);

                case "HeavyLoad":
                    return new Vector2(0, .532f);

                case "CountLoad":
                case "BigThanks":
                    return new Vector2(-.006f, .545f);

                default:
                    return new Vector2(0, .549f);
            }
        }
    }
}
