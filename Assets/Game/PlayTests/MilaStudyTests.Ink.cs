#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public partial class MilaStudyTests
    {
        private readonly Dictionary<Sprite, Color32[]> _outlines = new Dictionary<Sprite, Color32[]>();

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
                CheckDrawing(camera, pixels, 384, .32f, .72f);
                string name = "Scout";
                if (isCarbine)
                {
                    name = "Patrol";
                }

                StringAssert.StartsWith(name, _sprite.Surface.sprite.name);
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

        private void CheckDrawing(Camera camera, Color32[] frame, int size, float bottom, float top)
        {
            SpriteRenderer ink = _sprite.Surface;
            Sprite drawing = ink.sprite;
            int width = Mathf.RoundToInt(drawing.rect.width);
            int height = Mathf.RoundToInt(drawing.rect.height);
            int rows = Mathf.CeilToInt(height * top);
            int first = Mathf.FloorToInt(height * bottom);
            if (_outlines.TryGetValue(drawing, out Color32[] source) == false)
            {
                source = ReadDrawing(drawing, new RectInt(0, 0, width, height));
                _outlines.Add(drawing, source);
            }

            Vector3 right = Vector3.Cross(Vector3.up, ink.transform.position - camera.transform.position).normalized;
            if (ink.flipX)
            {
                right = -right;
            }

            float unit = ink.transform.lossyScale.y / drawing.pixelsPerUnit;
            Vector3 edge = ink.transform.position - right * (drawing.pivot.x * unit);
            int covered = 0;
            int expected = 0;
            int step = Mathf.Max(1, height / 264);
            for (int row = first; row < rows; row += step)
            {
                for (int x = 1; x < width - 1; x += step)
                {
                    if (source[row * width + x].a < 236)
                    {
                        continue;
                    }

                    Vector3 pixel = edge + (right * (x + .5f) + Vector3.up * (row + .5f)) * unit;
                    Vector3 viewport = camera.WorldToViewportPoint(pixel) * size;
                    int u = Mathf.FloorToInt(viewport.x);
                    int v = Mathf.FloorToInt(viewport.y);
                    if (u < 1 || v < 1 || u >= size - 1 || v >= size - 1)
                    {
                        continue;
                    }

                    expected++;
                    int index = v * size + u;
                    if (IsInk(frame[index], frame[0]) || IsInk(frame[index + 1], frame[0]) ||
                        IsInk(frame[index - 1], frame[0]) || IsInk(frame[index - size], frame[0]) ||
                        IsInk(frame[index + size], frame[0]))
                    {
                        covered++;
                    }
                }
            }

            string detail = $"{drawing.name}: {covered} of {expected} original pixels visible at {bottom}-{top}";
            Assert.Greater(expected, 125, detail);
            Assert.Greater(covered, expected * .925f, detail);
        }

        private Color32[] ReadDrawing(Sprite drawing, RectInt bounds)
        {
            Texture2D texture = drawing.texture;
            var target = RenderTexture.GetTemporary(bounds.width, bounds.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            var patch = new Texture2D(bounds.width, bounds.height, TextureFormat.RGBA32, false);

            try
            {
                var size = new Vector2((float)bounds.width / texture.width, (float)bounds.height / texture.height);
                var origin = new Vector2((drawing.rect.xMin + bounds.xMin) / texture.width,
                    (drawing.rect.yMax - bounds.yMax) / texture.height);
                Graphics.Blit(texture, target, size, origin);
                RenderTexture.active = target;
                patch.ReadPixels(new Rect(0, 0, bounds.width, bounds.height), 0, 0);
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
