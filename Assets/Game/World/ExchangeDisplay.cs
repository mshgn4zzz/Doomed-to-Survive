using System.Collections.Generic;
using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class ExchangeDisplay
    {
        private readonly PropLibrary _props;
        private readonly Transform _mount;
        private readonly int _layer;
        private readonly bool _isHeld;
        private readonly ParcelModel _item;
        private readonly Dictionary<WeaponId, Transform> _weapons = new Dictionary<WeaponId, Transform>();
        private MarketBag _basket;
        private Transform _slide;
        private float _travel;
        private Light _beam;
        private Transform _gauze;
        private Transform _button;
        private int _revision = -1;

        public ExchangeDisplay(PropLibrary props, Transform mount, bool isHeld)
        {
            _props = props;
            _mount = mount;
            _isHeld = isHeld;
            _layer = FieldRig.PartnerLayer;
            if (isHeld)
            {
                _layer = FieldRig.ModelLayer;
            }

            _item = new ParcelModel(props, mount, isHeld);
        }

        public Transform Current { get; private set; }

        public void Present(Handover gift, ParcelAct act)
        {
            Show(gift, act.Centre, act.Spin, act.Size, act.Mechanism, act.Sway);
            if (gift.IsWeapon == false && gift.IsBundle == false && gift.Item == Item.Bandage)
            {
                Unwind(act);
            }
        }

        public Transform Show(Handover gift, Vector3 position, Quaternion spin, float scale, float motion = 0,
            float sway = 0)
        {
            if (_revision != gift.Revision)
            {
                Hide();
                _revision = gift.Revision;
            }

            if (gift.IsWeapon)
            {
                ShowWeapon(gift.Weapon.Id, motion);
            }
            else if (gift.IsBundle)
            {
                if (_basket == null)
                {
                    _basket = new MarketBag(_props, _mount, _layer, _isHeld);
                }

                Current = _basket.Show(gift, spin, sway, motion);
            }
            else
            {
                Current = _item.Show(gift.Item, position, spin, scale);
                Animate(gift.Item, motion);
                return Current;
            }

            Current.SetLocalPositionAndRotation(position, spin);
            Current.localScale = Vector3.one * scale;
            return Current;
        }

        public void Hide()
        {
            if (Current == null)
            {
                return;
            }

            if (_gauze != null)
            {
                _gauze.gameObject.SetActive(false);
            }

            if (_beam != null)
            {
                _beam.enabled = false;
            }

            if (_slide != null)
            {
                _slide.localPosition = Vector3.zero;
                _slide = null;
            }

            _item.Hide();
            _basket?.Hide();
            Current.gameObject.SetActive(false);
            Current = null;
        }

        private void Unwind(ParcelAct act)
        {
            if (_gauze == null)
            {
                _gauze = _props.Add("LooseBandage", _mount, _layer);
            }

            bool isUnrolling = act.Mechanism > .03f;
            _gauze.gameObject.SetActive(isUnrolling);
            if (isUnrolling)
            {
                Vector3 start = act.Centre + new Vector3(0, .017f, -.026f);
                Vector3 span = act.Left.Contact - start;
                Quaternion face = Quaternion.LookRotation(span, Vector3.back) * Quaternion.Euler(0, 0, 180);
                _gauze.SetLocalPositionAndRotation(start, face);
                _gauze.localScale = new Vector3(.977f, 1, span.magnitude);
            }
        }

        private void Animate(Item item, float motion)
        {
            if (item == Item.Medkit)
            {
                _item.Lid.localRotation = Quaternion.Euler(105 * motion, 0, 0);
            }

            if (item == Item.Lamp && _isHeld == false)
            {
                if (_beam == null)
                {
                    var beam = new GameObject("Pocket torch • test");
                    beam.transform.SetParent(Current, false);
                    beam.transform.localPosition = Vector3.forward * .124f;
                    _beam = beam.AddComponent<Light>();
                    _button = Current.Find("Switch");
                    _beam.type = LightType.Spot;
                    _beam.color = new Color(1, .864f, .627f);
                    _beam.range = 2.67f;
                    _beam.spotAngle = 48;
                    _beam.innerSpotAngle = 31;
                }

                _button.localPosition = new Vector3(0, .041f - .004f * motion, .018f + .01f * motion);
                _beam.enabled = motion > .04f;
                _beam.intensity = .754f * motion;
            }
        }

        private void ShowWeapon(WeaponId id, float motion)
        {
            if (_weapons.TryGetValue(id, out Transform weapon) == false)
            {
                weapon = _props.Build(id, _mount, _layer, _isHeld);
                _weapons.Add(id, weapon);
                if (id == WeaponId.Pump)
                {
                    weapon.Find("Pump.Shell").gameObject.SetActive(false);
                }
            }

            if (Current != weapon)
            {
                Hide();
                Current = weapon;
                Current.gameObject.SetActive(true);
                switch (id)
                {
                    case WeaponId.Pistol:
                        _slide = weapon.Find("Pistol.Slide");
                        _travel = .049f;
                        break;

                    case WeaponId.Carbine:
                        _slide = weapon.Find("Carbine.Bolt");
                        _travel = .093f;
                        break;

                    case WeaponId.Pump:
                        _slide = weapon.Find("Pump.Guard");
                        _travel = .133f;
                        break;
                }
            }

            if (_slide != null)
            {
                _slide.localPosition = Vector3.back * (_travel * motion);
            }
        }
    }
}
