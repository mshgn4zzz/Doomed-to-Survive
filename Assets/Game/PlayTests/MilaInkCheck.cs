using System.Collections.Generic;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.PlayTests
{
    public partial class MilaInkCheck
    {
        private const string Stage = "Mila • interaction points/Mila • present/";
        private readonly WristTrack _right = new WristTrack();
        private readonly WristTrack _left = new WristTrack();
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

        public void FollowHands()
        {
            Transform root = _surface.transform.parent;
            _right.Follow(root.Find(Stage + "Right • ink"));
            _left.Follow(root.Find(Stage + "Left • ink"));
        }

        public void CheckElbows(float minimum)
        {
            CheckBend("Right", minimum);
            CheckBend("Left", minimum);
        }

        public void CheckGrip(Transform eye, Vector3 contact, bool isRight)
        {
            CheckPose("Idle");
            Assert.IsTrue(_surface.forceRenderingOff);
            string arm = "Left • ink/";
            if (isRight)
            {
                arm = "Right • ink/";
            }

            Transform hand = _surface.transform.parent.Find(Stage + arm + "Fingers");
            Assert.IsNotNull(hand, arm);
            Assert.IsTrue(hand.gameObject.activeInHierarchy);
            var fingers = hand.GetComponent<SpriteRenderer>();
            Assert.IsTrue(fingers.enabled);
            Assert.IsNotNull(fingers.sprite);
            Vector3 look = contact - eye.position;
            Vector3 actual = hand.position - eye.position;
            float distance = Vector3.Cross(look, actual.normalized).magnitude;
            Assert.Less(distance, .025f, arm + contact.ToString("F4"));
            Assert.Less(actual.magnitude, look.magnitude + .004f);
        }

        public Transform GetTool(string name)
        {
            Transform tool = _surface.transform.parent.Find("Mila • interaction points/Mila • field repairs/" + name);
            Assert.IsNotNull(tool);
            Assert.IsTrue(tool.gameObject.activeInHierarchy);
            return tool;
        }

        public void CheckPour(Transform eye, bool isHolding = true)
        {
            Transform green = GetTool("PipeWater");
            Transform clear = GetTool("WaterBottle");
            if (isHolding)
            {
                CheckGrip(eye, green.TransformPoint(0, -.044f, 0), true);
            }

            CheckGrip(eye, clear.TransformPoint(0, .04f, 0), false);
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

        private void CheckBend(string side, float minimum)
        {
            Transform arm = _surface.transform.parent.Find(Stage + side + " • ink/Forearm");
            var front = arm.GetComponent<SpriteRenderer>();
            Assert.IsTrue(front.enabled && arm.gameObject.activeInHierarchy);
            front.GetPropertyBlock(_properties);
            Vector4 curve = _properties.GetVector("_InkHinge");
            var toSleeve = new Vector2(curve.x, curve.y);
            var toHand = new Vector2(curve.z, curve.w);
            float fold = Vector2.Angle(toSleeve, toHand);
            Assert.Greater(fold, minimum, side + " forearm hides the entire upper arm");
        }
    }
}
