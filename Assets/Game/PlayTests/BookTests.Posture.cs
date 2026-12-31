using Landing.Application;
using Landing.World;
using NUnit.Framework;
using UnityEngine;

namespace Landing.PlayTests
{
    public partial class BookTests
    {
        private void CheckSlingOnCollar()
        {
            const int Height = 904;
            var eye = Sight.Eye.GetComponent<Camera>();
            Transform webbing = Mila.Carry.Holster.parent;
            Assert.IsTrue(Mila.Carry.Carbine.gameObject.activeInHierarchy);
            Color32[] worn = Frame.ReadScene(eye, Height);
            Color32[] bare;
            try
            {
                webbing.gameObject.SetActive(false);
                bare = Frame.ReadScene(eye, Height);
            }
            finally
            {
                webbing.gameObject.SetActive(true);
            }

            Assert.AreEqual("Idle", Mila.Actor.Ink.Current);
            int missing = 0;
            for (int level = 240; level < 261; level += 3)
            {
                Vector3 point = Mila.Actor.Ink.GetPaintPoint(205, level, 0, true);
                Vector3 pixel = eye.WorldToViewportPoint(point);
                int y = Mathf.RoundToInt(pixel.y * Height);
                int x = Mathf.RoundToInt(((pixel.x - .5f) * eye.aspect + .5f) * Height);
                int threads = 0;
                for (int column = x - 14; column <= x + 14; column++)
                {
                    int index = y * Height + column;
                    if (bare[index].r - worn[index].r > 30)
                    {
                        threads++;
                    }
                }

                if (threads < 5)
                {
                    missing++;
                }
            }

            Assert.Zero(missing, "The sling ends inside her shoulder");
            if (Mila.Poses.Parcel.Act.Reach == 0)
            {
                CheckBuckleOutsideElbow(eye, worn, bare, Height);
            }
        }

        private void CheckBuckleOutsideElbow(Camera eye, Color32[] worn, Color32[] bare, int size)
        {
            int dark = 0;
            int samples = 0;
            PaperActor ink = Mila.Actor.Ink;
            for (int level = 354; level < 419; level += 2)
            {
                float elbow = 75 - .291f * (level - 354);
                for (int side = -9; side <= 9; side += 2)
                {
                    Vector3 pixel = eye.WorldToViewportPoint(ink.GetPaintPoint(elbow + side, level, 0, true));
                    int y = Mathf.RoundToInt(pixel.y * size);
                    int x = Mathf.RoundToInt(((pixel.x - .5f) * eye.aspect + .5f) * size);
                    int index = y * size + x;
                    if (bare[index].r > 73)
                    {
                        samples++;
                        if (bare[index].r - worn[index].r > 34)
                        {
                            dark++;
                        }
                    }
                }
            }

            Assert.Greater(samples, 227);
            Assert.Less(dark, 6, "The carbine sling crosses her arm");
        }

        private void CheckElbowOutline(Transform stage)
        {
            const int Height = 904;
            var eye = Sight.Eye.GetComponent<Camera>();
            Transform layers = Mila.Actor.Ink.Surface.transform.Find("Mila • layers");
            var tail = layers.Find("Tail").GetComponent<SpriteRenderer>();
            var upper = stage.Find("Right • ink/From cuff").GetComponent<SpriteRenderer>();
            Assert.IsTrue(tail.enabled && upper.enabled);
            var uniform = new MaterialPropertyBlock();
            upper.GetPropertyBlock(uniform);
            Vector4 hinge = uniform.GetVector("_InkHinge");
            Vector3 end = new Vector3(-hinge.x, -hinge.y) / 500;
            Color32[] current = Frame.ReadScene(eye, Height);
            Color32[] without;
            try
            {
                tail.enabled = false;
                without = Frame.ReadScene(eye, Height);
            }
            finally
            {
                tail.enabled = true;
            }

            int obscured = 0;
            for (int step = 4; step <= 10; step++)
            {
                Vector3 centre = upper.transform.TransformPoint(end * (step * .1f));
                Vector3 point = eye.WorldToViewportPoint(centre);
                int x = Mathf.FloorToInt(((point.x - .5f) * eye.aspect + .5f) * Height);
                int y = Mathf.FloorToInt(point.y * Height);
                for (int row = y - 5; row <= y + 5; row++)
                {
                    for (int column = x - 5; column <= x + 5; column++)
                    {
                        int index = row * Height + column;
                        if (current[index].r + 40 < without[index].r)
                        {
                            obscured++;
                        }
                    }
                }
            }

            Assert.Zero(obscured, "Tail ink crossed the elbow during the toss");
        }

