using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class KitTests : LiveRun
    {
        [UnityTest]
        public IEnumerator MoveTheRifleFromTheHandsToTheBackForDialogueAndBackForAnAlarm()
        {
            Orders.Direct(Order.Hold);
            Mila.Actor.Warp(new Vector3(0, .051f, -5));
            Motor.Warp(new Vector3(.131f, .051f, -7.027f));
            var lines = Scope.Resolve<Conversation>();
            yield return null;
            Assert.IsFalse(Mila.Carry.IsVisible);
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            yield return new WaitForSeconds(.405f);
            LookAt(Mila.GetChest());
            yield return null;
            Assert.IsTrue(Scope.Resolve<FieldInteraction>().IsMila);
            Assert.IsTrue(Mila.Poses.IsRaised);
            Assert.IsTrue(Mila.Carry.IsVisible);
            Assert.IsFalse(Mila.Carry.Carbine.gameObject.activeInHierarchy);
            Drawing.CheckBody();
            yield return Tap(Key.F);
            yield return AwaitCondition(() => lines.IsActive, 1, "No choices");
            yield return new WaitForSeconds(.746f);
            Assert.IsTrue(Mila.Carry.IsVisible);
            Assert.AreEqual(MilaMotion.Listen, Mila.Poses.Motion);
            Assert.IsTrue(Mila.Carry.Carbine.gameObject.activeInHierarchy);
            Assert.IsTrue(Mila.Carry.Pistol.gameObject.activeInHierarchy);
            Frame.Capture("sling-talk");
            Enemies.Spawn(Breed.Announcer).Actor.Warp(Mila.Position + Vector3.forward * 6.2f);
            yield return AwaitCondition(() => lines.IsActive == false && Mila.Poses.IsRaised, 1, "No weapon");
            Assert.IsTrue(Mila.Carry.IsVisible);
            Assert.AreEqual(Mila.Poses.Weapon.IsCarbine, Mila.Carry.Pistol.gameObject.activeInHierarchy);
            Assert.AreNotEqual(Mila.Poses.Weapon.IsCarbine, Mila.Carry.Carbine.gameObject.activeInHierarchy);
            Drawing.CheckBody();
        }

        [UnityTest]
        public IEnumerator BuckleTheHolsterToTheHipAndKeepTheRifleOnTheBackAsTheCameraCircles()
        {
            Orders.Direct(Order.Hold);
            Mila.Actor.Warp(new Vector3(0, .051f, -5));
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            yield return null;
            var gait = new MilaGait(Mila.Actor.Ink);
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            for (int kind = 0; kind < 4; kind++)
            {
                Vector3 centre = Vector3.zero;
                for (int step = 0; step < 12; step++)
                {
                    Vector3 offset = Quaternion.AngleAxis(step * 30, Vector3.up) * Vector3.forward;
                    Sight.Eye.position = Mila.Position + offset * 1.905f + Vector3.up * 1.204f;
                    Vector3 target = Mila.Position + Vector3.up * .907f;
                    if (kind == 3)
                    {
                        target -= Vector3.up * .322f;
                    }

                    Sight.Eye.LookAt(target);
                    if (kind == 0)
                    {
                        var ink = Mila.Actor.Ink;
                        ink.ShowDirection(ink.Views.Standing, Vector3.forward, Sight.Eye.position);
                    }
                    else
                    {
                        gait.Draw(Vector3.forward, Sight.Eye.position, 1.26f, kind == 2, kind == 3, true);
                    }

                    var kit = Mila.Carry;
                    Mila.AlignDrawing(0);
                    Assert.IsTrue(kit.IsVisible);
                    Assert.IsFalse(Mila.Poses.IsRaised);
                    Assert.Less(Vector3.Distance(kit.Pistol.position, kit.Holster.position), .0004f);
                    Assert.Less(Quaternion.Angle(kit.Pistol.rotation, kit.Holster.rotation), .081f);
                    if (step == 0)
                    {
                        centre = kit.Carbine.position;
                    }

                    Assert.Less(Vector3.Distance(centre, kit.Carbine.position), .002f);
                    Assert.Less(centre.z - Mila.Position.z, .019f);
                    if (isSeries || step == 6)
                    {
                        Frame.Capture($"carry-back-{kind}-{step:D2}");
                    }
                }
            }

            Mila.Actor.Ink.Show("Down");
            Mila.Carry.Align();
            Assert.IsFalse(Mila.Carry.IsVisible);
        }

        [UnityTest]
        public IEnumerator KeepTheSlingAndPocketBehindTheMovingArmWithEitherDrawing()
        {
            Orders.Direct(Order.Hold);
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            yield return null;
            var ink = Mila.Actor.Ink;
            var gait = new MilaGait(ink);
            var properties = new MaterialPropertyBlock();
            Transform camera = Sight.Eye;
            camera.position = Mila.Position + Vector3.right * 2.71f + Vector3.up * 1.36f;
            camera.LookAt(Mila.Position + Vector3.up * .86f);
            for (int step = 0; step < 4; step++)
            {
                for (int kind = 1; kind <= 3; kind++)
                {
                    gait.Draw(Vector3.forward, camera.position, step + .18f, kind == 2, kind == 3, true);
                    for (int mode = 0; mode < 2; mode++)
                    {
                        Mila.AlignDrawing(0);
                        Assert.AreEqual(mode == 1, ink.Surface.forceRenderingOff);
                        Transform arm = ink.Pivot.Find("Mila • layers/Arm");
                        var sleeve = arm.GetComponent<SpriteRenderer>();
                        Assert.IsTrue(sleeve.enabled && arm.gameObject.activeInHierarchy, ink.Current);
                        Assert.AreSame(ink.Surface.sprite.texture, sleeve.sprite.texture);
                        sleeve.GetPropertyBlock(properties);
                        float separation = properties.GetVector("_MilaPiece").z;
                        Vector3 view = Vector3.ProjectOnPlane(camera.position - Mila.Position, Vector3.up);
                        Vector3 belt = Mila.Carry.Pistol.position - Mila.Position;
                        float front = Vector3.Dot(view.normalized, belt);
                        Assert.Greater(separation, front + .032f, ink.Current);
                        Mila.ToggleLayers();
                    }
                }
            }

            ink.ShowDirection(ink.Views.Standing, Vector3.forward, camera.position);
            Mila.AlignDrawing(0);
            Assert.IsFalse(ink.Pivot.Find("Mila • layers").gameObject.activeSelf);
            Assert.IsFalse(ink.Surface.forceRenderingOff);
        }

        [UnityTest]
        public IEnumerator FastenTheSparePistolToTheDrawnHipWhenRaisingTheCarbine()
        {
            Orders.Direct(Order.Hold);
            Mila.Actor.Warp(new Vector3(0, .051f, -5));
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            yield return null;
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            float widest = 0;
            Vector3 target = Mila.Position + new Vector3(0, 1.14f, 9.5f);
            for (int bearing = 0; bearing < 12; bearing++)
            {
                Vector3 side = Quaternion.AngleAxis(30 * bearing, Vector3.up) * Vector3.forward;
                Sight.Eye.position = Mila.Position + side * 2.19f + Vector3.up * 1.41f;
                Sight.Eye.LookAt(Mila.Position + Vector3.up * .885f);
                Mila.Poses.Aim(target, false, true, 1);
                widest = Mathf.Max(widest, MeasureCarbineBelt(bearing, isSeries));

                Mila.Poses.Reload(target, false, true, .41f);
                widest = Mathf.Max(widest, MeasureCarbineBelt(bearing, isSeries));
                Mila.Poses.Aim(target, true, true, 1);
                widest = Mathf.Max(widest, MeasureBelt(97, 250, bearing, isSeries));
            }

            Assert.Greater(widest, .136f);
            Assert.Less(widest, .228f, "The spare pistol detached from the shorts");
        }

        private float MeasureCarbineBelt(int bearing, bool isSeries)
        {
            switch (Mila.Actor.Ink.Current)
            {
                case "AimRifle":
                    return MeasureBelt(83, 267, bearing, isSeries);

                case "AimRifleFront":
                    return MeasureBelt(140, 361, bearing, isSeries);

                case "AimRifleSide":
                    return MeasureBelt(104, 363, bearing, isSeries);

                case "AimRifleFar":
                    return MeasureBelt(127, 360, bearing, isSeries);

                case "AimRifleBack":
                    return MeasureBelt(133, 360, bearing, isSeries);

                case "ReloadRifle":
                    return MeasureBelt(85, 263, bearing, isSeries);

                case "ReloadRifleFront":
                    return MeasureBelt(138, 369, bearing, isSeries);

                case "ReloadRifleSide":
                    return MeasureBelt(104, 355, bearing, isSeries);

                case "ReloadRifleFar":
                    return MeasureBelt(127, 363, bearing, isSeries);

                case "ReloadRifleBack":
                    return MeasureBelt(136, 366, bearing, isSeries);

                default:
                    Assert.Fail(Mila.Actor.Ink.Current);
                    return 0;
            }
        }

        private float MeasureBelt(float x, float y, int bearing, bool isSeries)
        {
            Mila.Carry.Align();
            Drawing.CheckBody();
            Assert.IsTrue(Mila.Carry.Holster.gameObject.activeInHierarchy);
            Vector3 belt = Mila.Actor.Ink.GetPaintPoint(x, y);
            Transform eye = Sight.Eye;
            Vector3 centre = eye.InverseTransformPoint(belt);
            Vector3 pistol = eye.InverseTransformPoint(Mila.Carry.Pistol.position);
            Assert.Greater(pistol.z, 1.36f);

            if (isSeries || bearing == 5 && Mila.Actor.Ink.Current == "AimRifle")
            {
                Frame.Capture("belt-" + Mila.Actor.Ink.Current + "-" + bearing, 1280, 720);
            }

            float span = Mathf.Abs(pistol.x * centre.z / pistol.z - centre.x);
            float rise = Mathf.Abs(pistol.y * centre.z / pistol.z - centre.y);
            Assert.Less(rise, .125f, Mila.Actor.Ink.Current);
            return span;
        }
    }
}
