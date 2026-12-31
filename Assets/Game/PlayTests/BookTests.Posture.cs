using Landing.Presentation;
using VContainer;
using Landing.World;
using NUnit.Framework;
using UnityEngine;

namespace Landing.PlayTests
{
    public partial class BookTests
    {
        private void CheckLining(Transform bag)
        {
            var coat = bag.GetComponent<MeshRenderer>();
            var properties = new MaterialPropertyBlock();
            coat.GetPropertyBlock(properties);
            int seats = (int)properties.GetFloat("_LoadCount");
            Assert.That(seats, Is.InRange(2, 6));
            Vector4[] weights = properties.GetVectorArray("_LoadShades");
            Assert.AreEqual(6, weights.Length);
            for (int i = 0; i < seats; i++)
            {
                Assert.That(weights[i].w, Is.InRange(.009f, .073f));
            }
        }

        private void CheckIllustration(string key)
        {
            CheckPosture();
            Drawing.CheckHeldDrawing();
            Assert.IsTrue(Mila.Poses.Parcel.IsIllustrated, key);
            Assert.AreEqual(key, Mila.Actor.Ink.Current);
            Assert.AreEqual(key.Substring(0, key.Length - 1), Mila.Actor.Ink.Surface.sprite.texture.name);
            Assert.IsNull(Scope.Resolve<PaperHands>().Equipment.Prop);
        }

        private MeshRenderer CheckModel(Transform owner, int layer)
        {
            Assert.IsNotNull(owner, $"No model for {Session.Gift.Item} during {Mila.Actor.Ink.Current}");
            Assert.AreEqual(0, owner.GetComponentsInChildren<SpriteRenderer>().Length);
            MeshRenderer[] parts = owner.GetComponentsInChildren<MeshRenderer>();
            Assert.IsNotEmpty(parts);
            bool isSolid = false;
            foreach (MeshRenderer piece in parts)
            {
                Assert.AreEqual(layer, piece.gameObject.layer);
                Assert.AreEqual(layer == FieldRig.PartnerLayer,
                    piece.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On);
                Mesh mesh = piece.GetComponent<MeshFilter>().sharedMesh;
                Vector3 size = mesh.bounds.size;
                if (piece.enabled && Mathf.Min(size.x, size.y, size.z) > .003f)
                {
                    isSolid = true;
                }
            }

            Assert.IsTrue(isSolid, owner.name);
            return parts[0];
        }

        private void CheckPosture()
        {
            PaperActor ink = Mila.Actor.Ink;
            Assert.IsNotNull(ink.Surface.sprite);
            Assert.AreEqual(ink.Current, ink.Surface.sprite.name);
            Assert.AreEqual(1, ink.Pivot.GetComponentsInChildren<SpriteRenderer>(true).Length);
            Assert.AreEqual(Vector3.zero, ink.Pivot.localPosition);
            Assert.AreEqual(0, ink.Stance.x);
            Assert.AreEqual(0, ink.Stance.y);
            Assert.AreEqual(0, ink.Stance.z);
            if (Mila.Poses.Parcel.IsExchanging)
            {
                Assert.IsFalse(ink.Surface.flipX);
            }
        }
    }
}
