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
        [UnityTest]
        public IEnumerator SeeTheWeaponRiseAndFollowTheTargetFromAllEightAngles()
        {
            yield return OpenMap();
            Transform model = _floor.Illustration;
            SpriteRenderer ink = _sprite.Surface;
            int layer = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink.transform);
            camera.fieldOfView = 34;
            Vector3 target = model.position + model.forward * 10 + Vector3.up * 1.325f;
            MilaPoses poses = _sprite.Poses;
            var region = new FootprintRegion(LensSize);
            try
            {
                foreach (bool isCarbine in new[] { false, true })
                {
                    _sprite.Reset();
                    var directions = new HashSet<(Sprite, bool)>();
                    var drawings = new HashSet<Sprite>();
                    for (int angle = 0; angle < 360; angle += 15)
                    {
                        Vector3 heading = Quaternion.Euler(0, angle, 0) * model.forward;
                        Vector3 eye = model.position + heading * 3.35f + Vector3.up * 1.37f;
                        _sight.Eye.position = eye;
                        _sight.Eye.LookAt(model.position + Vector3.up * .86f);
                        camera.transform.position = eye;
                        camera.transform.LookAt(model.position + Vector3.up * .86f);
                        poses.Aim(target, false, isCarbine, 0);
                        Sprite ready = ink.sprite;
                        poses.Aim(target, false, isCarbine, 1);
                        string context = $"{ink.sprite.name} at {angle} degrees";
                        Assert.AreNotSame(ready, ink.sprite, context);
                        directions.Add((ink.sprite, ink.flipX));
                        drawings.Add(ink.sprite);
                        Assert.Less(region.MeasureIslands(_frame.ReadScene(camera, LensSize)), 21, context);
                        if (Mathf.Abs(angle - 180) > 15)
                        {
                            CheckSight(camera, poses.Weapon, region, angle, context);
                        }
                    }

                    Assert.AreEqual(5, drawings.Count);
                    Assert.AreEqual(8, directions.Count);
                    yield return null;
                }
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator HoldHerFacingAndHerFeetThroughTheChangeOfMagazine()
        {
            yield return CheckFacingDuringCombat(false);
        }

        [UnityTest]
        public IEnumerator KeepTheWeaponAndTheSameFacingWhenBracingForContact()
        {
            yield return CheckFacingDuringCombat(true);
        }

        private IEnumerator CheckFacingDuringCombat(bool isBracing)
        {
            yield return OpenMap();
            Transform model = _floor.Illustration;
            SpriteRenderer ink = _sprite.Surface;
            int layer = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink.transform);
            camera.fieldOfView = 34;
            Vector3 target = model.position + model.forward * 10 + Vector3.up * 1.325f;
            MilaPoses poses = _sprite.Poses;
            var region = new FootprintRegion(LensSize);
            try
            {
                foreach (bool isCarbine in new[] { false, true })
                {
                    _sprite.Reset();
                    var directions = new HashSet<(Sprite, bool)>();
                    var drawings = new HashSet<Sprite>();
                    System.Action<float> play = phase => poses.Reload(target, false, isCarbine, phase);
                    if (isBracing)
                    {
                        play = phase => poses.Defend(target, isCarbine, phase);
                    }

                    for (int angle = 0; angle < 360; angle += 45)
                    {
                        Vector3 heading = Quaternion.Euler(0, angle, 0) * model.forward;
                        Vector3 eye = model.position + heading * 3.35f + Vector3.up * 1.37f;
                        _sight.Eye.position = eye;
                        _sight.Eye.LookAt(model.position + Vector3.up * .86f);
                        camera.transform.position = eye;
                        camera.transform.rotation = _sight.Eye.rotation;
                        play(.081f);
                        Sprite ready = ink.sprite;
                        bool isTurned = ink.flipX;
                        play(.445f);
                        string context = $"{ink.sprite.name} at {angle} degrees";
                        Assert.AreNotSame(ready, ink.sprite, context);
                        if (isBracing)
                        {
                            StringAssert.StartsWith("Brace", ink.sprite.name, context);
                            Assert.AreEqual(isCarbine, ink.sprite.name.Contains("Rifle"), context);
                        }

                        Assert.AreEqual(isTurned, ink.flipX, context);
                        directions.Add((ink.sprite, ink.flipX));
                        drawings.Add(ink.sprite);
                        Assert.Less(region.MeasureIslands(_frame.ReadScene(camera, LensSize)), 21, context);
                        if (isBracing)
                        {
                            Vector3 chest = model.position + Vector3.up * 1.24f;
                            float centre = region.GetCentreAtHeight(camera, chest, .136f);
                            play(.207f);
                            Assert.Less(region.MeasureIslands(_frame.ReadScene(camera, LensSize)), 21, context);
                            float start = region.GetCentreAtHeight(camera, chest, .136f);
                            Assert.Less(Mathf.Abs(centre - start), .074f, context);
                        }

                        Sprite hold = ink.sprite;
                        play(.681f);
                        Assert.AreSame(hold, ink.sprite, context);
                        play(.891f);
                        Assert.AreSame(ready, ink.sprite, context);
                    }

                    Assert.AreEqual(5, drawings.Count);
                    Assert.AreEqual(8, directions.Count);
                    yield return null;
                }
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator MoveTheSupportingHandWithTheMagazineWithoutLeavingFragmentsBehind()
        {
            yield return OpenMap();
            Transform model = _floor.Illustration;
            SpriteRenderer ink = _sprite.Surface;
            int layer = ink.gameObject.layer;
            Camera camera = CreateSilhouetteCamera(ink.transform);
            const int Size = 724;
            camera.fieldOfView = 25;
            Vector3 eye = model.position + Vector3.back * 2.71f + Vector3.up * 1.37f;
            camera.transform.position = eye;
            camera.transform.LookAt(model.position + Vector3.up * 1.297f);
            var region = new FootprintRegion(Size);
            try
            {
                foreach (StudyMotion action in new[] { StudyMotion.Pistol, StudyMotion.Carbine })
                {
                    for (int angle = 0; angle < 360; angle += 45)
                    {
                        if (angle == 180)
                        {
                            continue;
                        }

                        _sprite.Reset();
                        _sight.Eye.position = eye;
                        model.rotation = Quaternion.Euler(0, 180f - angle, 0);
                        CheckMagazineTravel(camera, region, action, angle, Size);
                        yield return null;
                    }
                }
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
            }
        }

        private void CheckMagazineTravel(Camera camera, FootprintRegion region, StudyMotion action, int angle, int size)
        {
            float duration = 1.62f;
            if (action == StudyMotion.Carbine)
            {
                duration = 2.13f;
            }

            var view = new StudyPlayback();
            view.Advance(new FieldInput { Selected = (int)action + 1, IsMap = true }, 0);
            view.Advance(default, 1.488f);
            Vector4 closed = Vector4.zero;
            float last = 0;
            foreach (float phase in new[] { .253f, .34f, .432f, .569f, .687f })
            {
                view.Advance(default, (phase - last) * duration);
                last = phase;
                _sprite.Show(view, camera.transform.position);
                string context = $"{action} at {angle} degrees, {phase:F3}";
                Vector4 motion = GetLayerVector("Magazine");
                Vector4 palm = GetLayerVector("Support");
                Assert.Less(Vector2.Distance(motion, palm), .006f, context);
                int loose = region.MeasureIslands(_frame.ReadScene(camera, size));
                Assert.LessOrEqual(loose, 20, context);
                if (angle == 0)
                {
                    Vector3 grip = _floor.Illustration.position + Vector3.right * .076f + Vector3.up * 1.102f;
                    int holes = region.CountHoles(camera, grip, new Vector2(.066f, .038f));
                    Assert.AreEqual(0, holes, context);
                }

                if (phase < .26f)
                {
                    closed = motion;
                }
                else if (phase > .42f && phase < .47f)
                {
                    Assert.Greater(Vector2.Distance(closed, motion), .018f, context);
                    GetLayer("Offhand").enabled = false;
                    GetLayer("Support").enabled = false;
                    GetLayer("Magazine").enabled = false;
                    int traces = region.MeasureIslands(_frame.ReadScene(camera, size));
                    Assert.LessOrEqual(traces, 20, context);
                }
            }
        }

        private void CheckSight(Camera camera, MilaFirearm gun, FootprintRegion region, int angle, string context)
        {
            Vector3 sight = gun.Flash.position;
            Vector3 point = camera.WorldToViewportPoint(sight);
            Vector3 origin = camera.WorldToViewportPoint(_floor.Illustration.position + Vector3.up * 1.34f);
            float offset = point.x - origin.x;
            if (Mathf.Abs(Mathf.DeltaAngle(angle, 0)) <= 15)
            {
                Assert.Less(Mathf.Abs(offset), .035f, context);
            }
            else
            {
                if (angle > 180)
                {
                    offset = -offset;
                }

                Assert.That(offset, Is.InRange(.176f, .445f), context);
            }

            Assert.That(sight.y - _floor.Illustration.position.y, Is.InRange(1.196f, 1.585f), context);
            Assert.Greater(region.CountAttached(camera, sight), 10, context);
        }
    }
}
#endif
