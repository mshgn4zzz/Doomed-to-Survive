using Landing.Application;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;

namespace Landing.PlayTests
{
    public partial class BookTests
    {
        private void CheckCupHandle(MilaParcel scene)
        {
            Handover gift = Session.Gift;
            if (gift.IsWeapon || gift.IsBundle || gift.IsInventory == false ||
                gift.Item != Item.Broth && gift.Item != Item.SweetDrink)
            {
                return;
            }

            bool isTaking = gift.IsFromMila && gift.Phase >= .205f && gift.Phase <= .519f;
            bool isReturning = gift.IsFromMila == false && gift.Reaction >= .192f && gift.Reaction <= .917f;
            if (isTaking || isReturning)
            {
                Transform cup = scene.Prop;
                Vector3 palm = cup.parent.TransformPoint(scene.Act.Right.Contact);
                Vector3 socket = cup.InverseTransformPoint(palm);
                Vector3 handle = new Vector3(-.069f, .005f, -.016f);
                Assert.Less(Vector3.Distance(socket, handle), .004f, gift.Item + " " + socket);
            }
        }

        private void CheckReturningGrip(Item item, float phase)
        {
            const int Piece = 26;
            const int Hand = 27;

            Transform prop = Mila.Poses.Parcel.Prop;
            Transform fingers = prop.parent.Find("Right • ink/Fingers");
            var lens = new GameObject("Mila • finger contact").AddComponent<Camera>();
            lens.enabled = false;
            lens.backgroundColor = Color.magenta;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.aspect = 1;
            lens.fieldOfView = 21;
            lens.nearClipPlane = .03f;
            lens.transform.position = Sight.Eye.position;
            lens.transform.LookAt(fingers.position);

            Renderer[] parts = prop.GetComponentsInChildren<Renderer>();
            int[] layers = new int[parts.Length];
            int old = fingers.gameObject.layer;
            for (int i = 0; i < parts.Length; i++)
            {
                layers[i] = parts[i].gameObject.layer;
                parts[i].gameObject.layer = Piece;
            }

            try
            {
                fingers.gameObject.layer = Hand;
                lens.cullingMask = 1 << Hand;
                Color32[] hand = Frame.ReadScene(lens, 256);
                lens.cullingMask = 1 << Piece;
                Color32[] model = Frame.ReadScene(lens, 256);
                float overlap = MeasureOverlap(hand, model);
                float minimum = .571f;
                if (item == Item.Tablets)
                {
                    minimum = .467f;
                }

                Assert.Greater(overlap, minimum, $"{item} at {phase:F3}");
            }
            finally
            {
                fingers.gameObject.layer = old;
                for (int i = 0; i < parts.Length; i++)
                {
                    parts[i].gameObject.layer = layers[i];
                }

                Object.Destroy(lens.gameObject);
            }
        }

        private float MeasureOverlap(Color32[] hand, Color32[] prop)
        {
            int painted = 0;
            int covered = 0;
            int objectSize = 0;
            for (int i = 0; i < hand.Length; i++)
            {
                bool isPalm = hand[i].r < 222 || hand[i].b < 222;
                bool isItem = prop[i].r < 222 || prop[i].b < 222;
                if (isItem)
                {
                    objectSize++;
                }

                if (isPalm)
                {
                    painted++;
                    if (isItem)
                    {
                        covered++;
                    }
                }
            }

            return (float)covered / Mathf.Max(1, Mathf.Min(painted, objectSize));
        }
    }
}
