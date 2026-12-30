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
    public class KnockoutTests : LiveRun
    {
        [UnityTest]
        public IEnumerator DrawMyOwnPistolShootTheRangeAndReloadOnTheFloor()
        {
            PrepareArena();
            Motor.Warp(new Vector3(-14.45f, .04f, -2.32f));
            yield return Tap(Key.Digit2);
            yield return WaitUntilReady();
            Assert.AreEqual(WeaponId.Carbine, Session.Arms.Current.Id);
            Weapon pistol = Session.Arms.Kit.Get(WeaponId.Pistol);
            int rounds = pistol.Loaded;
            int reserve = Session.Player.Pack.Count(pistol.Ammo);
            yield return Tap(Key.F10);
            yield return WaitUntilReady();
            Vector3 spot = Motor.Position;
            Assert.IsTrue(Session.Arms.CanDefend());
            Assert.AreSame(pistol, Session.Arms.Current);
            LookAt(new Vector3(-14.45f, 1.48f, .52f));
            Frame.Capture("down-pistol");
            Devices.Keys(Key.W, Key.LeftShift, Key.Space, Key.Digit3);
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.38f);
            Assert.Greater(Sight.Aim, .95f);
            Assert.Less(Vector3.Distance(spot, Motor.Position), .035f);
            Assert.AreSame(pistol, Session.Arms.Current);
            Frame.Capture("down-sight");
            Devices.Keys();
            Devices.Aim(true, true);
            yield return null;
            yield return null;
            Assert.AreEqual(1, Feedback.ShotCount);
            Assert.AreEqual(1, Feedback.Targets);
            Assert.AreEqual(rounds - 1, pistol.Loaded);
            Frame.Capture("down-shot");
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(1, Feedback.ShotCount);
            Devices.Aim(false, false);
            yield return Tap(Key.R);
            Assert.AreEqual(WeaponMotion.Reload, Session.Arms.Action);
            yield return new WaitForSeconds(.58f);
            Frame.Capture("down-reload");
            yield return WaitUntilReady();
            Assert.IsTrue(Session.Player.Body.IsDown);
            Assert.AreEqual(rounds, pistol.Loaded);
            Assert.AreEqual(reserve - 1, Session.Player.Pack.Count(pistol.Ammo));
            Assert.AreEqual(0, Session.Rescues);
        }

        [UnityTest]
        public IEnumerator HitALiveThreatFromTheFloorAndKeepTheFightGoingAfterSurrender()
        {
            PrepareArena();
            yield return Tap(Key.F10);
            yield return WaitUntilReady();
            Threat target = Enemies.Spawn(Breed.Announcer);
            target.Actor.Warp(new Vector3(0, .04f, -3.4f));
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.262f);
            LookAt(target.GetWeakPoint());
            float health = target.Mind.Health;
            Devices.Aim(true, true);
            yield return null;
            yield return null;
            Assert.IsTrue(Session.Player.Body.IsDown);
            Assert.AreEqual(1, Feedback.ShotCount);
            Assert.Less(target.Mind.Health, health);
            Frame.Capture("down-hit");
            Devices.Aim(false, false);
            int rounds = Session.Arms.Current.Loaded;
            float wounded = target.Mind.Health;
            yield return Tap(Key.Enter);
            Assert.IsFalse(Session.Player.Body.IsDown);
            Assert.AreEqual(1, Enemies.Alive);
            Assert.AreEqual(wounded, target.Mind.Health);
            Assert.AreEqual(rounds, Session.Arms.Current.Loaded);
            Assert.AreEqual(0, Session.Rescues);
        }

        [UnityTest]
        public IEnumerator ReturnOnBleedOutWithoutTriggeringAnotherRescue()
        {
            PrepareArena();
            var rig = Scope.Resolve<FieldRig>();
            Motor.Warp(new Vector3(-14.45f, .04f, -2.32f));
            yield return Tap(Key.F10);
            yield return WaitUntilReady();
            Session.Advance(Expedition.BleedOutSeconds - Session.Player.Body.DownSeconds - .19f);
            Assert.IsTrue(Session.Player.Body.IsDown);
            yield return new WaitForSeconds(.28f);
            Assert.IsFalse(Session.Player.Body.IsDown);
            Assert.Less(Vector3.Distance(rig.Spawn, Motor.Position), .21f);
            Assert.AreEqual(0, Session.Rescues);
            Assert.AreEqual(SharedMoment.Return, Session.History.Latest);
        }

        [UnityTest]
        public IEnumerator KeepTheTargetInSightWhileMilaLiftsMeThenReturnToMyKnife()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 1.28f);
            yield return Tap(Key.Digit4);
            yield return WaitUntilReady();
            LookAt(Mila.GetChest());
            var director = Scope.Resolve<MilaDirector>();
            yield return Tap(Key.F10);
            yield return AwaitCondition(() => director.ReviveTime > .36f, 4, "Mila never arrived");
            Assert.IsTrue(Session.Arms.CanDefend());
            Devices.Aim(false, true, 555);
            yield return null;
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.32f);
            float yaw = Sight.Yaw;
            Assert.Greater(Sight.Aim, .95f);
            Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
            yield return new WaitForSeconds(.26f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw, Sight.Yaw)), .1f);
            int rounds = Session.Arms.Current.Loaded;
            Devices.Aim(true, true);
            yield return null;
            yield return null;
            Assert.AreEqual(rounds - 1, Session.Arms.Current.Loaded);
            Frame.Capture("down-defend");
            yield return AwaitCondition(() => Session.Player.Body.IsDown == false, 4, "Assistance stopped");
            yield return WaitUntilReady();
            yield return new WaitForSeconds(.41f);
            Assert.AreEqual(1, Session.Rescues);
            Assert.AreEqual(WeaponId.Knife, Session.Arms.Current.Id);
            Assert.AreEqual(WeaponMotion.Ready, Session.Arms.Action);
            Assert.AreEqual(1, Feedback.ShotCount);
            Assert.AreEqual(rounds - 1, Session.Arms.Kit.Get(WeaponId.Pistol).Loaded);
            Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
            Devices.Aim(false, false);
        }

        [UnityTest]
        public IEnumerator SurrenderWithEnterEvenWithoutASidearmAndLeaveMilaWhereSheWas()
        {
            PrepareArena();
            var rig = Scope.Resolve<FieldRig>();
            Motor.Warp(new Vector3(-14.45f, .04f, -4.89f));
            yield return Tap(Key.Digit2);
            yield return WaitUntilReady();
            Session.Arms.Kit.SetOwned(WeaponId.Pistol, false);
            Weapon rifle = Session.Arms.Current;
            int rounds = rifle.Loaded;
            yield return Tap(Key.F10);
            Devices.Aim(true, true);
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(.65f);
            Frame.Capture("down-empty");
            Assert.IsTrue(Session.Player.Body.IsDown);
            Assert.IsFalse(Session.Arms.CanDefend());
            Assert.AreEqual(0, Sight.Aim);
            Assert.AreEqual(0, Feedback.ShotCount);
            Assert.AreEqual(rounds, rifle.Loaded);
            Vector3 partner = Mila.Position;
            yield return Tap(Key.Enter);
            Assert.IsFalse(Session.Player.Body.IsDown);
            Assert.IsFalse(Session.Mila.Body.IsDown);
            Assert.AreEqual(0, Session.Rescues);
            Assert.Less(Vector3.Distance(rig.Spawn, Motor.Position), .21f);
            Assert.Less(Vector3.Distance(partner, Mila.Position), .25f);
            Assert.IsFalse(Session.Arms.Kit.IsOwned(WeaponId.Pistol));
            Assert.AreSame(rifle, Session.Arms.Current);
            yield return new WaitForSeconds(1.35f);
            Assert.AreEqual(0, Feedback.ShotCount);
            Devices.Aim(false, false);
        }

        [UnityTest]
        public IEnumerator LetGoOfTheRescueGripWhenIWatchTheOppositeDoorUnarmed()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 1.28f);
            yield return Tap(Key.Digit4);
            yield return WaitUntilReady();
            Session.Arms.Kit.SetOwned(WeaponId.Pistol, false);
            LookAt(Mila.GetChest());
            yield return Tap(Key.F10);
            yield return AwaitCondition(() => Mila.Assist.Rescue.IsHolding, 2.4f, "Could not take her hand");
            var options = Scope.Resolve<FieldOptions>();
            Devices.Aim(false, false, 150 / options.Sensitivity);
            yield return null;
            Devices.Aim(false, false);
            yield return new WaitForSeconds(.173f);
            Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
            Assert.IsFalse(Session.Arms.CanDefend());
            float yaw = Sight.Yaw;
            Frame.Capture("down-away");
            yield return AwaitCondition(() => Session.Player.Body.IsDown == false, 4, "Mila stopped helping");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw, Sight.Yaw)), .1f);
            Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
            Assert.AreEqual(1, Session.Rescues);
        }

        [UnityTest]
        public IEnumerator InterruptDrinkingWhenKnockedDownAndRequireAFreshPressToShoot()
        {
            PrepareArena();
            var supplies = Scope.Resolve<SupplyActions>();
            Session.Player.Body.SpendNeeds(0, 27, 0);
            Session.Player.Pack.Add(Item.Water, 1);
            int bottles = Session.Player.Pack.Count(Item.Water);
            Assert.AreEqual(TransferResult.Done, supplies.Start(Item.Water, false));
            yield return new WaitForSeconds(.215f);
            Assert.IsTrue(Session.PlayerUse.IsActive);
            Devices.Aim(true, false);
            yield return Tap(Key.F10);
            yield return WaitUntilReady();
            yield return new WaitForSeconds(.24f);
            Assert.IsTrue(Session.Arms.CanDefend());
            Assert.IsFalse(Session.PlayerUse.IsActive);
            Assert.AreEqual(bottles, Session.Player.Pack.Count(Item.Water));
            Assert.AreEqual(0, Feedback.ShotCount);
            Devices.Aim(false, false);
            yield return null;
            Devices.Aim(true, false);
            yield return null;
            yield return null;
            Assert.AreEqual(1, Feedback.ShotCount);
            Devices.Aim(false, false);
        }

        [UnityTest]
        public IEnumerator RespawnAloneIfTheRescuerFallsAndComeBackToSaveHer()
        {
            Orders.Direct(Order.Hold);
            var director = Scope.Resolve<MilaDirector>();
            var rig = Scope.Resolve<FieldRig>();
            Motor.Warp(Mila.Position + Vector3.back * 1.3f);
            yield return null;
            LookAt(Mila.GetChest());
            yield return Tap(Key.F10);
            yield return AwaitCondition(() => director.ReviveTime > 1, 4, "Mila never reached my hand");
            Assert.IsTrue(Mila.Assist.Rescue.IsHolding);
            Vector3 point = Mila.Position;
            yield return Tap(Key.F4);
            Assert.IsFalse(Session.Player.Body.IsDown);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Assert.AreEqual(0, director.ReviveTime);
            Assert.IsFalse(Mila.Assist.Rescue.IsVisible);
            Assert.AreEqual(0, Session.Rescues);
            Assert.Less(Vector3.Distance(rig.Spawn, Motor.Position), .21f);
            yield return new WaitForSeconds(1.61f);
            Assert.Less(Vector3.Distance(point, Mila.Position), .017f);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Assert.AreEqual("Down", Mila.Actor.Ink.Current);
            Frame.Capture("down-return");
            Motor.Warp(point + Vector3.back * 1.31f);
            yield return new WaitForSeconds(.23f);
            LookAt(Mila.GetChest());
            yield return null;
            Devices.Keys(Key.F);
            yield return AwaitCondition(() => Session.Mila.Body.IsDown == false, 5, "Mila could not be revived");
            Devices.Keys();
            Assert.AreEqual(1, Session.Rescues);
        }
    }
}
