using System.Collections.Generic;
using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.World
{
    public class ExchangeDisplay
    {
        private readonly PropLibrary _props;
        private readonly Transform _mount;
        private readonly List<MeshRenderer> _parts = new List<MeshRenderer>();
        private bool _isHeld;
        private readonly ParcelModel _item;
        private readonly ServingSpoon _spoon;
        private readonly Dictionary<WeaponId, Transform> _weapons = new Dictionary<WeaponId, Transform>();
        private MarketBag _basket;
        private Transform _slide;
        private float _travel;
        private Light _beam;
        private Transform _gauze;
        private Transform _clasp;
        private Transform _button;
        private int _revision = -1;

        public ExchangeDisplay(PropLibrary props, Transform mount)
        {
            _props = props;
            _mount = mount;
            _item = new ParcelModel(props, mount, false);
            _spoon = new ServingSpoon(props, mount);
        }

        private Transform Current { get; set; }

        public Transform Received
        {
            get
            {
                if (_isHeld)
                {
                    return null;
                }

                return Current;
            }
        }

        public void Present(Handover gift, ParcelAct act)
        {
            Show(gift, _mount, act.Centre, act.Spin, act.Size, act.Mechanism, act.Sway);
            if (gift.IsWeapon == false && gift.IsBundle == false &&
                (gift.Item == Item.Bandage || gift.Item == Item.Dressing))
            {
                Unwind(act, gift.Item == Item.Dressing);
            }
        }

        public Transform Offer(Handover gift, Transform hand, Vector3 position, Quaternion spin, float scale,
            float sway)
        {
            Show(gift, hand, position, spin, scale, 0, sway);
            return Current;
        }

        private void Show(Handover gift, Transform anchor, Vector3 position, Quaternion spin, float scale,
            float motion, float sway)
        {
            bool isHeld = anchor != _mount;
            bool isSwitching = Current == null || _isHeld != isHeld || _revision != gift.Revision;
            if (_revision != gift.Revision)
            {
                Hide();
                _revision = gift.Revision;
            }

            _isHeld = isHeld;
            if (gift.IsWeapon)
            {
                ShowWeapon(gift.Weapon.Id, motion);
            }
            else if (gift.IsBundle)
            {
                if (_basket == null)
                {
                    _basket = new MarketBag(_props, _mount, FieldRig.PartnerLayer, false);
                }

                Current = _basket.Show(gift, anchor, spin, sway, motion);
            }
            else
            {
                Current = _item.Show(gift.Item, position, spin, scale);
                Animate(gift.Item, motion);
            }

            if (isSwitching)
            {
                MoveTo(anchor);
            }

            Current.SetLocalPositionAndRotation(position, spin);
            Current.localScale = Vector3.one * scale;
        }

        private void MoveTo(Transform anchor)
        {
            Current.SetParent(anchor, false);
            int layer = FieldRig.PartnerLayer;
            var shadows = ShadowCastingMode.On;
            if (_isHeld)
            {
                layer = FieldRig.ModelLayer;
                shadows = ShadowCastingMode.Off;
            }

            Current.GetComponentsInChildren(true, _parts);
            foreach (MeshRenderer piece in _parts)
            {
                piece.gameObject.layer = layer;
                piece.sharedMaterial = _props.Passing;
                piece.shadowCastingMode = shadows;
                piece.receiveShadows = _isHeld == false;
            }
        }

        public void Serve(Item meal, ParcelAct act)
        {
            if (act.IsStowed)
            {
                Hide();
                return;
            }

            if (Current == null)
            {
                return;
            }

            Current.SetLocalPositionAndRotation(act.Centre, act.Spin);
            if (meal == Item.Water || meal == Item.Stew)
            {
                _item.Lid.SetLocalPositionAndRotation(act.Lid.position, act.Lid.rotation);
            }

            _spoon.Show(meal, act);
        }

        public void Withdraw()
        {
            if (_isHeld)
            {
                Hide();
            }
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

            if (_clasp != null)
            {
                _clasp.gameObject.SetActive(false);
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

            _spoon.Hide();
            Current.SetParent(_mount, false);
            _item.Hide();
            _basket?.Hide();
            Current.gameObject.SetActive(false);
            Current = null;
        }

        private void Unwind(ParcelAct act, bool isDressing)
        {
            if (_gauze == null)
            {
                _gauze = _props.AddHeld("LooseBandage", _mount);
            }

            bool isUnrolling = act.Mechanism > .03f;
            _gauze.gameObject.SetActive(isUnrolling);
            if (isDressing)
            {
                if (_clasp == null)
                {
                    _clasp = _props.AddHeld("DressingClasp", _mount);
                }

                _clasp.gameObject.SetActive(isUnrolling);
            }

            if (isUnrolling == false)
            {
                return;
            }

            float width = .977f;
            Vector3 start = act.Centre + new Vector3(0, .017f, -.026f);
            Vector3 end = act.Left.Contact;
            if (isDressing)
            {
                width = .407f;
                start = act.Centre + new Vector3(.013f, .012f, -.022f);
                end = Vector3.Lerp(start, end - new Vector3(.009f, 0, -.004f), act.Mechanism);
            }

            Vector3 span = end - start;
            Quaternion face = Quaternion.LookRotation(span, Vector3.back);
            if (isDressing == false)
            {
                face *= Quaternion.Euler(0, 0, 180);
            }

            _gauze.SetLocalPositionAndRotation(start, face);
            _gauze.localScale = new Vector3(width, 1, span.magnitude);
            if (isDressing)
            {
                Vector3 anchor = end - span.normalized * Mathf.Min(.011f, span.magnitude * .5f);
                _clasp.SetLocalPositionAndRotation(anchor, face);
                _clasp.localScale = Vector3.one * 1.137f;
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
                weapon = _props.Build(id, _mount, FieldRig.PartnerLayer, false);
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
