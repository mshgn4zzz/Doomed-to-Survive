#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public partial class MilaStudyTests
    {
        private const int LensSize = 448;

        [UnityTest]
        public IEnumerator MaintainHeadProportionsAtBothEdgesOfThePlayersView()
        {
            yield return OpenMap();
            Transform ink = _sprite.Surface.transform;
            int layer = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink);
            camera.fieldOfView = 97;

            try
            {
                var poses = new[] { StudyMotion.Pose, StudyMotion.Walk, StudyMotion.Run, StudyMotion.Sneak };
                foreach (StudyMotion motion in poses)
                {
                    CheckSideViews(camera, motion, false);
                    yield return null;
                    CheckSideViews(camera, motion, true);
                    yield return null;
                }
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }
        }

        private void CheckSideViews(Camera camera, StudyMotion motion, bool isLayered)
        {
            const float Angle = 37;
            float expectedScale = 1 / Mathf.Cos(Mathf.Deg2Rad * Angle);
            var view = new StudyPlayback();
            view.Advance(new FieldInput { Selected = (int)motion + 1, IsMap = isLayered }, 0);
            Transform body = _floor.Illustration;
            Vector3 eye = body.position + Vector3.up * 1.38f + Vector3.back * 2.26f;
            camera.transform.position = eye;
            _sight.Eye.position = eye;
            float rate = 8;
            if (motion == StudyMotion.Run)
            {
                rate = 10.5f;
            }
            else if (motion == StudyMotion.Sneak)
            {
                rate = 5.2f;
            }

            _sprite.Reset();
            view.Advance(default, .36f / rate);
            var sizes = new Vector2[8];
            using (var patterns = new InkPatterns())
            {
                for (int step = 0; step < 4; step++)
                {
                    for (int angle = 0; angle < 360; angle += 45)
                    {
                        body.rotation = Quaternion.Euler(0, 180f - angle, 0);
                        _sprite.Show(view, eye);
                        SpriteRenderer surface = _sprite.Surface;
                        InkPiece[] parts = patterns.GetPieces(surface.sprite);
                        InkPiece head = System.Array.Find(parts, part => part.Name == "Head");
                        float neck = head.Offset.y * surface.transform.lossyScale.y;
                        float centred = GetHeadWidth(camera, 0, neck);
                        int column = angle / 45;
                        if (step == 0)
                        {
                            sizes[column] = new Vector2(centred, centred);
                        }

                        sizes[column].x = Mathf.Min(sizes[column].x, centred);
                        sizes[column].y = Mathf.Max(sizes[column].y, centred);
                        float desired = centred * expectedScale;
                        Assert.Greater(desired, 32);
                        foreach (float side in new[] { -Angle, Angle })
                        {
                            float width = GetHeadWidth(camera, side, neck);
                            string detail = $"{surface.sprite.name} {angle}° at {side}°, layers {isLayered}";
                            Assert.That(width / desired, Is.InRange(.915f, 1.085f), detail);
                        }
                    }

                    if (motion == StudyMotion.Pose)
                    {
                        break;
                    }

                    view.Advance(default, 1 / rate);
                }
            }

            for (int i = 0; i < sizes.Length; i++)
            {
                Vector2 range = sizes[i];
                Assert.LessOrEqual(range.y, range.x * 1.08f + 2,
                    $"{motion} {i * 45}° over four steps, layers {isLayered}, head width {range}");
            }
        }

        [UnityTest]
        public IEnumerator MatchHerStandingPortraitWhenSheRunsReloadsEatsAndTreatsHerself()
        {
            yield return OpenMap();
            Transform model = _floor.Illustration;
            SpriteRenderer ink = _sprite.Surface;
            int layer = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink.transform);
            Vector3 eye = model.position + Vector3.back * 2.92f + Vector3.up * 1.37f;
            camera.fieldOfView = 28;
            camera.transform.position = eye;
            _sight.Eye.position = eye;
            model.rotation = Quaternion.Euler(0, 180, 0);

            var checkedPoses = new HashSet<string>();
            string detail = "";
            try
            {
                _sprite.Reset();
                _sprite.Show(new StudyPlayback(), eye);
                float normal = GetHeadWidth(camera, 0, 1.297f);
                Assert.Greater(normal, 90);
                using (var patterns = new InkPatterns())
                {
                    foreach ((StudyMotion action, int yaw, int samples) in GetPortraitSamples())
                    {
                        model.rotation = Quaternion.Euler(0, 180 - yaw, 0);
                        var view = new StudyPlayback();
                        var input = new FieldInput { Selected = (int)action + 1 };
                        if (action >= StudyMotion.Talk)
                        {
                            input.IsPack = true;
                            input.Selected -= (int)StudyMotion.Talk;
                        }

                        view.Advance(input, 0);
                        for (int tick = 0; tick < samples; tick++)
                        {
                            _sprite.Show(view, eye);
                            string name = ink.sprite.name;
                            if (action == StudyMotion.Roll)
                            {
                                Assert.AreEqual("Idle", name);
                                Assert.AreSame(_sprite.Poses.Craft, _sprite.Poses.Gesture);
                                Transform roll = _sprite.Transform.Find(
                                    "Mila • interaction points/Mila • field repairs/BandageRoll");
                                Assert.IsTrue(roll.gameObject.activeInHierarchy);
                            }

                            if (checkedPoses.Add(name))
                            {
                                InkPiece[] parts = patterns.GetPieces(ink.sprite);
                                InkPiece head = System.Array.Find(parts, part => part.Name == "Head");
                                float neck = head.Offset.y * ink.transform.lossyScale.y;
                                float full = GetHeadWidth(camera, 0, neck);
                                view.Advance(new FieldInput { IsMap = true }, 0);
                                _sprite.Show(view, eye);
                                float layered = GetHeadWidth(camera, 0, neck);
                                view.Advance(new FieldInput { IsMap = true }, 0);
                                if (Mathf.Max(full, layered) > normal * 1.08f ||
                                    Mathf.Min(full, layered) < normal * .9f)
                                {
                                    detail += $"{name} {full}/{layered} vs {normal}. ";
                                }
                            }

                            view.Advance(default, 1f / 16);
                        }

                        yield return null;
                    }
                }
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }

            CollectionAssert.IsSubsetOf(new[] { "Swallow", "StewEat", "Wrap2", "AidKit3", "Dose", "Idle",
                "Reload", "Blink", "RunFront1", "RunNear3", "Sprint4", "AimFront", "Aim",
                "AimSide", "AimFar", "AimBack", "AimRifleFront", "AimRifle", "AimRifleSide", "AimRifleFar",
                "AimRifleBack", "ReloadFront", "ReloadSide", "ReloadFar", "ReloadBack", "ReloadRifleFront",
                "ReloadRifle", "ReloadRifleSide", "ReloadRifleFar", "ReloadRifleBack",
                "BraceRifleFront", "BraceRifleNear", "BraceRifleSide", "BraceRifleFar", "BraceRifleBack" },
                checkedPoses);
            Assert.IsEmpty(detail);
        }

        private IEnumerable<(StudyMotion motion, int yaw, int samples)> GetPortraitSamples()
        {
            for (StudyMotion action = StudyMotion.Talk; action <= StudyMotion.Defend; action++)
            {
                yield return (action, 0, 53);
            }

            yield return (StudyMotion.Listen, 0, 8);
            for (int yaw = 0; yaw <= 180; yaw += 45)
            {
                if (yaw <= 90)
                {
                    yield return (StudyMotion.Run, yaw, 8);
                }

                yield return (StudyMotion.Pistol, yaw, 44);
                yield return (StudyMotion.Carbine, yaw, 44);
                yield return (StudyMotion.Defend, yaw, 15);
            }
        }

        [UnityTest]
        public IEnumerator KeepTheHeadOverTheBodyWhileCirclingACrafterOrPatient()
        {
            yield return OpenMap();
            Transform model = _floor.Illustration;
            SpriteRenderer ink = _sprite.Surface;
            int layer = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink.transform);
            Vector3 eye = model.position + Vector3.back * 2.92f + Vector3.up * 1.37f;
            camera.fieldOfView = 42;
            camera.transform.position = eye;
            camera.transform.LookAt(model.position + Vector3.up * .94f);
            var region = new FootprintRegion(LensSize);
            string failures = "";
            try
            {
                using (var patterns = new InkPatterns())
                {
                    for (StudyMotion action = StudyMotion.Drink; action <= StudyMotion.Roll; action++)
                    {
                        foreach (float time in new[] { .284f, .681f, 1.244f })
                        {
                            _sprite.Reset();
                            var view = new StudyPlayback();
                            int slot = (int)action - (int)StudyMotion.Talk + 1;
                            view.Advance(new FieldInput { Selected = slot, IsPack = true }, 0);
                            view.Advance(default, time);
                            float facing = 0;
                            foreach (int angle in new[] { 0, 90, 180, 270 })
                            {
                                model.rotation = Quaternion.Euler(0, 180 - angle, 0);
                                _sight.Eye.position = eye;
                                _sprite.Show(view, eye);
                                InkPiece[] parts = patterns.GetPieces(ink.sprite);
                                InkPiece head = System.Array.Find(parts, part => part.Name == "Head");
                                float neck = head.Offset.y * ink.transform.lossyScale.y;
                                Vector3 face = model.position + Vector3.up * (neck + .156f);
                                region.MeasureIslands(_frame.ReadScene(camera, LensSize));
                                float column = region.GetCentreAtHeight(camera, face, .09f);
                                if (angle == 0)
                                {
                                    facing = column;
                                }

                                float drift = Mathf.Abs(column - facing);
                                if (drift > .044f)
                                {
                                    failures += $"{ink.sprite.name} at {angle}° moves sideways by {drift:F3}m. ";
                                }
                            }
                        }

                        yield return null;
                    }
                }
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }

            Assert.IsEmpty(failures);
        }

        [UnityTest]
        public IEnumerator RemoveTheOriginalChinAndHairWhenSheLooksOverHerShoulder()
        {
            yield return OpenMap();
            Transform model = _floor.Illustration;
            SpriteRenderer ink = _sprite.Surface;
            int layer = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink.transform);
            Vector3 eye = model.position + Vector3.back * 1.53f + Vector3.up * 1.185f;
            camera.fieldOfView = 42;
            camera.transform.position = eye;
            camera.transform.rotation = Quaternion.identity;
            _sight.Eye.position = eye;
            var region = new FootprintRegion(LensSize);
            var view = new StudyPlayback();
            view.Advance(new FieldInput { Selected = (int)StudyMotion.Run + 1, IsPoint = true }, 0);

            int remaining = 0;
            string detail = "";
            try
            {
                for (int step = 0; step < 4; step++)
                {
                    foreach (int angle in new[] { 45, 135, 225, 315 })
                    {
                        model.rotation = Quaternion.Euler(0, 180f - angle, 0);
                        _sprite.Show(view, eye);
                        Assert.IsTrue(view.IsWatching);
                        SpriteRenderer face = GetLayer("Head");
                        Assert.AreNotEqual(ink.sprite.name + " • Head", face.sprite.name);
                        try
                        {
                            face.enabled = false;
                            region.MeasureIslands(_frame.ReadScene(camera, LensSize));
                        }
                        finally
                        {
                            face.enabled = true;
                        }

                        Assert.Greater(region.AttachedCount, 2000, ink.sprite.name);
                        int count = region.CountHeadFragments(camera, ink);
                        if (count > 0)
                        {
                            detail += $"{ink.sprite.name} at {angle}° had {count} pixels. ";
                            remaining += count;
                        }
                    }

                    view.Advance(default, 1 / 10.5f);
                    yield return null;
                }
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }

            Assert.Zero(remaining, detail);
        }

        [UnityTest]
        public IEnumerator MatchTheOutlineOfEveryPaintedStepWithAndWithoutLayers()
        {
            yield return OpenMap();
            Transform surface = _sprite.Surface.transform;
            int layer = surface.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(surface);
            camera.fieldOfView = 43;
            Transform model = _floor.Illustration;
            Vector3 eye = model.position + Vector3.back * 2.71f + Vector3.up * 1.33f;
            camera.transform.position = eye;
            camera.transform.LookAt(model.position + Vector3.up * .86f);
            _sight.Eye.position = eye;
            try
            {
                yield return CheckLayerOutline(camera, StudyMotion.Walk, 8);
                yield return CheckLayerOutline(camera, StudyMotion.Run, 10.5f);
                yield return CheckLayerOutline(camera, StudyMotion.Sneak, 5.2f);
            }
            finally
            {
                surface.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }
        }

        private IEnumerator CheckLayerOutline(Camera camera, StudyMotion motion, float rate)
        {
            var playback = new StudyPlayback();
            playback.Advance(new FieldInput { Selected = (int)motion + 1 }, .21f / rate);
            _sprite.Reset();
            for (int step = 0; step < 4; step++)
            {
                for (int angle = 0; angle < 360; angle += 45)
                {
                    _floor.Illustration.rotation = Quaternion.Euler(0, 180f - angle, 0);
                    _sprite.Show(playback, _sight.Eye.position);
                    Color32[] before = _frame.ReadScene(camera, LensSize);
                    Sprite art = _sprite.Surface.sprite;
                    playback.Advance(new FieldInput { IsMap = true }, 0);
                    _sprite.Show(playback, _sight.Eye.position);
                    Assert.IsTrue(_sprite.Surface.forceRenderingOff);
                    Assert.AreSame(art, _sprite.Surface.sprite);
                    Color32[] after = _frame.ReadScene(camera, LensSize);
                    string context = $"{art.name} at {angle}°";
                    int missing = CountOutside(before, after);
                    int extra = CountOutside(after, before);
                    Assert.LessOrEqual(missing, 20, context);
                    Assert.LessOrEqual(extra, 20, context);
                    playback.Advance(new FieldInput { IsMap = true }, 0);
                }

                playback.Advance(default, 1 / rate);
                yield return null;
            }
        }

        private int CountOutside(Color32[] sample, Color32[] target)
        {
            int outside = 0;
            for (int i = 0; i < sample.Length; i++)
            {
                if (IsInk(sample[i], sample[0]) && IsInk(target[i], target[0]) == false &&
                    HasNeighbour(target, i) == false)
                {
                    outside++;
                }
            }

            return outside;
        }

        private bool HasNeighbour(Color32[] target, int index)
        {
            int x = index % LensSize;
            int y = index / LensSize;
            for (int row = Mathf.Max(0, y - 2); row <= Mathf.Min(LensSize - 1, y + 2); row++)
            {
                for (int col = Mathf.Max(0, x - 2); col <= Mathf.Min(LensSize - 1, x + 2); col++)
                {
                    if (IsInk(target[row * LensSize + col], target[0]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private float GetHeadWidth(Camera camera, float side, float neck)
        {
            camera.transform.rotation = Quaternion.Euler(0, side, 0);
            Color32[] pixels = _frame.ReadScene(camera, LensSize);
            float projected = camera.WorldToViewportPoint(_floor.Illustration.position + Vector3.up * (neck + .057f)).y;
            int lower = Mathf.RoundToInt(projected * LensSize);
            int widest = 0;
            for (int y = lower; y < LensSize; y++)
            {
                int run = 0;
                for (int x = 0; x < LensSize; x++)
                {
                    if (IsInk(pixels[y * LensSize + x], pixels[0]) == false)
                    {
                        run = 0;
                        continue;
                    }

                    if (x == 0 || x == LensSize - 1)
                    {
                        Assert.Fail("Clipped head");
                    }

                    run++;
                    widest = Mathf.Max(widest, run);
                }
            }

            return widest;
        }
    }
}
#endif
