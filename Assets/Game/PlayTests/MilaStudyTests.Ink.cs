#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public partial class MilaStudyTests
    {
        [UnityTest]
        public IEnumerator KeepTheDrawnGunAndBothBootsWhenReversingTheViewOfAMovingPartner()
        {
            yield return OpenMap();
            Transform ink = _sprite.Surface.transform;
            int layer = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink);
            camera.orthographic = true;
            camera.orthographicSize = 1.062f;
            camera.transform.position = _floor.Centre + new Vector3(0, .885f, -3.2f);
            _sight.Eye.position = camera.transform.position;

            try
            {
                foreach (bool isCarbine in new[] { false, true })
                {
                    foreach (float readiness in new[] { .27f, 1f })
                    {
                        for (int bearing = 1; bearing <= 3; bearing++)
                        {
                            CheckFootprints(camera, isCarbine, readiness, bearing);
                        }
                    }
                }
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }
        }

        private void CheckArmedShadow(Camera camera, Light lamp, MeshRenderer caster)
        {
            Vector3 centre = _floor.Centre;
            lamp.transform.position = centre + new Vector3(1.63f, 2.46f, .05f);
            lamp.transform.LookAt(centre + Vector3.up);
            camera.transform.position = centre + new Vector3(-.6f, 2.42f, -.26f);
            camera.transform.LookAt(centre - Vector3.right * .6f);
            Vector3 target = centre + Vector3.forward * 10 + Vector3.up;
            int[] area = new int[2];
            for (int step = 0; step < 2; step++)
            {
                _sprite.Poses.Aim(target, false, true, .27f, step + .5f);
                _sprite.Surface.enabled = false;
                caster.enabled = true;
                Color32[] shadow = _frame.ReadScene(camera);
                _frame.Capture("Mila-Carry-Cast-" + step, 620, 620);
                caster.enabled = false;
                Color32[] light = _frame.ReadScene(camera);
                for (int pixel = 0; pixel < shadow.Length; pixel++)
                {
                    if (light[pixel].g - shadow[pixel].g > 12)
                    {
                        area[step]++;
                    }
                }
            }

            Assert.Greater(area[1], 500);
            Assert.Greater(area[0] - area[1], 110, $"Step and gather shadow areas {area[0]} and {area[1]}");
        }

        private void CheckFootprints(Camera camera, bool isCarbine, float readiness, int bearing)
        {
            int widest = 0;
            int narrowest = int.MaxValue;
            for (int sample = 0; sample < 16; sample++)
            {
                int first = MeasureStep(camera, isCarbine, readiness, 45 * bearing, sample);
                int opposite = (sample + 8) % 16;
                int second = MeasureStep(camera, isCarbine, readiness, -45 * bearing, opposite);
                string pose = $"{_sprite.Surface.sprite.name} step {sample} at {bearing} · {first}/{second}";
                Assert.Greater(Mathf.Min(first, second), 32, pose);
                Assert.Less(Mathf.Abs(first - second), 14, pose);
                narrowest = Mathf.Min(narrowest, first);
                widest = Mathf.Max(widest, first);
            }

            Assert.Greater(widest - narrowest, 24, "Both feet stayed planted throughout the walk");
        }

        private int MeasureStep(Camera camera, bool isCarbine, float readiness, float angle, int sample)
        {
            Quaternion turn = Quaternion.Euler(0, 180f + angle, 0);
            _floor.Illustration.rotation = turn;
            Vector3 target = _floor.Centre + turn * Vector3.forward * 9 + Vector3.up;
            _sprite.Poses.Aim(target, false, isCarbine, readiness, sample * .25f);
            _drawing.CheckBody();
            Color32[] pixels = _frame.ReadScene(camera);
            if (readiness >= 1)
            {
                CheckArms(camera, pixels, isCarbine);
            }

            const int Size = 384;
            int left = Size;
            int right = 0;
            int count = 0;

            for (int row = 19; row < 87; row++)
            {
                for (int x = 0; x < Size; x++)
                {
                    if (IsInk(pixels[row * Size + x], pixels[0]))
                    {
                        left = Mathf.Min(left, x);
                        right = Mathf.Max(right, x);
                        count++;
                    }
                }
            }

            Assert.Greater(count, 670, $"{angle}° frame {sample} of {_sprite.Surface.sprite.name}");
            return right - left;
        }

        private void CheckArms(Camera camera, Color32[] pixels, bool isCarbine)
        {
            Sprite drawing = _sprite.Surface.sprite;
            var arms = new RectInt(169, 205, 184, 107);
            var muzzle = new Vector2(403, 190);
            if (isCarbine)
            {
                arms = new RectInt(74, 128, 150, 69);
                muzzle = new Vector2(282, 123);
            }

            switch (drawing.name)
            {
                case "AimSide":
                    arms = new RectInt(87, 181, 202, 76);
                    muzzle = new Vector2(325, 156);
                    break;

                case "AimFar":
                    arms = new RectInt(147, 177, 139, 76);
                    muzzle = new Vector2(303, 161);
                    break;

                case "AimRifleSide":
                    arms = new RectInt(70, 186, 212, 87);
                    muzzle = new Vector2(383, 169);
                    break;

                case "AimRifleFar":
                    arms = new RectInt(153, 182, 156, 88);
                    muzzle = new Vector2(371, 168);
                    break;
            }

            const int Size = 384;
            Vector3 flash = camera.WorldToViewportPoint(_sprite.Poses.Weapon.Flash.position) * Size;
            float height = Size * _sprite.Surface.transform.lossyScale.y / (2 * camera.orthographicSize);
            float scale = height / drawing.pixelsPerUnit;
            float across = scale;
            if (_sprite.Surface.flipX)
            {
                across = -scale;
            }

            Color32[] source = ReadSleeves(drawing, arms);
            int expected = 0;
            int painted = 0;
            for (int y = arms.yMin; y < arms.yMax; y += 3)
            {
                for (int x = arms.xMin; x < arms.xMax; x += 3)
                {
                    int u = x - arms.xMin;
                    int v = arms.yMax - 1 - y;
                    if (source[v * arms.width + u].a < 230)
                    {
                        continue;
                    }

                    int column = Mathf.FloorToInt(flash.x + (x - muzzle.x) * across);
                    int row = Mathf.FloorToInt(flash.y - (y - muzzle.y) * scale);
                    expected++;
                    if (IsInk(pixels[row * Size + column], pixels[0]))
                    {
                        painted++;
                    }
                }
            }

            Assert.Greater(expected, 520, drawing.name);
            Assert.Greater(painted, .83f * expected, $"{drawing.name} · painted arms {painted}/{expected}");
        }

        private Color32[] ReadSleeves(Sprite drawing, RectInt arms)
        {
            Texture2D texture = drawing.texture;
            var target = RenderTexture.GetTemporary(arms.width, arms.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            var patch = new Texture2D(arms.width, arms.height, TextureFormat.RGBA32, false);

            try
            {
                var size = new Vector2((float)arms.width / texture.width, (float)arms.height / texture.height);
                var origin = new Vector2((drawing.rect.xMin + arms.xMin) / texture.width,
                    (drawing.rect.yMax - arms.yMax) / texture.height);
                Graphics.Blit(texture, target, size, origin);
                RenderTexture.active = target;
                patch.ReadPixels(new Rect(0, 0, arms.width, arms.height), 0, 0);
                return patch.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(patch);
            }
        }

        private bool IsInk(Color32 colour, Color32 background)
        {
            return Mathf.Abs(colour.b - background.b) > 31 || Mathf.Abs(colour.r - background.r) > 31;
        }
    }
}
#endif
