using System.Collections.Generic;
using Landing.Application;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public class ExchangeDisplay
    {
        private readonly PropLibrary _props;
        private readonly Transform _hand;
        private readonly ParcelModel _item;
        private readonly Dictionary<WeaponId, Transform> _weapons = new Dictionary<WeaponId, Transform>();
        private MarketBag _basket;
        private Transform _current;
        private int _revision = -1;

        public ExchangeDisplay(PropLibrary props, Transform hand)
        {
            _props = props;
            _hand = hand;
            _item = new ParcelModel(props, hand);
        }

        public Transform Offer(Handover gift, Vector3 position, Quaternion spin, float scale, float sway)
        {
            if (_revision != gift.Revision)
            {
                Hide();
                _revision = gift.Revision;
            }

            if (gift.IsWeapon)
            {
                _current = GetWeapon(gift.Weapon.Id);
                _current.gameObject.SetActive(true);
            }
            else if (gift.IsBundle)
            {
                if (_basket == null)
                {
                    _basket = new MarketBag(_props, _hand);
                }

                _current = _basket.Show(gift, spin, sway);
            }
            else
            {
                _current = _item.Show(gift.Item, position, spin, scale);
                return _current;
            }

            _current.SetLocalPositionAndRotation(position, spin);
            _current.localScale = Vector3.one * scale;
            return _current;
        }

        public void Hide()
        {
            if (_current == null)
            {
                return;
            }

            _item.Hide();
            _basket?.Hide();
            _current.gameObject.SetActive(false);
            _current = null;
        }

        private Transform GetWeapon(WeaponId id)
        {
            if (_weapons.TryGetValue(id, out Transform weapon) == false)
            {
                weapon = _props.Build(id, _hand, FieldRig.ModelLayer, true);
                _weapons.Add(id, weapon);
                if (id == WeaponId.Pump)
                {
                    weapon.Find("Pump.Shell").gameObject.SetActive(false);
                }
            }

            return weapon;
        }
    }
}
