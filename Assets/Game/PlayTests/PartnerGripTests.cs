using System.Collections;
using Landing.Behaviour;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class PartnerGripTests : LiveRun
    {
        private bool _isSeries;

        [UnityTest]
        public IEnumerator KeepTheBarrelFixedOnTheTargetWhileBothArmsAreVisibleFromEveryBearing()
        {
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            Mila.Actor.Warp(new Vector3(0, .05f, -5));
            Orders.Direct(Order.Hold);
            yield return null;
            Vector3 target = Mila.Position + new Vector3(0, 1.152f, 10.36f);

            CheckAngles("pistol", target, false);
            CheckAngles("low", target, true);
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            CheckAngles("carbine", target, false);
            CheckAngles("duck", target, true);
            Assert.IsTrue(Mila.Arms.IsRaised);
            Mila.Show("Idle", target);
            Assert.IsFalse(Mila.Arms.IsRaised);
            Assert.IsFalse(Mila.Arms.Weapon.Frame.gameObject.activeInHierarchy);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FitBothMagazinesFireAndRecoverWithoutHyperextendingAnElbow()
        {
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            Mila.Actor.Warp(new Vector3(0, .05f, -5));
            Orders.Direct(Order.Hold);
            yield return null;
            Vector3 target = Mila.Position + new Vector3(0, 1.182f, 7.136f);
            CheckMotion("pistol", target);
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            CheckMotion("carbine", target);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SeeTheFlashAtTheCarbineAndRecoverFromTheShotInTheWorld()
        {
            Mila.Actor.Warp(new Vector3(0, .05f, -6.31f));
            Motor.Warp(new Vector3(1.58f, .05f, -5.36f));
            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            Orders.Direct(Order.Hold);
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(new Vector3(0, .05f, 5.84f));
            yield return null;
            LookAt(Mila.Position + new Vector3(0, 1.247f, .19f));
            yield return AwaitCondition(() => Mila.Arms.TimeAfterShot < .015f, 4, "No live shot");
            Assert.IsTrue(Mila.Arms.IsRaised);
            Assert.IsTrue(Mila.Arms.Weapon.IsCarbine);
            Assert.Less(porter.Mind.Health, porter.Mind.Maximum);
            ImpactPool effects = Scope.Resolve<ImpactPool>();
            Vector3 start = Mila.Arms.Weapon.GetBarrel();
            Assert.IsTrue(effects.PartnerLight.IsLit);
            Assert.AreEqual(start, effects.PartnerLight.Position);
            effects.PlayerLight.Show(Sight.Eye.position);
            Assert.AreEqual(start, effects.PartnerLight.Position);
            Assert.IsTrue(effects.PlayerLight.IsLit);
            Frame.Capture("mila-live-flash");
            yield return null;
            yield return null;
            Vector3 kick = Mila.Arms.Weapon.GetBarrel();
            Assert.AreEqual(kick, effects.PartnerLight.Position);
            Assert.Greater(kick.y - start.y, .015f);
            Assert.Less(kick.z, start.z);
            Frame.Capture("mila-live-recoil");
            yield return new WaitForSeconds(.073f);
            Assert.Less(Vector3.Distance(start, Mila.Arms.Weapon.GetBarrel()), .09f);
            Mila.TryDamage(200, 0, 0, 0);
            yield return null;
            yield return null;
            Assert.IsFalse(Mila.Arms.IsRaised);
        }

        private void CheckAngles(string series, Vector3 target, bool isLow)
        {
            Vector3 barrel = default;
            int count = 12;

            if (isLow)
            {
                count = 8;
            }

            for (int i = 0; i < count; i++)
            {
                PlaceEye(i * (360f / count), isLow);
                Mila.Aim(target, isLow, 1);
                MilaFirearm current = Mila.Arms.Weapon;
                Vector3 muzzle = current.GetBarrel();

                if (i == 0)
                {
                    barrel = muzzle;
                }

                Assert.That(Vector3.Distance(barrel, muzzle), Is.LessThan(.0001f));
                Assert.That(Vector3.Angle(current.Frame.forward, target - muzzle), Is.LessThan(.07f));
                Assert.AreEqual(i, Mila.Actor.Ink.Views.Index);
                Assert.That(Mila.Arms.Left.Reach, Is.InRange(.24f, 1.06f));
                Assert.That(Mila.Arms.Right.Reach, Is.InRange(.24f, 1.06f));

                if (_isSeries || i == 2 || i == count - 2)
                {
                    Frame.Capture($"carry-{series}-{i:D2}");
                }
            }
        }

        private void CheckMotion(string series, Vector3 target)
        {
            PlaceEye(-59, false);
            Mila.Aim(target, false, 1);
            MilaArms grip = Mila.Arms;
            Transform magazine = grip.Weapon.Magazine;
            grip.Fire(true);
            float reach = 0;

            for (int i = 0; i < 21; i++)
            {
                grip.Advance(.015f);
                Mila.Aim(target, false, 1);
                reach = Mathf.Max(reach, grip.Left.Reach, grip.Right.Reach);
            }

            for (int i = 0; i <= 50; i++)
            {
                float phase = i * .02f;
                Mila.Reload(target, phase);
                reach = Mathf.Max(reach, grip.Left.Reach, grip.Right.Reach);

                if (i == 19 || _isSeries && i % 3 == 0)
                {
                    Frame.Capture($"exchange-{series}-{i:D2}");
                }

                if (i == 19)
                {
                    Assert.Less(magazine.localPosition.y, -.24f);
                }

                if (i >= 35)
                {
                    Assert.Less(magazine.localPosition.sqrMagnitude, .00001f);
                }
            }

            Assert.Less(reach, 1.08f, series);
        }

        private void PlaceEye(float angle, bool isLow)
        {
            Vector3 offset = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
            float height = 1.59f;
            float eyeLine = 1.136f;

            if (isLow)
            {
                height = 1.11f;
                eyeLine = .768f;
            }

            Sight.Eye.position = Mila.Position + offset * 1.686f + Vector3.up * height;
            Sight.Eye.LookAt(Mila.Position + Vector3.up * eyeLine + Vector3.forward * .124f);
        }
    }
}
