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
            var hands = Scope.Resolve<PaperHands>();
            Assert.IsTrue(hands.Equipment.IsActive);
            Frame.Capture("take-ammunition");
            yield return new WaitForSeconds(.104f);
            Transform box = hands.Equipment.Prop;
            Assert.IsNotNull(box);
            Assert.AreSame(ammo.Target.GetComponentInChildren<MeshFilter>(true).sharedMesh,
                box.GetComponent<MeshFilter>().sharedMesh);
            Assert.IsTrue(box.gameObject.activeInHierarchy);
            Assert.IsTrue(box.IsChildOf(hands.Camera.transform));
            Frame.Capture("pocket-ammunition");
            Assert.AreEqual(before + ammo.Amount, Session.Player.Pack.Count(ammo.Item));
            Assert.IsFalse(ammo.IsShowing);
            yield return new WaitForSeconds(4.21f);
            Assert.IsTrue(ammo.IsShowing);
            Assert.IsFalse(box.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator ApplyShoveAndFollowWithAHeavyStrike()
        {
            PrepareArena();
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(Motor.Position + Vector3.forward * 1.7f);
            yield return new WaitForSeconds(.18f);
            Assert.AreEqual(AttackKind.Ram, porter.Mind.Pending);
            Vector3 start = porter.Position;
            Frame.Capture("windup");
            yield return Tap(Key.V);
            yield return new WaitForSeconds(.21f);
            Assert.AreEqual(Tactic.Stagger, porter.Mind.State);
            Assert.Less(porter.Mind.Health, porter.Mind.Maximum);
            yield return new WaitForSeconds(.25f);
            Assert.Greater(Vector3.Distance(start, porter.Position), .7f);
            Frame.Capture("shove");
            yield return WaitUntilReady();
            yield return Tap(Key.Digit5);
            yield return WaitUntilReady();
            porter.Actor.Warp(Motor.Position + Vector3.forward * 1.83f);
            float previous = porter.Mind.Health;
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.417f);
            Assert.AreEqual(WeaponMotion.Heavy, Session.Arms.Action);
            Assert.AreEqual(previous, porter.Mind.Health);
            Assert.Greater(Mathf.Abs(Sight.Bank), 4);
            Frame.Capture("hatchet");
            Devices.Aim(false, false);
            yield return new WaitForSeconds(.427f);
            Assert.Less(porter.Mind.Health, previous - 121);
            Frame.Capture("strike");
            Assert.Less(Session.Player.Body.Stamina, 71);
        }

        [UnityTest]
        public IEnumerator SidestepTheLockedRushThenTakeTheReturnCharge()
        {
            PrepareArena();
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(Motor.Position + Vector3.forward * 6.5f);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(AttackKind.Ram, porter.Mind.Pending);
            Assert.IsTrue(porter.Lane.IsInPath(Motor.Position));
            Vector3 line = porter.Lane.Direction;
            Vector3 start = porter.Position;
            LookAt(porter.Position + Vector3.up);
            Frame.Capture("rush-line");
            Devices.Keys(Key.A);
            yield return new WaitForSeconds(.48f);
            Devices.Keys();
            Assert.IsFalse(porter.Lane.IsInPath(Motor.Position));
            Vector3 eye = porter.GetWeakPoint();
            yield return new WaitForSeconds(.24f);
            Assert.AreEqual(Tactic.Rush, porter.Mind.State);
            Assert.AreEqual(line, porter.Lane.Direction);
            LookAt(eye);
            Frame.Capture("ram");
            yield return new WaitForSeconds(.94f);
            Assert.AreEqual(100, Session.Player.Body.Health);
            Assert.Greater(Vector3.Distance(start, porter.Position), 7.5f);
            Assert.IsNull(porter.Lane);
            LookAt(porter.GetWeakPoint());
            yield return AwaitCondition(() => Session.Player.Body.Health < 100, 8, "No return charge");
            Assert.Greater(Session.Player.Body.Bleeding, 1);
            float health = Session.Player.Body.Health;
            yield return new WaitForSeconds(.54f);
            Assert.Greater(Session.Player.Body.Health, health - 1);
        }

        [UnityTest]
        public IEnumerator CheckClawsEmptySpaceAndOcclusion()
        {
            PrepareArena();
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(Motor.Position + Vector3.forward * 5);
            yield return new WaitForSeconds(.34f);
            Assert.AreEqual("Brace", porter.Actor.Ink.Current);
            Vector3 eye = Sight.Eye.position;
            Vector3 gap = porter.Position + Vector3.up * .136f;
            Vector3 hand = porter.Position + Vector3.up * .86f + Vector3.right * .582f;
            var through = new Ray(eye, gap - eye);
            var shot = new Ray(eye, hand - eye);
            Assert.IsFalse(Enemies.TryShoot(through, 20, 10));
            Assert.IsFalse(Enemies.TryShoot(shot, 3, 10));
            Assert.AreEqual(porter.Mind.Maximum, porter.Mind.Health);
            Assert.IsTrue(Enemies.TryShoot(shot, 20, 10));
            Assert.AreEqual(2.9f, porter.Mind.Maximum - porter.Mind.Health, .01f);
            Vector3 target = porter.GetWeakPoint();
            Assert.IsFalse(porter.IsCritical(target + Vector3.left * .32f));
            var hit = new Ray(eye, target - eye);
            Assert.IsTrue(Enemies.TryShoot(hit, 20, 10));
            Assert.AreEqual(25.4f, porter.Mind.Maximum - porter.Mind.Health, .01f);
        }

        [UnityTest]
        public IEnumerator KeepTheWeakPointPaintedAcrossAllActiveEnemyPoses()
        {
            PrepareArena();
            Threat porter = Enemies.Spawn(Breed.Porter);
            Threat announcer = Enemies.Spawn(Breed.Announcer);
            string[] charge =
            {
                "Porter", "Brace", "Ram", "MarchA", "MarchB", "MarchC", "Reel", "RushA", "RushB", "RushC",
                "Wind", "Swing", "Drag"
            };

            string[] voice = { "Announcer", "Tune", "Shout", "DriftA", "DriftB", "DriftC", "Stunned" };
            VerifyPaintedCore(porter, charge);
            VerifyPaintedCore(announcer, voice);
            yield return null;
        }

        [UnityTest]
        public IEnumerator StopAtCoverAndLoseBalanceAfterAMissedRam()
        {
            PrepareArena();
            Motor.Warp(new Vector3(3.35f, .05f, 1.16f));
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(new Vector3(3.35f, .05f, -2.44f));
            yield return new WaitForSeconds(.22f);
            Assert.IsTrue(porter.Lane.IsBlocked);
            Motor.Warp(new Vector3(.35f, .05f, .46f));
            yield return AwaitCondition(() => porter.Mind.State == Tactic.Stagger, 2, "No wall collision");
            Assert.Less(porter.Position.z, 2.45f);
            Assert.Greater(porter.Position.z, 1.6f);
            Assert.AreEqual(100, Session.Player.Body.Health);
            LookAt(porter.GetWeakPoint());
            Frame.Capture("rush-crash");
        }

        [UnityTest]
        public IEnumerator JumpOverTheFirstWaveThenLoseStaminaToTheNextOne()
        {
            PrepareArena();
            Threat announcer = Enemies.Spawn(Breed.Announcer);
            announcer.Actor.Warp(new Vector3(0, .04f, -1.6f));
            yield return new WaitForSeconds(.32f);
            LookAt(announcer.Position + Vector3.up * .94f);
            Assert.AreEqual(AttackKind.Pulse, announcer.Mind.Pending);
            Frame.Capture("tune");
            yield return AwaitCondition(() => Enemies.Waves.Count == 1, 2, "Missing pulse");
            yield return new WaitForSeconds(.39f);
            Frame.Capture("pulse");
            yield return new WaitForSeconds(.11f);
            yield return Tap(Key.Space);
            yield return new WaitForSeconds(.32f);
            Assert.IsFalse(Motor.IsGrounded);
            Assert.Greater(Motor.Position.y, PulseFront.Height);
            yield return new WaitForSeconds(.49f);
            Assert.AreEqual(100, Session.Player.Body.Health);
            Assert.AreEqual(0, Session.Player.Body.Stun);
            yield return AwaitCondition(() => Session.Player.Body.Stun > 0, 5, "No wave hit");
            Assert.AreEqual(100 - PulseFront.Damage, Session.Player.Body.Health);
            Assert.LessOrEqual(Session.Player.Body.Stamina, 100 - PulseFront.StaminaCost);
            Assert.AreEqual(0, Session.Player.Body.Poison);
            Frame.Capture("ringing");
        }

        [UnityTest]
        public IEnumerator ShelterBehindTheWallAfterTheCall()
        {
            PrepareArena();
            Motor.Warp(new Vector3(3.35f, .05f, 1.34f));
            Threat announcer = Enemies.Spawn(Breed.Announcer);
            announcer.Actor.Warp(new Vector3(3.35f, .05f, -2.44f));
            yield return AwaitCondition(() => Enemies.Waves.Count > 0, 2, "Missing pulse");
            Motor.Warp(new Vector3(3.35f, .05f, 4.65f));
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(100, Session.Player.Body.Health);
            Assert.AreEqual(100, Session.Player.Body.Stamina);
        }

        [UnityTest]
        public IEnumerator FireIntoTheOpenChestAndPreventARelease()
        {
            PrepareArena();
            Threat announcer = Enemies.Spawn(Breed.Announcer);
            announcer.Actor.Warp(new Vector3(0, .04f, -3.4f));
            yield return new WaitForSeconds(.2f);
            Assert.AreEqual(AttackKind.Pulse, announcer.Mind.Pending);
            LookAt(announcer.GetWeakPoint());
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.29f);
            Devices.Aim(true, true);
            yield return null;
            yield return null;
            Devices.Aim(false, false);
            Assert.AreEqual(Tactic.Stagger, announcer.Mind.State);
            Assert.AreEqual(AttackKind.None, announcer.Mind.Pending);
            yield return new WaitForSeconds(.82f);
            Assert.AreEqual(0, Enemies.Waves.Count);
            Assert.AreEqual(100, Session.Player.Body.Health);
            Frame.Capture("interrupt");
        }

        [UnityTest]
        public IEnumerator RespectHoldFireThenProtectThePlayer()
        {
            Orders.Direct(Order.Hold);
            Orders.ToggleFire();
            Threat porter = Enemies.Spawn(Breed.Porter);
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(8, Session.Ammunition);
            Assert.AreEqual(porter.Mind.Maximum, porter.Mind.Health);
            Orders.ToggleFire();
            yield return AwaitCondition(() => Session.Ammunition < 8, 5, "Companion ignored fire at will");
            Assert.Less(porter.Mind.Health, porter.Mind.Maximum);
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

        private void VerifyPaintedCore(Threat enemy, string[] frames)
        {
            foreach (string frame in frames)
            {
                enemy.Actor.Ink.Show(frame);
                Vector3 target = enemy.GetWeakPoint();
                Vector3 eye = Sight.Eye.position;
                var aim = new Ray(eye, target - eye);
                Assert.IsTrue(enemy.Actor.Ink.TryIntersect(aim, 50, out Vector3 pixel), frame);
                Assert.Less(Vector3.Distance(pixel, target), .001f);
                Assert.IsTrue(enemy.IsCritical(pixel), frame);
            }
        }
    }
}
