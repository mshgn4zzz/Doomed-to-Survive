using UnityEngine;

namespace Landing.World
{
    public class MilaFirearm
    {
        private readonly Vector3 _barrel;
        private readonly float _portOffset;

        public MilaFirearm(Transform parent, bool isCarbine)
        {
            IsCarbine = isCarbine;
            Frame = new GameObject("Mila • firing axis").transform;
            Frame.SetParent(parent, false);
            Flash = new GameObject("Mila • drawn muzzle").transform;
            Flash.SetParent(Frame, false);
            if (isCarbine)
            {
                _barrel = new Vector3(0, .099f, .62f) * .839f;
                _portOffset = .412f;
            }
            else
            {
                _barrel = new Vector3(0, .091f, .213f) * .82f;
                _portOffset = .132f;
            }

            Hide();
        }

        public Transform Frame { get; }
        public Transform Flash { get; }
        public bool IsCarbine { get; }

        public void Hide()
        {
            Frame.gameObject.SetActive(false);
        }

        public Vector3 GetBarrel()
        {
            return Frame.TransformPoint(_barrel);
        }

        public Vector3 GetPort()
        {
            return Flash.position - Frame.forward * _portOffset + Frame.right * .026f;
        }

        public void SetBore(Vector3 sight, Quaternion rotation)
        {
            if (Frame.gameObject.activeSelf == false)
            {
                Frame.gameObject.SetActive(true);
            }

            Vector3 line = sight - rotation * (Vector3.up * _barrel.y);
            Frame.SetLocalPositionAndRotation(line, rotation);
        }

        public void AlignFlash(PaperActor ink)
        {
            switch (ink.Current)
            {
                case "AimFront":
                    Flash.position = ink.GetMuzzle(139, 173, .49f);
                    break;

                case "AimRifleFront":
                    Flash.position = ink.GetMuzzle(139, 178, .62f);
                    break;

                case "AimSide":
                    Flash.position = ink.GetMuzzle(323, 158, .031f);
                    break;

                case "AimRifleSide":
                    Flash.position = ink.GetMuzzle(382, 169, .035f);
                    break;

                case "AimFar":
                    Flash.position = ink.GetMuzzle(301, 161, -.27f);
                    break;

                case "AimRifleFar":
                    Flash.position = ink.GetMuzzle(368, 168, -.36f);
                    break;

                case "Aim":
                    Flash.position = ink.GetMuzzle(403, 190, .035f);
                    break;

                case "AimRifle":
                    Flash.position = ink.GetMuzzle(280, 123, .032f);
                    break;

                case "Kneel":
                    Flash.position = ink.GetPaintPoint(321, 131, .04f);
                    break;

                case "KneelRifle":
                    Flash.position = ink.GetPaintPoint(339, 125, .025f);
                    break;

                case "Ready":
                    Flash.position = ink.GetPaintPoint(228, 324, .156f);
                    break;

                case "WatchRifle":
                    Flash.position = ink.GetPaintPoint(191, 282, .126f);
                    break;

                default:
                    Flash.position = GetBarrel();
                    break;
            }
        }
    }
}
