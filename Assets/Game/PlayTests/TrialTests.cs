using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Presentation;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class TrialTests : LiveRun
    {
        [UnityTest]
        public IEnumerator RunThreeWavesAndEscortMilaBackToTheLift()
        {
            PrepareArena();
            var trial = Scope.Resolve<RebuildTrial>();
            var hall = Scope.Resolve<ShiftingHall>();
            var rig = Scope.Resolve<FieldRig>();
            float light = RenderSettings.sun.intensity;
            yield return Tap(Key.F11);
            Assert.AreEqual(TrialPhase.Warning, trial.Phase);
            Assert.IsFalse(Enemies.IsSafe());
            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(3, hall.Standing);
            Assert.Less(RenderSettings.sun.intensity, light);
            Frame.Capture("trial");
            yield return Tap(Key.F1);
            Assert.AreEqual(BookPage.Exercises, Book.Current);
            float time = trial.Elapsed;
            yield return new WaitForSecondsRealtime(.26f);
            Assert.AreEqual(time, trial.Elapsed);
            yield return Tap(Key.Escape);

            for (int wave = 1; wave <= 3; wave++)
            {
                yield return AwaitCondition(() => trial.Phase == TrialPhase.Assault, 24, "No new assault");
                Assert.AreEqual(wave, Enemies.Alive);
                yield return new WaitForSeconds(.51f);
                Frame.Capture("wave-" + wave);

                foreach (Threat enemy in Enemies.Threats)
                {
                    if (enemy.Mind.IsDead == false)
                    {
                        Enemies.Damage(enemy, 500, enemy.GetWeakPoint(), Vector3.forward, 0, true);
                    }
                }

                yield return null;
            }

            Assert.AreEqual(6, Session.Kills);
            Assert.AreEqual(TrialPhase.Return, trial.Phase);
            Assert.IsFalse(Enemies.IsSafe());
            LookAt(rig.Exit + Vector3.up);
            Frame.Capture("return");
            Motor.Warp(rig.Exit);
            yield return new WaitForSeconds(.27f);
            Assert.AreEqual(TrialPhase.Return, trial.Phase);
            yield return Tap(Key.X);
            Assert.AreEqual(Order.Follow, Session.Order);
            yield return AwaitCondition(() => trial.Phase == TrialPhase.Escaped, 14, "No joint escape");
            Assert.IsTrue(Enemies.IsSafe());
            Assert.AreEqual(1, trial.Escapes);
            Assert.AreEqual(0, hall.Standing);
            yield return new WaitForSeconds(1.7f);
            Assert.AreEqual(light, RenderSettings.sun.intensity, .01f);
            Frame.Capture("escaped");
        }

        [UnityTest]
        public IEnumerator KeepThePlayerClearOfTheRisingPanelsAndAllowAbort()
        {
            Motor.Warp(new Vector3(-2.66f, .05f, -.18f));
            var trial = Scope.Resolve<RebuildTrial>();
            var hall = Scope.Resolve<ShiftingHall>();
            Vector3 here = Motor.Position;
            yield return Tap(Key.F11);
            yield return new WaitForSeconds(2.12f);
            Assert.Less(hall.Standing, 3);
            Assert.Less(Vector3.Distance(Motor.Position, here), .18f);
            Assert.IsFalse(Physics.CheckSphere(here + Vector3.up, .24f, FieldRig.BuildingMask));
            yield return Tap(Key.F11);
            Assert.AreEqual(TrialPhase.Idle, trial.Phase);
            Assert.AreEqual(0, hall.Standing);
            yield return Tap(Key.F11);
            yield return Tap(Key.F8);
            Assert.AreEqual(TrialPhase.Idle, trial.Phase);
            Assert.IsTrue(Enemies.IsSafe());
            yield return Tap(Key.F11);
            yield return Tap(Key.F9);
            Assert.IsFalse(trial.IsActive());
            Assert.AreEqual(0, trial.Escapes);
        }

        [UnityTest]
        public IEnumerator LetMilaNavigateAroundANewPartition()
        {
            var hall = Scope.Resolve<ShiftingHall>();
            Mila.Actor.Warp(new Vector3(-2.69f, .07f, .84f));
            Motor.Warp(new Vector3(-2.45f, .05f, -6.31f));
            Orders.Direct(Order.Hold);
            yield return Tap(Key.F11);
            yield return new WaitForSeconds(2.28f);
            Assert.AreEqual(3, hall.Standing);
            Assert.IsTrue(Physics.Linecast(Sight.Eye.position, Mila.GetChest(), FieldRig.BuildingMask));
            Frame.Capture("threshold");
            yield return Tap(Key.X);
            yield return AwaitCondition(Orders.IsTogether, 10, "Companion was trapped at the wall");
            yield return Tap(Key.F8);
            Assert.AreEqual(0, hall.Standing);
            Assert.IsTrue(Enemies.IsSafe());
        }
    }
}
