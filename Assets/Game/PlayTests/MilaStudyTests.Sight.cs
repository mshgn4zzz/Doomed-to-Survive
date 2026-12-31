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
                }
            }
            finally
            {
                ink.gameObject.layer = layer;
                Object.Destroy(camera.gameObject);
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
