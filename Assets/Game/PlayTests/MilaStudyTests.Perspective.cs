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
                var poses = new[]
                {
                    StudyMotion.Pose, StudyMotion.Walk, StudyMotion.Run, StudyMotion.Sneak, StudyMotion.Escort
                };

                foreach (StudyMotion motion in poses)
                {
                    yield return new WaitForSeconds(.23f);
                    CheckSideViews(camera, motion);
                }
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }
        }

        private void CheckSideViews(Camera camera, StudyMotion motion)
        {
            const float Angle = 37;
            float expectedScale = 1 / Mathf.Cos(Mathf.Deg2Rad * Angle);
            var view = new StudyPlayback();
            view.Advance(new FieldInput { Selected = (int)motion + 1 }, 0);
            Transform body = _floor.Illustration;
            Vector3 eye = body.position + Vector3.up * 1.38f + Vector3.back * 2.26f;
            camera.transform.position = eye;
            _sight.Eye.position = eye;
            float rate = 8;
            if (motion == StudyMotion.Run)
            {
                rate = 9;
            }
            else if (motion == StudyMotion.Sneak || motion == StudyMotion.Escort)
            {
                rate = 5.2f;
            }

            _sprite.Reset();
            view.Advance(default, .36f / rate);
            var sizes = new Vector2[8];
            for (int step = 0; step < 4; step++)
            {
                for (int angle = 0; angle < 360; angle += 45)
                {
                    body.rotation = Quaternion.Euler(0, 180f - angle, 0);
                    _sprite.Show(view, eye);
                    SpriteRenderer surface = _sprite.Surface;
                    Assert.IsFalse(surface.forceRenderingOff);
                    float neck = surface.transform.lossyScale.y * .707f;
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
                        string detail = $"{surface.sprite.name} {angle}° at {side}°";
                        Assert.That(width / desired, Is.InRange(.915f, 1.085f), detail);
                    }
                }

                if (motion == StudyMotion.Pose)
                {
                    break;
                }

                view.Advance(default, 1 / rate);
            }

            for (int i = 0; i < sizes.Length; i++)
            {
                Vector2 range = sizes[i];
                Assert.LessOrEqual(range.y, range.x * 1.08f + 2,
                    $"{motion} {i * 45}° over four steps, head width {range}");
            }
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
