using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class PartnerLayerTests : LiveRun
    {
        [UnityTest]
        public IEnumerator ChangeOnlyTheDrawingWhileMilaRunsBetweenTwoPositions()
        {
            Motor.Warp(new Vector3(0, .046f, -10.87f));
            Mila.Actor.Warp(new Vector3(-5.3f, .046f, -7.94f));
            Vector3 destination = new Vector3(5.5f, .046f, -7.94f);
            Orders.Direct(Order.Hold);
            yield return null;
            Assert.IsFalse(Mila.IsLayered);
            Assert.IsTrue(Orders.TryAssign(destination));
            yield return AwaitCondition(() => Mila.Actor.Ink.Stride.y == 2, 1, "Mila never started moving");
            int start = Mila.Footfalls;
            yield return Tap(Key.L);
            Assert.IsTrue(Mila.IsLayered);
            SpriteRenderer original = Mila.Actor.Ink.Surface;
            Assert.IsTrue(original.forceRenderingOff);
            SpriteRenderer leg = FindPart("LeftLeg");
            SpriteRenderer head = FindPart("Head");
            Assert.AreNotSame(leg.sprite, head.sprite);
            Assert.IsTrue(leg.enabled && head.enabled);
            Assert.IsTrue(leg.gameObject.activeInHierarchy);
            yield return AwaitCondition(() => Mila.Footfalls > start, 1, "Step stalled after switching layers");
            yield return Tap(Key.L);
            Assert.IsFalse(Mila.IsLayered);
            Assert.IsFalse(original.forceRenderingOff);
            Assert.IsFalse(leg.gameObject.activeInHierarchy);
            yield return Tap(Key.L);
            Assert.AreSame(leg, FindPart("LeftLeg"));
            yield return AwaitCondition(() => Mila.Actor.Ink.Stride.y == 0, 3, "Mila never reached her post");
            Assert.Less(Vector3.Distance(Mila.Position, destination), .84f);
            Assert.IsTrue(Mila.IsLayered);
            Assert.IsFalse(leg.enabled && leg.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator KeepTheKnockoutAndReturnToTheSameLyingPoseWhenDisablingLayers()
        {
            Orders.Direct(Order.Hold);
            yield return Tap(Key.L);
            Assert.IsTrue(Mila.Actor.Ink.Surface.forceRenderingOff);
            Transform layers = FindPart("Head").transform.parent;
            Session.Mila.Body.Hurt(600);
            yield return AwaitCondition(() => Session.Mila.Body.IsDown, 1, "Mila is still standing");
            yield return AwaitCondition(() => Mila.Actor.Ink.Current == "Down", 1, "Mila never lay down");
            Assert.IsTrue(Mila.IsLayered);
            Assert.IsTrue(layers.gameObject.activeInHierarchy);
            Assert.IsTrue(Mila.Actor.Ink.Surface.forceRenderingOff);
            Assert.AreEqual("Down", Mila.Actor.Ink.Surface.sprite.name);
            yield return Tap(Key.L);
            Assert.IsFalse(Mila.IsLayered);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Assert.IsFalse(layers.gameObject.activeInHierarchy);
            Assert.IsFalse(Mila.Actor.Ink.Surface.forceRenderingOff);
            Assert.AreEqual("Down", Mila.Actor.Ink.Surface.sprite.name);
        }

        [UnityTest]
        public IEnumerator MoveTheMagazineWithTheGameClockAndKeepAllRoundsWhenSwitchingLayers()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + new Vector3(-1.36f, 0, -.94f));
            yield return null;
            LookAt(Mila.GetChest());
            CompanionArms arms = Session.PartnerArms;
            Assert.IsTrue(arms.TryTakeCarbine());
            Weapon weapon = arms.Current;
            while (Session.Ammunition > 0)
            {
                Assert.IsTrue(Session.TryCompanionShot());
            }

            int reserve = Session.Mila.Pack.Count(weapon.Ammo);
            yield return AwaitCondition(() => arms.IsReloading && arms.ReloadPhase > .18f, 2.45f,
                "No drawn reload");
            Assert.AreEqual("ReloadRifleFront", Mila.Actor.Ink.Current);
            yield return Tap(Key.L);
            Assert.IsTrue(Mila.IsLayered);
            SpriteRenderer gun = FindPart("Item");
            SpriteRenderer magazine = FindPart("Magazine");
            Assert.IsTrue(gun.enabled && magazine.enabled);
            Assert.AreNotSame(gun.sprite, magazine.sprite);
            var properties = new MaterialPropertyBlock();
            magazine.GetPropertyBlock(properties);
            Vector4 start = properties.GetVector("_MilaPiece");
            yield return AwaitCondition(() => arms.ReloadPhase > .454f, 1, "The magazine did not move");
            magazine.GetPropertyBlock(properties);
            Vector4 next = properties.GetVector("_MilaPiece");
            Assert.Greater(Vector2.Distance(start, next), .005f);
            Assert.AreEqual(arms.ReloadPhase, Mila.Poses.ReloadPhase, .02f);
            float progress = arms.ReloadPhase;
            yield return Tap(Key.L);
            Assert.Greater(arms.ReloadPhase, progress);
            Assert.IsFalse(magazine.gameObject.activeInHierarchy);
            yield return AwaitCondition(() => arms.IsReloading == false, 2.5f, "Lost the reload");
            Assert.AreSame(weapon, arms.Current);
            Assert.AreEqual(weapon.Capacity, weapon.Loaded);
            Assert.AreEqual(reserve, Session.Mila.Pack.Count(weapon.Ammo) + weapon.Loaded);
        }

        [UnityTest]
        public IEnumerator KeepTheCanAndBedrollInBothHandsDuringActualUse()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 2.68f);
            yield return null;
            LookAt(Mila.GetChest());
            yield return Tap(Key.L);
            var supplies = Scope.Resolve<SupplyActions>();
            Session.Mila.Body.SpendNeeds(50, 50, 40);
            Session.Mila.Pack.Add(Item.Milk, 1);
            Session.Mila.Pack.Add(Item.Bedroll, 1);
            Assert.AreEqual(TransferResult.Done, supplies.Start(Item.Milk, true));
            yield return WaitForPose("MilkOpen");
            SpriteRenderer held = FindPart("Item");
            Sprite tin = held.sprite;
            yield return WaitForPose("MilkRaise");
            Assert.AreSame(tin, held.sprite);
            yield return WaitForPose("MilkTaste");
            Assert.AreNotSame(tin, held.sprite);
            Assert.AreSame(tin.texture, held.sprite.texture);
            yield return WaitForPose("MilkRaise");
            Assert.AreSame(tin, held.sprite);
            yield return AwaitCondition(() => Session.MilaUse.IsActive == false, 2, "Unfinished meal");
            Assert.AreEqual(TransferResult.Done, supplies.Start(Item.Bedroll, true));
            yield return WaitForPose("KneelRoll");
            Sprite bundle = held.sprite;
            Assert.AreNotSame(tin, bundle);
            yield return WaitForPose("Unroll");
            Assert.AreSame(bundle, held.sprite);
            Assert.IsTrue(held.enabled);
            yield return WaitForPose("Camp");
            Assert.IsFalse(held.enabled);
            Assert.IsTrue(FindPart("Bedding").enabled);
        }

        private IEnumerator WaitForPose(string name)
        {
            yield return AwaitCondition(() => Mila.Actor.Ink.Current == name, 2.5f, name);
            Assert.IsTrue(Mila.IsLayered);
            Assert.IsTrue(Mila.Actor.Ink.Surface.forceRenderingOff);
        }

        private SpriteRenderer FindPart(string slot)
        {
            Transform layer = Mila.Actor.Ink.Pivot.Find("Mila • layers/" + slot);
            Assert.IsNotNull(layer, slot);
            return layer.GetComponent<SpriteRenderer>();
        }
    }
}
