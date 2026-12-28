using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public class MilaFirearm
    {
        private readonly Transform _slide;
        private readonly Vector3 _barrel;
        private readonly Vector3 _port;

        public MilaFirearm(PropLibrary props, Transform parent, bool isCarbine)
        {
            IsCarbine = isCarbine;
            WeaponId weapon = WeaponId.Pistol;

            if (isCarbine)
            {
                weapon = WeaponId.Carbine;
            }

            Frame = props.Build(weapon, parent, FieldRig.PartnerLayer, false);
            Magazine = Frame.Find(weapon + ".Mag");

            if (isCarbine)
            {
                _slide = Frame.Find("Carbine.Bolt");
                _port = new Vector3(.037f, .103f, .106f);
                _barrel = new Vector3(0, .099f, .62f);
                Floorplate = new Vector3(0, -.119f, .177f);
                Support = new Vector3(0, .069f, .279f);
                Frame.localScale = Vector3.one * .839f;
            }
            else
            {
                _slide = Frame.Find("Pistol.Slide");
                _port = new Vector3(.026f, .107f, .037f);
                _barrel = new Vector3(0, .091f, .213f);
                Floorplate = new Vector3(0, -.076f, -.024f);
                Support = new Vector3(-.004f, -.016f, -.013f);
                Frame.localScale = Vector3.one * .82f;
            }

            Frame.gameObject.SetActive(false);
        }

        public Transform Frame { get; }
        public Transform Magazine { get; }
        public bool IsCarbine { get; }
        public Vector3 Floorplate { get; }
        public Vector3 Support { get; }

        public float BoltTravel => -_slide.localPosition.z;

        public Vector3 GetLatch()
        {
            if (IsCarbine)
            {
                return _slide.TransformPoint(-.073f, .108f, .154f);
            }

            return Frame.TransformPoint(-.031f, .072f, .021f);
        }

        public Vector3 GetBarrel()
        {
            return Frame.TransformPoint(_barrel);
        }

        public Vector3 GetPort()
        {
            return Frame.TransformPoint(_port);
        }

        public void SetSlide(float back)
        {
            float stroke = .067f;
            if (IsCarbine)
            {
                stroke = .089f;
            }

            _slide.localPosition = Vector3.back * (stroke * back);
        }

        public void SetBore(Vector3 sight, Quaternion rotation)
        {
            Vector3 line = sight - rotation * (Vector3.up * (_barrel.y * Frame.localScale.y));
            Frame.SetLocalPositionAndRotation(line, rotation);
        }
    }
}
