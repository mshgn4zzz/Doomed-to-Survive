using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public class MilaStowage
    {
        public const float PistolScale = .628f;
        public const float RifleScale = .748f;

        private readonly PaperActor _ink;
        private readonly MilaPoses _poses;
        private readonly CompanionArms _kit;
        private readonly Transform _frame;
        private readonly MilaHarness _harness;
        private readonly Transform _slide;

        public MilaStowage(PropLibrary props, PaperActor ink, MilaPoses poses, CompanionArms kit)
        {
            _ink = ink;
            _poses = poses;
            _kit = kit;
            _frame = new GameObject("Mila • travel sling").transform;
            _frame.SetParent(ink.Pivot.parent, false);
            _harness = new MilaHarness(props, _frame);
            Pistol = props.Build(WeaponId.Pistol, _frame, FieldRig.PartnerLayer, false);
            Carbine = props.Build(WeaponId.Carbine, _frame, FieldRig.PartnerLayer, false);
            _slide = Pistol.Find("Pistol.Slide");
            poses.Parcel.BindStowage(Pistol, Carbine);
            Pistol.localScale = Vector3.one * PistolScale;
            Carbine.localScale = Vector3.one * RifleScale;
            _frame.gameObject.SetActive(false);
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public Transform Carbine { get; }
        public Transform Pistol { get; }
        public Transform Holster => _harness.Pocket;

        public void Align()
        {
            bool isCarrying = _kit.IsCarbineAvailable || _kit.IsCarrying(WeaponId.Pistol);
            bool isShowing = isCarrying && _poses.Pickup.IsHoldingRifle == false &&
                _ink.Heading.sqrMagnitude > .91f && _poses.Motion != MilaMotion.Rest;
            if (isShowing != _frame.gameObject.activeSelf)
            {
                _frame.gameObject.SetActive(isShowing);
            }

            if (isShowing == false)
            {
                return;
            }

            _frame.SetPositionAndRotation(_ink.Pivot.position, Quaternion.LookRotation(_ink.Heading, Vector3.up));
            Vector4 motion = _ink.Stride;
            Vector4 stance = _ink.Stance;
            Vector3 chest = new Vector3(0, 1.261f, .011f);
            Vector3 hip = new Vector3(.015f, .863f, -.028f);
            float slope = 0;
            float sway = 0;
            bool isLow = _ink.Pivot.localScale.x < 1.36f || motion.y > 2.5f;
            if (motion.y > .5f && stance.w <= 0)
            {
                sway = Mathf.Sin(motion.x * Mathf.PI * .5f);
                float rise = .011f * Mathf.Cos(motion.x * Mathf.PI);
                float drift = -.014f * sway;
                chest = new Vector3(drift, 1.194f + rise, .016f);
                hip = new Vector3(drift + .015f, .833f + rise, -.039f);
                if (_ink.Views.IsLanding)
                {
                    chest = new Vector3(0, 1.116f, .047f);
                    hip = new Vector3(.012f, .767f, -.044f);
                    slope = 8.82f;
                }
                else if (isLow)
                {
                    chest = new Vector3(drift, .73f + rise, .093f);
                    hip = new Vector3(drift + .013f, .519f + rise, -.106f);
                    slope = 27.1f;
                }
                else if (motion.y > 1.5f)
                {
                    chest = new Vector3(drift, .988f + rise, .056f);
                    hip = new Vector3(drift + .019f, .713f + rise, -.067f);
                    slope = 19.3f;
                }
            }
            else if (motion.y > .5f)
            {
                Vector4 hips = _ink.GetHips();
                float lateral = -1.77f * hips.x;
                sway = Mathf.Sin(motion.x * Mathf.PI * .5f);
                hip = new Vector3(lateral + .015f, hips.y * 1.77f, -.028f + hips.z * 1.77f);
                chest = new Vector3(lateral, hip.y + .40f, .023f);
                if (isLow)
                {
                    chest.y -= .09f;
                    chest.z = .108f + hips.z * 1.77f;
                    slope = 12.35f;
                }
                else if (motion.y > 1.5f)
                {
                    chest.y -= .042f;
                    chest.z = .108f;
                    slope = 8.53f;
                }
            }
            else if (isLow)
            {
                chest = new Vector3(0, .729f, .128f);
                hip = new Vector3(.018f, .397f, -.05f);
                slope = 12.35f;
            }

            float height = _ink.Pivot.localScale.x;
            chest += new Vector3(0, stance.y, stance.x) * height;
            hip += new Vector3(0, stance.y * .317f, stance.x * .268f) * height;
            _harness.Align(chest, isLow);
            Vector3 pocket = hip + new Vector3(.17f, .027f, -.022f + .043f * sway);
            if (isLow)
            {
                pocket += new Vector3(-.012f, .064f, .021f);
            }

            Holster.localPosition = pocket;
            Pistol.SetLocalPositionAndRotation(pocket, Holster.localRotation);
            bool isPistolStowed = _poses.IsRaised == false || _poses.Weapon.IsCarbine;
            bool isRifleStowed = _kit.IsCarbineAvailable && (_poses.IsRaised == false ||
                _poses.Weapon.IsCarbine == false);
            if (_poses.Parcel.IsExchanging && _poses.Parcel.Act.IsStowed == false)
            {
                isPistolStowed &= _poses.Parcel.Act.IsPistol == false;
                isRifleStowed &= _poses.Parcel.Act.IsCarbine == false;
            }

            Pistol.gameObject.SetActive(isPistolStowed);
            Holster.gameObject.SetActive(isPistolStowed || _poses.Parcel.IsExchanging);
            Carbine.gameObject.SetActive(isRifleStowed);
            _slide.localPosition = Vector3.zero;
            if (_kit.IsPistolEmpty())
            {
                _slide.localPosition = Vector3.back * .067f;
            }

            MilaParcel exchange = _poses.Parcel;
            bool isSlipping = exchange.IsExchanging && exchange.Prop != null && exchange.Act.IsCarbine &&
                exchange.Act.Sling > 0;
            _harness.SetSling(isRifleStowed || isSlipping);
            if (isRifleStowed == false && exchange.IsExchanging == false)
            {
                return;
            }

            float lean = Mathf.Clamp(slope + stance.x * 92, 0, 23);
            Vector3 away = Quaternion.Euler(lean, 0, 0) * Vector3.back;
            Vector3 along = new Vector3(.647f + sway * .057f, -.808f, -.132f);
            if (isLow)
            {
                along = new Vector3(.763f, -.632f, -.079f);
            }

            Vector3 axis = Quaternion.Euler(lean, 0, 0) * along;
            Vector3 anchor = Vector3.Lerp(chest, hip, .246f) + away * .129f;
            anchor += new Vector3(-.081f, 0, -.011f * sway);
            Carbine.SetLocalPositionAndRotation(anchor, Quaternion.LookRotation(axis, away));
            if (isRifleStowed)
            {
                _harness.WearAcrossBack(chest, hip, Carbine, isLow);
            }
            else if (isSlipping)
            {
                _harness.WearAcrossBack(chest, hip, exchange.Prop, isLow, exchange.Act.Sling);
            }
        }
    }
}