        private void CheckShadeOnTheBottle(Transform bottle)
        {
            const int Height = 775;
            var eye = Sight.Eye.GetComponent<Camera>();
            Material surface = bottle.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Matrix4x4 right = surface.GetMatrix("_ShadeRight");
            Matrix4x4 left = surface.GetMatrix("_ShadeLeft");
            Color32[] under = Frame.ReadScene(eye, Height);
            Color32[] plain;
            try
            {
                surface.SetMatrix("_ShadeRight", Matrix4x4.zero);
                surface.SetMatrix("_ShadeLeft", Matrix4x4.zero);
                plain = Frame.ReadScene(eye, Height);
            }
            finally
            {
                surface.SetMatrix("_ShadeRight", right);
                surface.SetMatrix("_ShadeLeft", left);
            }

            Vector3 centre = eye.WorldToViewportPoint(bottle.position);
            int x = Mathf.RoundToInt((centre.x - .5f) * eye.aspect * Height + .5f * Height);
            int y = Mathf.RoundToInt(centre.y * Height);
            int darker = 0;
            for (int row = Mathf.Max(0, y - 116); row < Mathf.Min(Height, y + 116); row++)
            {
                for (int column = Mathf.Max(0, x - 86); column < Mathf.Min(Height, x + 86); column++)
                {
                    int i = row * Height + column;
                    int light = plain[i].r + plain[i].g + plain[i].b;
                    int shade = under[i].r + under[i].g + under[i].b;
                    if (light - shade > 26)
                    {
                        darker++;
                    }
                }
            }

            Assert.That(darker, Is.InRange(36, 2450), "Check the finger shadows on the bottle");
        }

        private void CheckShade(Material material, Transform arm, string projection)
        {
            Matrix4x4 mapping = material.GetMatrix(projection);
            if (arm.gameObject.activeInHierarchy == false)
            {
                Assert.AreEqual(Matrix4x4.zero, mapping);
                return;
            }

            var fingers = arm.Find("Fingers").GetComponent<SpriteRenderer>();
            Assert.AreSame(fingers.sprite.texture, material.GetTexture("_MilaPrint"));
            Vector3 local = mapping.MultiplyPoint3x4(fingers.transform.position);
            Assert.Less(local.magnitude, .0002f, "Contact shadow drifted off the hand");
            Vector2 tile = fingers.sprite.rect.center / fingers.sprite.texture.width;
            Assert.Less(Vector2.Distance(tile, new Vector2(mapping.m32, mapping.m33)), .0001f);
        }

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

        private float MeasureSize(Camera lens, Transform prop)
        {
            float scale = prop.lossyScale.x;
            Vector3 width = lens.transform.up * (.05f * scale);
            Vector3 top = lens.WorldToViewportPoint(prop.position + width);
            Vector3 bottom = lens.WorldToViewportPoint(prop.position - width);
            return top.y - bottom.y;
        }

