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
        private readonly Dictionary<WeaponId, Transform> _weapons = new Dictionary<WeaponId, Transform>();
        private MarketBag _basket;
        private Transform _slide;
        private float _travel;
        private Light _beam;
        private Transform _button;
        private int _revision = -1;

        public ExchangeDisplay(PropLibrary props, Transform mount)
        {
            _props = props;
            _mount = mount;
            _item = new ParcelModel(props, mount, false);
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

        public Vector3 GetSeat(Quaternion spin, float size)
        {
            if (Current == null)
            {
                return Vector3.zero;
            }

            var low = Vector3.positiveInfinity;
            var high = Vector3.negativeInfinity;
            Matrix4x4 origin = Matrix4x4.Rotate(spin) * Current.worldToLocalMatrix;
            foreach (MeshRenderer piece in _parts)
            {
                if (piece.enabled == false || piece.gameObject.activeSelf == false)
                {
                    continue;
                }

                Matrix4x4 local = origin * piece.localToWorldMatrix;
                Bounds bounds = piece.localBounds;
                Vector3 centre = local.MultiplyPoint3x4(bounds.center);
                Vector3 radius = bounds.extents;
                Vector3 reach = Absolute(local.MultiplyVector(Vector3.right * radius.x)) +
                    Absolute(local.MultiplyVector(Vector3.up * radius.y)) +
                    Absolute(local.MultiplyVector(Vector3.forward * radius.z));
                low = Vector3.Min(low, centre - reach);
                high = Vector3.Max(high, centre + reach);
            }

            if (float.IsInfinity(low.y))
            {
                return Vector3.zero;
            }

            var bottom = new Vector3((low.x + high.x) * .5f, low.y + .008f, (low.z + high.z) * .5f);
            return bottom * size;
        }

        private Vector3 Absolute(Vector3 value)
        {
            return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
        }

        public void Present(Handover gift, ParcelAct act, Vector3 point)
        {
            Show(gift, _mount, point, act.Spin, act.Size, act.Mechanism, act.Sway);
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

        public void PrepareCup(Item item)
        {
            if (Current == null)
            {
                _isHeld = false;
                Current = _item.Show(item, Vector3.zero, Quaternion.identity, 1);
                MoveTo(_mount);
            }
        }

        public void Serve(Item meal, ParcelAct act, Vector3 point, string drawing)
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

            Current.SetLocalPositionAndRotation(point, act.Spin);
            if (meal == Item.Water || meal == Item.Stew)
            {
                _item.Lid.gameObject.SetActive(drawing == "WeighSmall");
            }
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

            if (_beam != null)
            {
                _beam.enabled = false;
            }

            if (_slide != null)
            {
                _slide.localPosition = Vector3.zero;
                _slide = null;
            }

            Current.SetParent(_mount, false);
            _item.Hide();
            _basket?.Hide();
            Current.gameObject.SetActive(false);
            Current = null;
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
