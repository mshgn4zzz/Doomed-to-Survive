#if UNITY_EDITOR
using System.Collections;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public partial class MilaStudyTests
    {
        [UnityTest]
        public IEnumerator KeepBothFeetJoinedToTheBodyDuringEachStepAndTurn()
        {
            yield return CheckWalkingSilhouette(false);
        }

        [UnityTest]
        public IEnumerator MaintainConnectedFootworkWhenUsingIndividualSpriteParts()
        {
            yield return CheckWalkingSilhouette(true);
        }

        [UnityTest]
        public IEnumerator LookTowardsTheCameraWithoutLosingTheNeckOrTheFootContacts()
        {
            yield return CheckWalkingSilhouette(true, true);
        }

        [UnityTest]
        public IEnumerator KeepBothWristsAttachedThroughoutShotsAndMagazineChanges()
        {
            yield return OpenMap();
            Transform surface = _sprite.Surface.transform;
            int original = surface.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(surface);
            var region = new FootprintRegion(BootSize);
            try
            {
                yield return CheckGunHands(camera, region, StudyMotion.Pistol);
                yield return CheckGunHands(camera, region, StudyMotion.Carbine);
            }
            finally
            {
                surface.gameObject.layer = original;
                Object.Destroy(camera.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator KeepTheCheeksRoundWhenTheChinDropsToChestHeight()
        {
            yield return OpenMap();
            yield return Press(Key.Digit4);
            Assert.AreEqual("LowFront", _sprite.Surface.sprite.name);
            var map = Properties().GetTexture("_Relief") as RenderTexture;
            Assert.IsNotNull(map);
            var patch = new Texture2D(38, 17, TextureFormat.RGBA32, false, true);
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderTexture.active = map;
                var area = new Rect(Mathf.Round(map.width * .565f) - 19, Mathf.Round(map.height * .666f), 38, 17);
                patch.ReadPixels(area, 0, 0);
                Color32[] pixels = patch.GetPixels32();
                int peaks = 0;
                foreach (Color32 pixel in pixels)
                {
                    if (Mathf.Abs(pixel.r - 128) > 61 || Mathf.Abs(pixel.g - 128) > 61)
                    {
                        peaks++;
                    }
                }

                Assert.Less(peaks, pixels.Length / 10, "Steep relief across Mila's upper lip and cheeks");
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(patch);
            }
        }

        [UnityTest]
        public IEnumerator UseTheDrawnAnklesWhenInspectingAnAimWithoutADirectionalRow()
        {
            yield return OpenMap();
            var point = new GameObject("Mila • fixed weapon view");
            try
            {
                var image = new PaperActor(_scope.Resolve<ArtLibrary>(), point.transform, 1.77f, "Idle", true);
                var properties = new MaterialPropertyBlock();
                foreach (string pose in new[] { "Aim", "AimRifle" })
                {
                    image.ShowPose(pose, false, 1, Vector3.back, Vector4.zero);
                    image.Surface.GetPropertyBlock(properties);
                    Assert.AreEqual(Vector4.zero, properties.GetVector("_Footing"));
                    Assert.AreEqual(Vector4.zero, properties.GetVector("_StepCut"));
                }
            }
            finally
            {
                Object.Destroy(point);
            }
        }

        [UnityTest]
        public IEnumerator KeepTheAimAndFacialDetailsOffBothLegSprites()
        {
            yield return OpenMap();
            Transform surface = _sprite.Surface.transform;
            int original = surface.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(surface);
            var view = new StudyPlayback();
            view.Advance(new FieldInput { Selected = (int)StudyMotion.Escort + 1, IsMap = true }, 0);
            Transform body = _floor.Illustration;
            Vector3 eye = body.position + Vector3.back * 2.71f + Vector3.up * 1.33f;
            var silhouette = new FootprintRegion(LensSize);
            camera.fieldOfView = 43;
            camera.transform.position = eye;
            camera.transform.LookAt(body.position + Vector3.up * .86f);
            body.rotation = Quaternion.Euler(0, 180, 0);
            _sight.Eye.position = eye;
            _sprite.Reset();
            try
            {
                for (int step = 0; step < 4; step++)
                {
                    _sprite.Show(view, eye);
                    Assert.AreEqual("WatchRifle", _sprite.Surface.sprite.name);
                    Color32[] before = _frame.ReadScene(camera, LensSize);
                    silhouette.MeasureIslands(before);
                    Assert.Greater(silhouette.AttachedCount, 5000);
                    ClearFacialDetails(GetLayer("LeftLeg"));
                    ClearFacialDetails(GetLayer("RightLeg"));
                    Color32[] after = _frame.ReadScene(camera, LensSize);
                    int changed = 0;
                    for (int i = 0; i < before.Length; i++)
                    {
                        if (Mathf.Abs(before[i].r - after[i].r) > 4 || Mathf.Abs(before[i].g - after[i].g) > 4 ||
                            Mathf.Abs(before[i].b - after[i].b) > 4)
                        {
                            changed++;
                        }
                    }

                    Assert.Zero(changed, $"Facial detail on the legs at step {step}");
                    view.Advance(default, 1f / 5.2f);
                }
            }
            finally
            {
                surface.gameObject.layer = original;
                Object.Destroy(camera.gameObject);
            }
        }

        private void ClearFacialDetails(SpriteRenderer layer)
        {
            var properties = new MaterialPropertyBlock();
            layer.GetPropertyBlock(properties);
            properties.SetVector("_MilaFace", Vector4.zero);
            properties.SetVector("_MilaPupils", Vector4.zero);
            properties.SetVector("_MilaIntent", Vector4.zero);
            layer.SetPropertyBlock(properties);
        }

        private Camera CreateSilhouetteCamera(Transform surface)
        {
            const int Ink = 30;
            var camera = new GameObject("Mila • silhouette").AddComponent<Camera>();
            camera.enabled = false;
            camera.aspect = 1;
            camera.fieldOfView = 59;
            camera.cullingMask = 1 << Ink;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.magenta;
            surface.gameObject.layer = Ink;
            return camera;
        }

        private IEnumerator CheckGunHands(Camera camera, FootprintRegion region, StudyMotion motion)
        {
            Transform model = _floor.Illustration;
            Vector3 eye = model.position + Vector3.back * 2.71f + Vector3.up * 1.54f;
            camera.fieldOfView = 50;
            camera.transform.position = eye;
            camera.transform.LookAt(model.position + Vector3.up * .86f);
            var playback = new StudyPlayback();
            playback.Advance(new FieldInput { Selected = (int)motion + 1, IsMap = true }, 0);
            _sprite.Reset();
            for (int tick = 0; tick < 113; tick++)
            {
                _sight.Eye.position = eye;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    model.rotation = Quaternion.Euler(0, 90 * sign, 0);
                    _sprite.Show(playback, eye);
                    string name = _sprite.Surface.sprite.name;
                    Assert.IsTrue(_sprite.Surface.forceRenderingOff, name);
                    int islands = region.MeasureIslands(_frame.ReadScene(camera, BootSize));
                    string context = $"{motion} {name} tick {tick}, bearing {90 * sign}";
                    Assert.Greater(region.AttachedCount, 1200, context);
                    Assert.Less(islands, 15, context);
                }

                playback.Advance(default, 1f / 30f);
                if (tick % 12 == 11)
                {
                    yield return null;
                }
            }
        }

        private IEnumerator CheckWalkingSilhouette(bool isLayered, bool isWatching = false)
        {
            yield return OpenMap();
            Transform ink = _sprite.Surface.transform;
            int original = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink);
            var region = new FootprintRegion(BootSize);
            var playback = new StudyPlayback();
            playback.Advance(new FieldInput { IsMap = isLayered, IsPoint = isWatching }, 0);
            try
            {
                yield return CheckMovingFeet(camera, region, playback, StudyMotion.Walk, 8);
                yield return CheckMovingFeet(camera, region, playback, StudyMotion.Run, 10.5f);
                if (isWatching == false)
                {
                    yield return CheckMovingFeet(camera, region, playback, StudyMotion.Sneak, 5.2f);
                }

                yield return CheckMovingFeet(camera, region, playback, StudyMotion.Escort, 5.2f);
            }
            finally
            {
                ink.gameObject.layer = original;
                Object.Destroy(camera.gameObject);
            }
        }

        private IEnumerator CheckMovingFeet(Camera camera, FootprintRegion region, StudyPlayback playback,
            StudyMotion motion, float rate)
        {
            Transform model = _floor.Illustration;
            Vector3 centre = model.position;
            var block = new MaterialPropertyBlock();
            playback.Advance(new FieldInput { Selected = (int)motion + 1 }, 0);
            _sprite.Reset();
            int increment = 20;
            if (playback.IsWatching)
            {
                increment = 15;
            }

            for (int step = 0; step < 16; step++)
            {
                for (int angle = 0; angle < 360; angle += increment)
                {
                    float distance = 2.51f + .61f * (step % 2);
                    Vector3 eye = centre + Vector3.back * distance + Vector3.up * 1.65f;
                    camera.transform.position = eye;
                    camera.transform.LookAt(centre + Vector3.up * .86f);
                    _sight.Eye.position = eye;
                    model.rotation = Quaternion.Euler(0, 180f - angle, 0);
                    _sprite.Show(playback, eye);
                    Assert.AreEqual(playback.IsLayered, _sprite.Surface.forceRenderingOff, _sprite.Surface.sprite.name);
                    _sprite.Surface.GetPropertyBlock(block);
                    int islands = region.MeasureIslands(_frame.ReadScene(camera, BootSize));
                    int left = CountSole(camera, region, model, block.GetVector("_LeftAnkle"));
                    int right = CountSole(camera, region, model, block.GetVector("_RightAnkle"));
                    string pose = _sprite.Surface.sprite.name;
                    string check = $"{motion} {pose} {step}/16 at {angle}° with {left}, {right}, {islands}";
                    Assert.Greater(Mathf.Min(left, right), 12, check);
                    Assert.Less(islands, 36, check);
                    Vector4 hips = block.GetVector("_GaitRoot");
                    int gaps = CountGaps(camera, region, model, hips);
                    Assert.LessOrEqual(gaps, 1, "Gap at the waist " + check);
                }

                playback.Advance(default, .25f / rate);
                yield return null;
            }
        }

        private int CountGaps(Camera camera, FootprintRegion region, Transform model, Vector4 hips)
        {
            Vector3 player = camera.transform.right;
            Vector3 across = model.forward * hips.z - model.right * hips.x;
            float offset = Vector3.Dot(across, player);
            Vector3 middle = player * offset + Vector3.up * (hips.y + .006f);
            Vector3 centre = model.position + middle * 1.77f;
            return region.CountHoles(camera, centre, new Vector2(.134f, .046f));
        }

        private int CountSole(Camera camera, FootprintRegion region, Transform model, Vector4 ankle)
        {
            Vector3 sole = Vector3.up * (ankle.y - .03f * Mathf.Cos(ankle.w));
            sole += model.forward * (ankle.z - .03f * Mathf.Sin(ankle.w));
            sole -= model.right * ankle.x;
            return region.CountAttached(camera, model.position + 1.77f * sole);
        }
    }
}
#endif
