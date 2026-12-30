#if UNITY_EDITOR
using System.Collections;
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
                foreach (StudyMotion motion in new[] { StudyMotion.Pose, StudyMotion.Walk, StudyMotion.Run })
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
            view.Advance(default, .144f);
            Transform body = _floor.Illustration;
            Vector3 eye = body.position + Vector3.up * 1.38f + Vector3.back * 2.26f;
            camera.transform.position = eye;
            for (int angle = 0; angle < 360; angle += 45)
            {
                body.rotation = Quaternion.Euler(0, 180f - angle, 0);
                _sprite.Show(view, eye);
                float desired = GetHeadWidth(camera, 0) * expectedScale;
                Assert.Greater(desired, 32);
                foreach (float side in new[] { -Angle, Angle })
                {
                    float width = GetHeadWidth(camera, side);
                    string detail = $"{motion} {angle}° at {side}° from centre, layers {isLayered}";
                    Assert.That(width / desired, Is.InRange(.915f, 1.085f), detail);
                }
            }
        }

        private float GetHeadWidth(Camera camera, float side)
        {
            camera.transform.rotation = Quaternion.Euler(0, side, 0);
            Color32[] pixels = _frame.ReadScene(camera, LensSize);
            float projected = camera.WorldToViewportPoint(_floor.Illustration.position + Vector3.up * 1.25f).y;
            int lower = Mathf.RoundToInt(projected * LensSize);
            int widest = 0;
            for (int y = lower; y < LensSize; y++)
            {
                int left = LensSize;
                int right = 0;
                for (int x = 0; x < LensSize; x++)
                {
                    if (IsInk(pixels[y * LensSize + x], pixels[0]))
                    {
                        left = Mathf.Min(left, x);
                        right = Mathf.Max(right, x);
                    }
                }

                Assert.AreNotEqual(0, left);
                Assert.AreNotEqual(LensSize - 1, right);
                widest = Mathf.Max(widest, right - left + 1);
            }

            return widest;
        }
    }
}
#endif
