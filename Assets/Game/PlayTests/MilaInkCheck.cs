using System.Collections.Generic;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.PlayTests
{
    public class MilaInkCheck
    {
        private readonly ArtLibrary _art;
        private readonly SpriteRenderer _surface;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly HashSet<string> _hands = new HashSet<string>
        {
            "MilaUpper", "MilaForearm", "MilaTrigger", "MilaBrace", "MilaSupport", "MilaMagazine",
            "MilaOpen", "MilaClasp", "MilaPinch", "MilaSoft", "MilaTense", "MilaPoint",
            "Fist", "TriggerPalm", "Support", "MagazineGrip", "FeedShell", "Sleeve", "OpenPalm",
            "Cradle", "Touch", "Pinch", "ThreadGrip", "PaperPalm", "PaperThumb",
            "HomeGrip", "SmokeGrip", "HaltPalm", "HomeSleeve"
        };

        public MilaInkCheck(ArtLibrary art, SpriteRenderer surface)
        {
            _art = art;
            _surface = surface;
        }

        public void CheckPose(string name)
        {
            Assert.AreSame(_art.Get(name), _surface.sprite);
            Assert.IsTrue(_surface.enabled);
            Assert.IsTrue(_surface.gameObject.activeInHierarchy);
            Assert.IsFalse(_surface.sharedMaterial.HasProperty("_MilaJoints"));
            Assert.IsFalse(_surface.sharedMaterial.HasProperty("_MilaSeams"));
            _surface.GetPropertyBlock(_properties);
            Assert.AreEqual(Vector4.zero, _properties.GetVector("_MilaJoints"));
        }

        public void CheckBody()
        {
            CheckPose(_surface.sprite.name);
            Transform body = _surface.transform.parent;
            Assert.IsEmpty(body.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            MeshRenderer[] renderers = body.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer renderer in renderers)
            {
                if (renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                {
                    Assert.IsFalse(renderer.GetComponent<MeshFilter>().sharedMesh.name.EndsWith("Armed"));
                    continue;
                }

                string mesh = renderer.GetComponent<MeshFilter>().sharedMesh.name;
                Assert.IsFalse(_hands.Contains(mesh), mesh);
            }
        }

        public void CheckEnamel(bool isCup)
        {
            _surface.GetPropertyBlock(_properties);
            Assert.AreEqual(isCup, _properties.GetVector("_MilaCup").z > 0);
            if (isCup)
            {
                Assert.AreSame(_art.Get("Item16").texture, _properties.GetTexture("_MilaEnamel"));
            }
        }
    }
}
