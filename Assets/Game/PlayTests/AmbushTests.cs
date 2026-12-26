using System.Collections;
using Landing.Behaviour;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public class AmbushTests : LiveRun
    {
        [UnityTest]
        public IEnumerator StrikeWithAPlantedFistAndDriveThePlayerBack()
        {
            PrepareArena();
            Threat porter = Enemies.Spawn(Breed.Porter);
            Vector3 start = Motor.Position;
            porter.Actor.Warp(start + Vector3.forward * 1.52f);
            yield return new WaitForSeconds(.25f);
            Assert.AreEqual(AttackKind.Hook, porter.Mind.Pending);
            Assert.AreEqual("Wind", porter.Actor.Ink.Current);
            Assert.IsNull(porter.Lane);
            LookAt(porter.GetWeakPoint() - Vector3.up * .32f);
            yield return null;
            Frame.Capture("hook");
            yield return AwaitCondition(() => Session.Player.Body.Health < 100, 1.1f, "Missed a stationary target");
            Assert.AreEqual("Swing", porter.Actor.Ink.Current);
            Assert.AreEqual(Tactic.Recover, porter.Mind.State);
            Assert.Greater(Session.Player.Body.Bleeding, 1);
            Frame.Capture("hook-impact");
            yield return new WaitForSeconds(.195f);
            Assert.AreEqual("Drag", porter.Actor.Ink.Current);
            Assert.Less(Motor.Position.z, start.z - .19f);
            Assert.AreEqual(76, Session.Player.Body.Health, 1);
            Frame.Capture("hook-finish");
        }

        [UnityTest]
        public IEnumerator AvoidTheLockedArcByMovingBehindTheAttacker()
        {
            PrepareArena();
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(Motor.Position + Vector3.forward * 1.4f);
            yield return new WaitForSeconds(.21f);
            Assert.AreEqual(AttackKind.Hook, porter.Mind.Pending);
            Motor.Warp(porter.Position + Vector3.forward * 1.28f);
            yield return new WaitForSeconds(.58f);
            Assert.AreEqual(Tactic.Recover, porter.Mind.State);
            Assert.AreEqual(100, Session.Player.Body.Health);
        }

        [UnityTest]
        public IEnumerator BackOutOfTheHookWhenFreeToMove()
        {
            Orders.Direct(Order.Explore);
            Orders.ToggleFire();
            Mila.Actor.Warp(new Vector3(0, .05f, -4.18f));
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(new Vector3(0, .05f, -2.77f));
            yield return new WaitForSeconds(.16f);
            Assert.IsTrue(porter.IsLockedOnMila);
            Assert.AreEqual(AttackKind.Hook, porter.Mind.Pending);
            yield return new WaitForSeconds(.47f);
            Assert.Greater(Vector3.Distance(Mila.Position, porter.Position), Predator.HookReach);
            Assert.AreEqual(100, Session.Mila.Body.Health);
            Assert.Less(Session.Mila.Body.Stamina, 100);
        }

        [UnityTest]
        public IEnumerator ReleaseASecondWaveOnlyAfterBeingBadlyWounded()
        {
            PrepareArena();
            Threat caller = Enemies.Spawn(Breed.Announcer);
            caller.Actor.Warp(Motor.Position + Vector3.forward * 4.12f);
            Assert.IsTrue(caller.Mind.Damage(74, false, 0));
            yield return new WaitForSeconds(.52f);
            LookAt(caller.Position + Vector3.up * 1.23f);
            yield return null;
            Frame.Capture("wounded");
            Assert.AreEqual(AttackKind.Pulse, caller.Mind.Pending);
            yield return new WaitForSeconds(.7f);
            Assert.AreEqual(1, Enemies.Waves.Count, caller.Mind.State.ToString());
            Assert.AreEqual(AttackKind.Echo, caller.Mind.Pending);
            yield return new WaitForSeconds(.12f);
            Frame.Capture("echo");
            yield return AwaitCondition(() => Enemies.Waves.Count == 2, 1.37f, "Missing echo");
            Assert.AreEqual(Tactic.Recover, caller.Mind.State);
            Assert.AreEqual(83, Session.Player.Body.Health, .01f);
            yield return new WaitForSeconds(.52f);
            Assert.AreEqual(66, Session.Player.Body.Health, .01f);
        }
    }
}
