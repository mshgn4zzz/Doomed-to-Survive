using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Combat;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class EvacuationTests : LiveRun
    {
        private FieldOptions _options;

        [UnityTest]
        public IEnumerator ClearThreeWavesWithOnlyTheKeyboardAndMouse()
        {
            _options = Scope.Resolve<FieldOptions>();
            var trial = Scope.Resolve<RebuildTrial>();
            var rig = Scope.Resolve<FieldRig>();
            yield return Tap(Key.Digit2);
            yield return Tap(Key.X);
            yield return Tap(Key.F11);
            Assert.IsTrue(trial.IsActive());
            Assert.AreEqual(Order.Follow, Session.Order);
            int last = 0;
            float limit = Time.time + 80;
            float nextCall = Time.time;

            while (trial.IsActive() && trial.Phase != TrialPhase.Return && Time.time < limit)
            {
                Weapon gun = Session.Arms.Current;
                Devices.Keys();

                if (trial.Phase == TrialPhase.Warning || gun.Loaded == 0)
                {
                    if (gun.Loaded < gun.Capacity && Session.Arms.Action == WeaponMotion.Ready)
                    {
                        Devices.Keys(Key.R);
                    }
                }

                Assert.IsFalse(Session.Player.Body.IsDown);
                Threat threat = GetVisibleThreat();
                Vector3 point = new Vector3(0, 1.53f, -.7f);

                if (threat != null)
                {
                    point = threat.GetWeakPoint() - Vector3.up * .136f;

                    if (last < trial.Wave)
                    {
                        last = trial.Wave;
                        Frame.Capture("assault-" + last);
                    }
                }
                else if (trial.Phase == TrialPhase.Assault && Time.time > nextCall)
                {
                    nextCall = Time.time + 2.56f;
                    Devices.Aim(true, false);
                    yield return null;
                    continue;
                }

                AimAt(point, threat != null);
                yield return null;
            }

            Devices.Keys();
            Devices.Aim(false, false);
            Frame.Capture("run-result");
            string state = $"Wave {trial.Wave}, phase {trial.Phase}, kills {Session.Kills}, shots {Feedback.ShotCount}";
            Assert.AreEqual(TrialPhase.Return, trial.Phase, state);
            Assert.AreEqual(6, Session.Kills);
            Assert.Greater(Feedback.ShotCount, 6);
            Assert.Greater(Feedback.Connections, 5);
            Assert.Less(Feedback.ShotCount, 96);
            Assert.AreEqual(0, Enemies.Alive);
            Vector3 exit = rig.Exit + Vector3.up * 1.38f;

            for (int i = 0; i < 36; i++)
            {
                AimAt(exit, false);
                yield return null;
            }

            Devices.Aim(false, false);
            Devices.Keys(Key.W);
            yield return new WaitForSeconds(1.09f);
            Devices.Keys();
            yield return AwaitCondition(() => trial.Phase == TrialPhase.Escaped, 11, "Did not make it out together");
            Assert.IsFalse(Session.Mila.Body.IsDown);
            Assert.AreEqual(1, trial.Escapes);
            Frame.Capture("run-evacuation");
            string score = $"{Session.Kills} kills, {Feedback.ShotCount} shots, {trial.Elapsed:F2} s";
            TestContext.WriteLine("Two survivors, " + score);
        }

        private Threat GetVisibleThreat()
        {
            Threat best = null;
            float nearest = float.MaxValue;

            foreach (Threat enemy in Enemies.Threats)
            {
                if (enemy.Mind.IsDead ||
                    Physics.Linecast(Sight.Eye.position, enemy.GetWeakPoint(), FieldRig.BuildingMask))
                {
                    continue;
                }

                float distance = Vector3.Distance(Sight.Eye.position, enemy.GetWeakPoint());

                if (distance < nearest)
                {
                    nearest = distance;
                    best = enemy;
                }
            }

            return best;
        }

        private void AimAt(Vector3 target, bool isEnemy)
        {
            Vector3 angles = Quaternion.LookRotation(target - Sight.Eye.position).eulerAngles;
            Vector3 bore = Sight.Bore.eulerAngles;
            float yaw = Mathf.DeltaAngle(bore.y, angles.y);
            float pitch = Mathf.DeltaAngle(angles.x, bore.x);
            float sensitivity = _options.Sensitivity * (1 - .34f * Mathf.SmoothStep(0, 1, Sight.Aim));
            float dx = Mathf.Clamp(yaw, -8, 8) / sensitivity;
            float dy = Mathf.Clamp(pitch, -6, 6) / sensitivity;
            bool isAligned = Mathf.Abs(yaw) + Mathf.Abs(pitch) < 3.2f;
            bool isFire = isEnemy && isAligned && Session.Arms.Current.Loaded > 0;
            Devices.Aim(isFire, isEnemy, dx, dy);
        }
    }
}
