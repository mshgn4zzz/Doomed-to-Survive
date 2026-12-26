using System.Collections;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public class ArsenalTests : LiveRun
    {
        [UnityTest]
        public IEnumerator InterruptPumpReloadWithoutLosingASecondShell()
        {
            PrepareArena();
            yield return Tap(Key.K);
            Assert.AreEqual(BookPage.Armory, Book.Current);
            yield return Tap(Key.Digit3);
            yield return Tap(Key.Enter);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            yield return WaitUntilReady();
            Weapon weapon = Session.Arms.Current;
            Assert.AreEqual(WeaponId.Pump, weapon.Id);
            Motor.Warp(new Vector3(-14.45f, .05f, -4.54f));
            yield return new WaitForSeconds(.25f);
            LookAt(new Vector3(-14.45f, 1.48f, .52f));
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.33f);
            int start = Session.Player.Pack.Count(Item.Shells);
            Frame.Capture("pump-ads");
            Devices.Aim(true, true);
            yield return new WaitForSeconds(.05f);
            Assert.AreEqual(1, Feedback.ShotCount);
            Assert.Greater(Feedback.Targets, 2);
            Assert.Greater(Feedback.Damage, weapon.Damage * 3);
            Frame.Capture("pellets");
            Devices.Aim(false, false);
            yield return WaitUntilReady();
            Devices.Aim(true, false);
            yield return new WaitForSeconds(.06f);
            Devices.Aim(false, false);
            yield return WaitUntilReady();
            Assert.AreEqual(weapon.Capacity - 2, weapon.Loaded);
            yield return Tap(Key.R);
            yield return new WaitForSeconds(.59f);
            Assert.AreEqual(WeaponMotion.Reload, Session.Arms.Action);
            Assert.AreEqual(weapon.Capacity - 1, weapon.Loaded);
            Assert.AreEqual(start - 1, Session.Player.Pack.Count(Item.Shells));
            Devices.Aim(true, false);
            yield return new WaitForSeconds(.055f);
            Devices.Aim(false, false);
            Assert.AreEqual(WeaponMotion.Fire, Session.Arms.Action);
            Assert.AreEqual(weapon.Capacity - 2, weapon.Loaded);
            Assert.AreEqual(start - 1, Session.Player.Pack.Count(Item.Shells));
        }

        [UnityTest]
        public IEnumerator SustainAutomaticFireAndCancelWithAButtStrike()
        {
            PrepareArena();
            yield return Tap(Key.Digit2);
            yield return WaitUntilReady();
            Weapon gun = Session.Arms.Current;
            Assert.IsTrue(gun.IsAutomatic);
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.32f);
            Frame.Capture("carbine-ads");
            float angle = Sight.Bore.eulerAngles.x;
            Devices.Aim(true, true);
            yield return new WaitForSeconds(.75f);
            Devices.Aim(false, false);
            Assert.That(Feedback.ShotCount, Is.InRange(8, 9));
            Assert.Greater(Mathf.DeltaAngle(Sight.Bore.eulerAngles.x, angle), 3.2f);
            yield return WaitUntilReady();
            int reserve = Session.Player.Pack.Count(Item.RifleRounds);
            int loaded = gun.Loaded;
            yield return Tap(Key.R);
            yield return new WaitForSeconds(.68f);
            Assert.AreEqual(WeaponMotion.Reload, Session.Arms.Action);
            Frame.Capture("carbine-reload");
            yield return Tap(Key.V);
            Assert.AreEqual(WeaponMotion.Shove, Session.Arms.Action);
            yield return WaitUntilReady();
            Assert.AreEqual(reserve, Session.Player.Pack.Count(Item.RifleRounds));
            Assert.AreEqual(loaded, gun.Loaded);
            yield return Tap(Key.R);
            yield return WaitUntilReady();
            Assert.AreEqual(gun.Capacity, gun.Loaded);
            Assert.AreEqual(reserve - Feedback.ShotCount, Session.Player.Pack.Count(Item.RifleRounds));
        }

        [UnityTest]
        public IEnumerator UseAKnifeOnOneTargetAndSweepWithThePipe()
        {
            PrepareArena();
            yield return Tap(Key.Digit4);
            yield return WaitUntilReady();
            Threat left = PlaceEnemy(-.69f);
            Threat right = PlaceEnemy(.69f);
            yield return new WaitForSeconds(.09f);
            LookAt(left.Position + Vector3.up);
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.49f);
            Devices.Aim(false, false);
            Assert.Less(left.Mind.Health, left.Mind.Maximum);
            Assert.AreEqual(right.Mind.Maximum, right.Mind.Health);
            Enemies.Clear();
            yield return WaitUntilReady();
            yield return Tap(Key.Digit6);
            yield return WaitUntilReady();
            LookAt(Motor.Position + new Vector3(0, 1.26f, 1.8f));
            left = PlaceEnemy(-.76f);
            right = PlaceEnemy(.76f);
            yield return new WaitForSeconds(.06f);
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.668f);
            Devices.Aim(false, false);
            Assert.Less(left.Mind.Health, left.Mind.Maximum);
            Assert.Less(right.Mind.Health, right.Mind.Maximum);
            Assert.AreEqual(Tactic.Stagger, left.Mind.State);
            Assert.AreEqual(Tactic.Stagger, right.Mind.State);
            Frame.Capture("sweep");
        }

        [UnityTest]
        public IEnumerator ExhaustThenRecoverFromFastKnifeAttacks()
        {
            PrepareArena();
            yield return Tap(Key.Digit4);
            yield return WaitUntilReady();
            int count = 0;

            while (Session.Player.Body.IsExhausted == false && count < 15)
            {
                Devices.Aim(true, false);
                yield return null;
                Devices.Aim(false, false);
                yield return null;
                yield return WaitUntilReady();
                count++;
            }

            Assert.IsTrue(Session.Player.Body.IsExhausted);
            Assert.That(Feedback.Strikes, Is.InRange(7, 11));
            int landed = Feedback.Strikes;
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.21f);
            Devices.Aim(false, false);
            Assert.AreEqual(landed, Feedback.Strikes);
            Frame.Capture("exhausted");
            yield return new WaitForSeconds(2.46f);
            Assert.IsFalse(Session.Player.Body.IsExhausted);
            Devices.Aim(true, false);
            yield return new WaitForSeconds(.069f);
            Devices.Aim(false, false);
            Assert.AreEqual(landed + 1, Feedback.Strikes);
        }

        private Threat PlaceEnemy(float x)
        {
            Threat target = Enemies.Spawn(Breed.Butcher);
            target.Actor.Warp(Motor.Position + new Vector3(x, 0, 1.78f));
            return target;
        }
    }
}
