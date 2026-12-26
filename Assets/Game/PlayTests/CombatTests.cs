using System.Collections;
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
    public class CombatTests : LiveRun
    {
        [UnityTest]
        public IEnumerator FireAtRangeAndLootRenewableStock()
        {
            PrepareArena();
            Motor.Warp(new Vector3(-14.45f, .04f, -4.89f));
            yield return new WaitForSeconds(.19f);
            LookAt(new Vector3(-14.45f, 1.48f, .52f));
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.29f);
            Frame.Capture("range-sights");
            Devices.Aim(true, true);
            yield return null;
            yield return null;
            Assert.AreEqual(1, Feedback.ShotCount);
            Assert.AreEqual(1, Feedback.Targets);
            Assert.Greater(Feedback.Record, 75);
            Frame.Capture("muzzle");
            yield return new WaitForSeconds(.49f);
            Assert.AreEqual(1, Feedback.ShotCount);
            Devices.Aim(false, false);
            yield return new WaitForSeconds(.5f);
            LookAt(new Vector3(-14.53f, 1.19f, -3.4f));
            yield return null;
            yield return null;
            var interaction = Scope.Resolve<FieldInteraction>();
            SupplyPoint ammo = interaction.Focus;
            Assert.IsNotNull(ammo, interaction.Prompt);
            Assert.AreEqual(Item.PistolRounds, ammo.Item);
            int before = Session.Player.Pack.Count(ammo.Item);
            Frame.Capture("ammunition");
            yield return Tap(Key.F);
            yield return new WaitForSeconds(.15f);
            Frame.Capture("take-ammunition");
            Assert.AreEqual(before + ammo.Amount, Session.Player.Pack.Count(ammo.Item));
            Assert.IsFalse(ammo.IsShowing);
            yield return new WaitForSeconds(4.21f);
            Assert.IsTrue(ammo.IsShowing);
        }

        [UnityTest]
        public IEnumerator ApplyShoveAndFollowWithAHeavyStrike()
        {
            PrepareArena();
            Threat zina = Enemies.Spawn(Breed.Butcher);
            zina.Actor.Warp(Motor.Position + Vector3.forward * 1.7f);
            yield return new WaitForSeconds(.18f);
            Assert.AreEqual(AttackKind.Cleaver, zina.Mind.Pending);
            Vector3 start = zina.Position;
            Frame.Capture("windup");
            yield return Tap(Key.V);
            yield return new WaitForSeconds(.21f);
            Assert.AreEqual(Tactic.Stagger, zina.Mind.State);
            Assert.Less(zina.Mind.Health, zina.Mind.Maximum);
            yield return new WaitForSeconds(.25f);
            Assert.Greater(Vector3.Distance(start, zina.Position), .7f);
            Frame.Capture("shove");
            yield return WaitUntilReady();
            yield return Tap(Key.Digit5);
            yield return WaitUntilReady();
            zina.Actor.Warp(Motor.Position + Vector3.forward * 1.83f);
            float previous = zina.Mind.Health;
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.417f);
            Assert.AreEqual(WeaponMotion.Heavy, Session.Arms.Action);
            Assert.AreEqual(previous, zina.Mind.Health);
            Assert.Greater(Mathf.Abs(Sight.Bank), 4);
            Frame.Capture("hatchet");
            Devices.Aim(false, false);
            yield return new WaitForSeconds(.427f);
            Assert.Less(zina.Mind.Health, previous - 121);
            Frame.Capture("strike");
            Assert.Less(Session.Player.Body.Stamina, 71);
        }

        [UnityTest]
        public IEnumerator AvoidThenTakeTelegraphedCleaver()
        {
            PrepareArena();
            Threat zina = Enemies.Spawn(Breed.Butcher);
            zina.Actor.Warp(Motor.Position + Vector3.forward * 1.91f);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(AttackKind.Cleaver, zina.Mind.Pending);
            Devices.Keys(Key.S);
            yield return new WaitForSeconds(.72f);
            Devices.Keys();
            Assert.AreEqual(100, Session.Player.Body.Health);
            Assert.AreEqual(Tactic.Recover, zina.Mind.State);
            yield return AwaitCondition(() => Session.Player.Body.Health < 100, 8, "No follow-up cleaver hit");
            Assert.Greater(Session.Player.Body.Bleeding, 1);
        }

        [UnityTest]
        public IEnumerator DodgeWebAndUseWallsAgainstWeaver()
        {
            PrepareArena();
            Threat spider = Enemies.Spawn(Breed.Weaver);
            spider.Actor.Warp(new Vector3(0, .04f, -1.6f));
            yield return new WaitForSeconds(.32f);
            Assert.AreEqual(AttackKind.Web, spider.Mind.Pending);
            Frame.Capture("venom");
            Devices.Keys(Key.A);
            yield return new WaitForSeconds(.66f);
            Devices.Keys();
            yield return new WaitForSeconds(.95f);
            Assert.AreEqual(0, Session.Player.Body.Snare);
            Assert.AreEqual(100, Session.Player.Body.Health);
            Enemies.Clear();
            Motor.Warp(new Vector3(0, .04f, -8.8f));
            spider = Enemies.Spawn(Breed.Weaver);
            spider.Actor.Warp(new Vector3(0, .04f, -1.6f));
            yield return AwaitCondition(() => Session.Player.Body.Snare > 0, 5, "Stationary player not hit by web");
            Assert.Greater(Session.Player.Body.Poison, 0);
            Frame.Capture("webbed");
            float health = Session.Player.Body.Health;
            yield return AwaitCondition(() => spider.Mind.Pending == AttackKind.Sidearm, 4, "No pistol cue");
            yield return new WaitForSeconds(.76f);
            Assert.Less(Session.Player.Body.Health, health - 10);
            Assert.AreEqual(Tactic.Recover, spider.Mind.State);
            Session.Player.Pack.Add(Item.Tablets, 1);
            Assert.IsTrue(Session.Player.Body.TryUse(Session.Player.Pack, Item.Tablets));
            yield return AwaitCondition(() => spider.Mind.Pending == AttackKind.Sidearm, 4, "No second pistol cue");
            float remaining = Session.Player.Body.Health;
            Motor.Warp(new Vector3(3.83f, .05f, 4.17f));
            yield return new WaitForSeconds(.77f);
            Assert.AreEqual(remaining, Session.Player.Body.Health);
        }

        [UnityTest]
        public IEnumerator RespectHoldFireThenProtectThePlayer()
        {
            Orders.Direct(Order.Hold);
            Orders.ToggleFire();
            Threat zina = Enemies.Spawn(Breed.Butcher);
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(8, Session.Ammunition);
            Assert.AreEqual(zina.Mind.Maximum, zina.Mind.Health);
            Orders.ToggleFire();
            yield return AwaitCondition(() => Session.Ammunition < 8, 5, "Companion ignored fire at will");
            Assert.Less(zina.Mind.Health, zina.Mind.Maximum);
            Frame.Capture("cover-fire");
            yield return Tap(Key.F8);
            yield return new WaitForSeconds(.28f);
            Assert.AreEqual(0, Enemies.Alive);
            var brain = Scope.Resolve<MilaDirector>();
            Assert.IsNull(brain.Target);
        }

        [UnityTest]
        public IEnumerator PickUpDroppedMagazineInWorld()
        {
            PrepareArena();
            Bag pack = Session.Player.Pack;
            int reserve = pack.Count(Item.PistolRounds);
            Session.Player.Body.SpendNeeds(0, 0, 81);
            WeaponCycle arms = Session.Arms;

            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue(arms.TryFire());
                yield return WaitUntilReady();
            }

            Assert.IsTrue(arms.TryReload(.12f));
            yield return WaitUntilReady();
            Assert.AreEqual(reserve - 8, pack.Count(Item.PistolRounds));
            Assert.AreEqual(0, arms.Current.Loaded);
            var yard = Scope.Resolve<LootYard>();
            SupplyPoint loose = yard.Points[yard.Points.Count - 1];
            Assert.IsNotNull(loose.Drop);
            Assert.IsFalse(loose.Drop.IsAtRest);
            Assert.Greater(loose.Position.y, .64f);
            LookAt(Motor.Position + Vector3.forward * .78f + Vector3.up * .047f);
            yield return new WaitForSeconds(.7f);
            Assert.IsTrue(loose.Drop.IsAtRest);
            Assert.Less(loose.Position.y, .08f);
            yield return null;
            yield return null;
            var use = Scope.Resolve<FieldInteraction>();
            Assert.AreSame(loose, use.Focus, use.Prompt);
            Frame.Capture("dropped");
            yield return Tap(Key.F);
            yield return new WaitForSeconds(.15f);
            Frame.Capture("take-magazine");
            Assert.AreEqual(reserve, pack.Count(Item.PistolRounds));
        }
    }
}
