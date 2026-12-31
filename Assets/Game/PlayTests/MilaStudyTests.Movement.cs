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
            yield return CheckWalkingSilhouette();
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
            playback.Advance(new FieldInput { Selected = (int)motion + 1 }, 0);
            _sprite.Reset();
            for (int tick = 0; tick < 113; tick++)
            {
                _sight.Eye.position = eye;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    model.rotation = Quaternion.Euler(0, 90 * sign, 0);
                    _sprite.Show(playback, eye);
                    string name = _sprite.Surface.sprite.name;
                    Assert.IsFalse(_sprite.Surface.forceRenderingOff, name);
                    int islands = region.MeasureIslands(_frame.ReadScene(camera, BootSize));
                    string context = $"{motion} {name} tick {tick}, bearing {90 * sign}";
                    Assert.Greater(region.AttachedCount, 1200, context);
                    Assert.Less(islands, 15, context);
                    if (name == "AimSide" || name == "AimRifleSide")
                    {
                        Assert.Less(islands, 3, context);
                    }
                }

                playback.Advance(default, 1f / 30f);
                if (tick % 12 == 11)
                {
                    yield return null;
                }
            }
        }

        private IEnumerator CheckWalkingSilhouette()
        {
            yield return OpenMap();
            Transform ink = _sprite.Surface.transform;
            int original = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink);
            var region = new FootprintRegion(BootSize);
            var playback = new StudyPlayback();
            try
            {
                yield return CheckMovingFeet(camera, region, playback, StudyMotion.Walk, 8);
                yield return CheckMovingFeet(camera, region, playback, StudyMotion.Run, 9);
                yield return CheckMovingFeet(camera, region, playback, StudyMotion.Sneak, 5.2f);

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
                    Assert.IsFalse(_sprite.Surface.forceRenderingOff, _sprite.Surface.sprite.name);
                    _sprite.Surface.GetPropertyBlock(block);
                    int islands = region.MeasureIslands(_frame.ReadScene(camera, BootSize));
                    Vector2Int feet = region.CountShoes(camera, _sprite.Surface);
                    int gaps = region.CountWaistGaps(camera, _sprite.Surface);

                    string pose = _sprite.Surface.sprite.name;
                    string check = $"{motion} {pose} {step}/16 at {angle}° with {feet}, {islands}";
                    if (motion == StudyMotion.Run && (angle == 80 || angle == 100 || angle == 270))
                    {
                        float span = region.MeasureLowerSpan(camera, centre);
                        Assert.That(span, Is.InRange(.191f, 1.216f), check);
                    }

                    Assert.Greater(Mathf.Min(feet.x, feet.y), 12, check);
                    Assert.Less(islands, 36, check);
                    Assert.LessOrEqual(gaps, 1, "Gap at the waist " + check);
                }

                playback.Advance(default, .25f / rate);
                yield return new WaitForSeconds(.23f);
            }
        }

    }
}
#endif