        private MeshRenderer CheckModel(Transform owner, int layer)
        {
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

        private void CheckStowage(MilaParcel scene)
        {
            Handover gift = Session.Gift;
            Transform holster = Mila.Carry.Holster;
            if (scene.Act.IsPistol == false && holster.gameObject.activeInHierarchy)
            {
                var outline = new Bounds(new Vector3(0, .057f, .08f), new Vector3(.08f, .11f, .226f));
                Vector3 centre = holster.InverseTransformPoint(scene.Prop.position);
                Assert.Greater(outline.SqrDistance(centre), .094f * .094f,
                    $"{scene.Prop.name} at {gift.Phase:F3} · {gift.Reaction:F3} through the pistol");
            }

            if (gift.IsWeapon == false)
            {
                return;
            }

            string frame = $"{gift.Weapon.Id} at {gift.Phase:F3} · {gift.Reaction:F3}";
            if (scene.Act.IsPistol)
            {
                Assert.Less(Vector3.Distance(Mila.Carry.Pistol.lossyScale, scene.Prop.lossyScale), .001f, frame);
                if (Session.PartnerArms.IsCarbineAvailable)
                {
                    CheckStrap(scene.Prop, gift);
                }

                bool isDrawing = gift.IsFromMila && gift.Phase <= .218f;
                bool isHolstering = gift.IsFromMila == false && gift.Reaction >= .903f;
                if (isDrawing || isHolstering)
                {
                    Vector3 grip = holster.InverseTransformPoint(scene.Prop.position);
                    Assert.IsTrue(holster.gameObject.activeInHierarchy, frame);
                    Assert.Less(Quaternion.Angle(holster.rotation, scene.Prop.rotation), 3, frame);
                    Assert.Less(new Vector2(grip.x, grip.y).magnitude, .012f, frame);
                    Assert.That(grip.z, Is.InRange(-.23f, .008f), frame);
                }
            }

            if (scene.Act.IsCarbine)
            {
                Assert.Less(Vector3.Distance(Mila.Carry.Carbine.lossyScale, scene.Prop.lossyScale), .001f, frame);
                bool isRemoving = gift.IsFromMila && gift.Phase < .322f;
                bool isRaising = gift.IsFromMila == false && gift.Reaction > .873f;
                if (isRemoving || isRaising)
                {
                    Vector3 pin = scene.Prop.TransformPoint(.006f, .014f, -.183f);
                    float gap = float.MaxValue;
                    foreach (Transform strap in Mila.Carry.Holster.parent)
                    {
                        if (strap.name == "SlingStrip" && strap.gameObject.activeInHierarchy)
                        {
                            gap = Mathf.Min(gap, Vector3.Distance(strap.position, pin));
                        }
                    }

                    Assert.Less(gap, .002f, frame);
                }

                bool isDrawing = gift.IsFromMila && gift.Phase < .098f;
                bool isStoring = gift.IsFromMila == false && gift.Reaction > .939f;
                if (isDrawing || isStoring)
                {
                    Transform sling = Mila.Carry.Carbine;
                    Assert.Less(Vector3.Distance(sling.position, scene.Prop.position), .021f, frame);
                    Assert.Less(Quaternion.Angle(sling.rotation, scene.Prop.rotation), 4, frame);
                }
            }
        }

        private void CheckStrap(Transform parcel, Handover gift)
        {
            var slide = new Bounds(new Vector3(0, .089f, .069f), new Vector3(.052f, .067f, .245f));
            var grip = new Bounds(new Vector3(0, -.01f, -.018f), new Vector3(.043f, .128f, .068f));
            float closest = float.MaxValue;
            Vector3 point = Vector3.zero;
            int links = 0;
            foreach (Transform strap in Mila.Carry.Holster.parent)
            {
                if (strap.name != "SlingStrip" || strap.gameObject.activeInHierarchy == false)
                {
                    continue;
                }

                links++;
                Vector3 a = parcel.InverseTransformPoint(strap.position);
                Vector3 b = parcel.InverseTransformPoint(strap.TransformPoint(Vector3.forward));
                for (int i = 0; i <= 32; i++)
                {
                    Vector3 pin = Vector3.Lerp(a, b, i / 32f);
                    if (gift.IsWeapon)
                    {
                        float clearance = Mathf.Min(slide.SqrDistance(pin), grip.SqrDistance(pin));
                        closest = Mathf.Min(closest, clearance);
                        continue;
                    }

                    if (pin.y < -.112f || pin.y > .14f)
                    {
                        continue;
                    }

                    float level = Mathf.InverseLerp(-.093f, .081f, pin.y);
                    float u = pin.x / (.135f + .048f * level);
                    float v = pin.z / (.067f + .031f * level);
                    float norm = u * u + v * v;
                    if (norm < closest)
                    {
                        closest = norm;
                        point = pin;
                    }
                }
            }

            Assert.AreEqual(5, links);
            if (gift.IsWeapon)
            {
                Assert.Greater(closest, .013f * .013f, $"Carbine sling through pistol at " +
                    $"{gift.Phase:F3} + {gift.Reaction:F3}");
                return;
            }

            Assert.Greater(closest, 1.03f, $"Carbine sling through bag at {point:F3} " +
                $"phase {gift.Phase:F3} + {gift.Reaction:F3}");
        }

        private void CheckRim(MilaParcel scene)
        {
            Handover gift = Session.Gift;
            if (gift.IsBundle == false)
            {
                return;
            }

            if (Session.PartnerArms.IsCarbineAvailable)
            {
                CheckStrap(scene.Prop, gift);
            }

            bool isLifting = gift.IsFromMila && gift.Phase >= .245f && gift.Phase <= .47f;
            bool isStowing = gift.IsFromMila == false && gift.Reaction >= .793f && gift.Reaction <= .88f;
            if (isLifting == false && isStowing == false)
            {
                return;
            }

            Transform bag = scene.Prop;
            Vector3 palm = bag.parent.TransformPoint(scene.Act.Right.Contact);
            Vector3 rim = bag.InverseTransformPoint(palm);
            float across = rim.x / .183f;
            float depth = rim.z / .098f;
            string frame = $"{gift.Phase:F3} · {gift.Reaction:F3} · {rim:F3}";
            Assert.That(rim.y, Is.InRange(.062f, .103f), frame);
            Assert.That(across * across + depth * depth, Is.InRange(.79f, 1.32f), frame);
            Assert.Less(rim.z, -.052f, frame);
        }

        private void CheckPosture()
        {
            MilaParcel scene = Mila.Poses.Parcel;
            if (scene.IsExchanging == false || scene.Prop == null)
            {
                return;
            }

            if (_markings == null)
            {
                _markings = new GesturePage();
            }

            Transform stage = scene.Prop.parent;
            var eye = Sight.Eye.GetComponent<Camera>();
            CheckRim(scene);
            CheckCupHandle(scene);
            CheckStowage(scene);
            CheckWrist(eye, stage.Find("Right • ink"), scene.Act.Right, scene.Act.Reach, _rightArm);
            CheckWrist(eye, stage.Find("Left • ink"), scene.Act.Left, scene.Act.Support, _leftArm);
        }

        private void CheckWrist(Camera eye, Transform arm, WristPose pose, float reachAmount, WristTrack trace)
        {
            Assert.AreEqual(reachAmount > 0, arm.gameObject.activeInHierarchy);
            if (reachAmount <= 0)
            {
                return;
            }

            Transform grip = arm.Find("Fingers");
            Vector2 socket = _markings.GetSocket(pose.Drawing);
            Vector2 elbow = MeasureAnglePoint(eye, arm.Find("Forearm").position);
            Vector2 wrist = MeasureAnglePoint(eye, grip.TransformPoint(socket * .002f));
            Vector2 palm = MeasureAnglePoint(eye, grip.position);
            Vector2 sleeve = MeasureAnglePoint(eye, arm.Find("From cuff").position);
            Vector2 origin = MeasureAnglePoint(eye, arm.position);
            Vector2 mark = MeasureAnglePoint(eye, arm.position + Vector3.up * .177f);
            float scale = 50 / Vector2.Distance(origin, mark);
            trace.Follow(Session.Gift, grip.rotation, (elbow - sleeve) * scale, arm.name);
            float upper = Vector2.Distance(sleeve, elbow);
            float lower = Vector2.Distance(wrist, elbow);
            float reach = Vector2.Distance(palm, elbow);
            float length = Vector2.Distance(palm, wrist);
            float bend = Vector2.Angle(wrist - elbow, palm - wrist);
            float extension = Vector2.Distance(palm, sleeve) * scale;
            if (bend > 49 || reach <= length || length <= 0 || upper > length * 3.883f ||
                lower > length * 3.58f || extension > 106)
            {
                Handover gift = Session.Gift;
                Assert.Fail($"{Mila.Poses.Parcel.Prop.name}, {arm.name}, {pose.Drawing} at " +
                    $"{gift.Phase:F3} + {gift.Reaction:F3}, " +
                    $"span {extension:F2}, bend {bend:F2}, reach {reach:F1}, " +
                    $"upper {upper:F1}, lower {lower:F1}, hand {length:F1}");
            }
        }

        private Vector2 MeasureAnglePoint(Camera eye, Vector3 position)
        {
            Vector3 point = eye.WorldToViewportPoint(position);
            return new Vector2(point.x * eye.aspect, point.y) * eye.pixelHeight;
        }

        private void CheckHand(Transform stage, string label)
        {
            Transform arm = stage.Find(label);
            Assert.IsNotNull(arm);
            Assert.AreEqual(0, arm.GetComponentsInChildren<MeshRenderer>().Length);
            Assert.AreEqual(4, arm.GetComponentsInChildren<SpriteRenderer>(true).Length);
            Assert.IsTrue(arm.Find("Fingers").GetComponent<SpriteRenderer>().enabled);
            Assert.IsTrue(arm.Find("Forearm").GetComponent<SpriteRenderer>().enabled);
        }
    }
}
