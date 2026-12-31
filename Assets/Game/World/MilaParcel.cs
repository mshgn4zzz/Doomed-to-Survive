using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class MilaParcel : IHandAction
    {
        private readonly PaperActor _ink;
        private readonly Transform _frame;
        private Light _beam;

        public MilaParcel(Transform frame, PaperActor ink)
        {
            _ink = ink;
            _frame = frame;
        }

        public bool IsExchanging { get; private set; }
        public bool IsIllustrated => IsExchanging && Act.IsIllustrated(_ink.Current);
        public bool IsLit => _beam != null && _beam.isActiveAndEnabled;
        public ParcelAct Act { get; } = new ParcelAct();
        public Vector3 Centre { get; private set; }
        public Quaternion Rotation { get; private set; }
        public float Size { get; private set; }

        public void Exchange(Handover gift)
        {
            IsExchanging = true;
            Vector2 point = Locate(gift);
            float depth = .137f;
            if (gift.IsWeapon || gift.IsBundle || gift.Item == Item.Bedroll)
            {
                depth = .187f;
            }

            Centre = _ink.GetPalm(point.x, point.y, depth);
            Rotation = _frame.rotation * Quaternion.Euler(0, 180, 0) * Align(gift);
            SetLight(_ink.Current == "PassLamp3");
        }

        public void Hide()
        {
            IsExchanging = false;
            SetLight(false);
        }

        private Vector2 Locate(Handover gift)
        {
            if (gift.IsBundle)
            {
                return new Vector2(0, .574f);
            }

            if (gift.IsWeapon)
            {
                switch (gift.Weapon.Id)
                {
                    case WeaponId.Pistol:
                        return new Vector2(-.092f, .591f);

                    case WeaponId.Carbine:
                    case WeaponId.Pump:
                        return new Vector2(-.064f, .542f);

                    case WeaponId.Knife:
                    case WeaponId.Hatchet:
                        return new Vector2(-.084f, .563f);

                    default:
                        return new Vector2(-.134f, .562f);
                }
            }

            switch (gift.Item)
            {
                case Item.Medkit:
                    return new Vector2(0, .562f);

                case Item.Bedroll:
                    return new Vector2(0, .577f);

                case Item.Water:
                case Item.RawWater:
                    return new Vector2(-.082f, .58f);

                case Item.SweetDrink:
                case Item.Broth:
                    return new Vector2(-.046f, .564f);

                default:
                    return new Vector2(-.081f, .568f);
            }
        }

        private Quaternion Align(Handover gift)
        {
            Size = 1;
            if (gift.IsBundle)
            {
                Size = .702f;
                return Quaternion.Euler(-7, 9, 0);
            }

            if (gift.IsWeapon)
            {
                if (Act.IsPistol)
                {
                    Size = .665f;
                    return Quaternion.Euler(7, -81, 2);
                }

                if (gift.Weapon.IsMelee)
                {
                    Size = .764f;
                    return Quaternion.Euler(1, 6, -89);
                }

                Size = .68f;
                return Quaternion.Euler(6, 90, 0);
            }

            switch (gift.Item)
            {
                case Item.Bedroll:
                    Size = .872f;
                    return Quaternion.Euler(-6, -16, 0);

                case Item.Medkit:
                    return Quaternion.Euler(-6, -16, 0);

                case Item.Lamp:
                    Size = .814f;
                    return Quaternion.Euler(8, -71, 2);

                case Item.Water:
                case Item.RawWater:
                    Size = .77f;
                    return Quaternion.Euler(-2, 8, 0);

                case Item.SweetDrink:
                case Item.Broth:
                    Size = .838f;
                    return Quaternion.Euler(-2, -28, 0);

                default:
                    return Quaternion.Euler(-6, 14, -4);
            }
        }

        private void SetLight(bool isOn)
        {
            if (isOn == false)
            {
                if (_beam != null)
                {
                    _beam.enabled = false;
                }

                return;
            }

            if (_beam == null)
            {
                var lamp = new GameObject("Pocket torch • reflection");
                lamp.transform.SetParent(_frame, false);
                _beam = lamp.AddComponent<Light>();
                _beam.type = LightType.Point;
                _beam.color = new Color(1, .864f, .627f);
                _beam.range = .83f;
                _beam.intensity = .45f;
            }

            _beam.transform.position = _ink.GetPalm(-.068f, .729f, .254f);
            _beam.enabled = true;
        }
    }
}
