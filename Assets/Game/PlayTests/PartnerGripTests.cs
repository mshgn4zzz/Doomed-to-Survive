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
        public IEnumerator KeepTheBarrelFixedOnTheTargetWithDrawnArmsFromEveryBearing()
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
            Assert.IsTrue(Mila.Poses.IsRaised);
            Transform anchor = Mila.Poses.Weapon.Frame;
            Mila.Show("Idle", target);
            Assert.IsFalse(Mila.Poses.IsRaised);
            Assert.IsFalse(anchor.gameObject.activeInHierarchy);
            Assert.IsNull(Mila.Poses.Weapon);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FireAndReloadBothGunsWithoutSpawningAnArmOrAnExtraWeapon()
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
        public IEnumerator LetTheEnemyEscapeBeforeThePushLandsAndBreakTheNextPushWithAStun()
        {
            var director = Scope.Resolve<MilaDirector>();
            Mila.Actor.Warp(new Vector3(0, .05f, -5));
            Motor.Warp(new Vector3(3.43f, .05f, -5.14f));
            Orders.Direct(Order.Hold);
            Orders.ToggleFire();
            Threat target = Enemies.Spawn(Breed.Porter);
            target.Actor.Warp(Mila.Position + Vector3.forward * 1.323f);
            yield return AwaitCondition(() => director.IsPushing, 2, "No defence on the post");
            Assert.AreEqual(target.Mind.Maximum, target.Mind.Health);
            Assert.AreEqual(76, Session.Mila.Body.Stamina, .04f);
            Assert.IsTrue(Mila.Poses.IsRaised);
            target.Actor.Warp(Mila.Position + Vector3.forward * 6.05f);
            yield return new WaitForSeconds(.19f);
            Assert.IsTrue(director.IsPushing);
            Assert.AreEqual(target.Mind.Maximum, target.Mind.Health);
            Enemies.Clear();
            yield return new WaitForSeconds(3.34f);
            Assert.IsFalse(director.IsPushing);
            target = Enemies.Spawn(Breed.Porter);
            target.Actor.Warp(Mila.Position + Vector3.forward * 1.407f);
            yield return AwaitCondition(() => director.IsPushing, 2, "Second defence did not start");
            Assert.IsTrue(Mila.TryDamage(3, .46f, 0, 0));
            yield return new WaitForSeconds(.26f);
            Assert.IsFalse(director.IsPushing);
            Assert.AreEqual("Alarm", Mila.Actor.Ink.Current);
            Assert.AreEqual(target.Mind.Maximum, target.Mind.Health);
            Assert.AreEqual(8, Session.Ammunition);
            Assert.IsTrue(Session.IsHoldingFire);
        }

        [UnityTest]
        public IEnumerator CatchTheRushWithTheDrawnPushAndRecoverWithoutDroppingTheWeapon()
        {
            var director = Scope.Resolve<MilaDirector>();
            Mila.Actor.Warp(new Vector3(0, .05f, -5));
            Motor.Warp(new Vector3(2.27f, .05f, -4.31f));
            Orders.Direct(Order.Hold);
            yield return null;
            LookAt(Mila.Position + Vector3.up * 1.155f + Vector3.forward * .466f);
            Threat target = Enemies.Spawn(Breed.Porter);
            target.Actor.Warp(Mila.Position + Vector3.forward * 1.427f);
            yield return AwaitCondition(() => director.IsPushing, 1, "Did not brace against the incoming porter");
            Assert.Less(director.PushPhase, .187f);
            Assert.IsFalse(Mila.Actor.Ink.Current.StartsWith("Brace", System.StringComparison.Ordinal));
            Assert.AreEqual(target.Mind.Maximum, target.Mind.Health);
            Assert.AreEqual(8, Session.Ammunition);
            Frame.Capture("mila-brace");
            yield return AwaitCondition(() => target.Mind.State == Tactic.Stagger, .4f, "No contact");
            Assert.That(director.PushPhase, Is.InRange(.38f, .451f));
            StringAssert.StartsWith("Brace", Mila.Actor.Ink.Current);
            Assert.AreEqual(Mila.Poses.Weapon.IsCarbine, Mila.Actor.Ink.Current.Contains("Rifle"));
            Drawing.CheckPose(Mila.Actor.Ink.Current);
            Drawing.CheckBody();
            Frame.Capture("mila-defend");
            float health = target.Mind.Health;
            Assert.Less(health, target.Mind.Maximum);
            yield return new WaitForSeconds(.265f);
            Assert.AreEqual(health, target.Mind.Health);
            Assert.AreEqual(8, Session.Ammunition);
            Assert.IsFalse(director.IsPushing);
            Enemies.Clear();
            for (int weapon = 0; weapon < 2; weapon++)
            {
                for (int i = 0; i <= 30; i++)
                {
                    Mila.Poses.Defend(Mila.Position + Vector3.forward, weapon == 1, i / 30f);
                    Assert.AreEqual(MilaMotion.Push, Mila.Poses.Motion);
                    bool isBracing = Mila.Actor.Ink.Current.StartsWith("Brace", System.StringComparison.Ordinal);
                    Assert.AreEqual(i >= 6 && i <= 21, isBracing);
                    Assert.AreEqual(weapon == 1, Mila.Actor.Ink.Current.Contains("Rifle"));
                    Assert.AreEqual(weapon == 1, Mila.Poses.Weapon.IsCarbine);
                    Drawing.CheckBody();
                    if (i % 3 == 0 && System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1")
                    {
                        Frame.Capture("push-" + weapon + "-" + i.ToString("00"));
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator HoldFireAcrossThePlayerAndRiseWhenTheFrontOfACrateBlocksKneelingShots()
        {
            Mila.Actor.Warp(new Vector3(0, .05f, -5.34f));
            Motor.Warp(new Vector3(0, .05f, -4.507f));
            Orders.Direct(Order.Hold);
            var barrier = new GameObject("Test • lip of cover");
            try
            {
                var collider = barrier.AddComponent<BoxCollider>();
                collider.size = new Vector3(1.76f, .941f, .116f);
                barrier.transform.position = Mila.Position + new Vector3(0, .467f, 1.343f);
                Threat target = Enemies.Spawn(Breed.Announcer);
                target.Actor.Warp(Mila.Position + Vector3.forward * 10.221f);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.767f);
                Assert.IsTrue(Mila.Poses.IsRaised);
                Assert.AreEqual(8, Session.Ammunition);
                Assert.AreEqual(target.Mind.Maximum, target.Mind.Health);
                Motor.Warp(new Vector3(2.15f, .05f, -5.97f));
                yield return null;
                LookAt(Mila.GetChest());
                yield return AwaitCondition(() => Session.Ammunition < 8, 2, "Did not rise from cover");
                Assert.IsFalse(Mila.IsCrouching);
                Assert.Greater(Mila.Poses.Weapon.GetBarrel().y - Mila.Position.y, 1.04f);
                collider.enabled = false;
                yield return null;
                Assert.IsTrue(Mila.IsCrouching);
            }
            finally
            {
                Object.Destroy(barrier);
            }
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
            yield return AwaitCondition(() => Mila.Poses.TimeAfterShot < .015f, 4, "No live shot");
            Assert.IsTrue(Mila.Poses.IsRaised);
            Assert.IsTrue(Mila.Poses.Weapon.IsCarbine);
            Assert.Less(porter.Mind.Health, porter.Mind.Maximum);
            ImpactPool effects = Scope.Resolve<ImpactPool>();
            Vector3 start = Mila.Poses.Weapon.Flash.position;
            Vector3 bore = Mila.Poses.Weapon.GetBarrel();
            Assert.IsTrue(effects.PartnerLight.IsLit);
            Assert.AreEqual(start, effects.PartnerLight.Position);
            effects.PlayerLight.Show(Sight.Eye.position);
            Assert.AreEqual(start, effects.PartnerLight.Position);
            Assert.IsTrue(effects.PlayerLight.IsLit);
            Frame.Capture("mila-live-flash");
            yield return null;
            yield return null;
            Vector3 kick = Mila.Poses.Weapon.GetBarrel();
            Assert.AreEqual(Mila.Poses.Weapon.Flash.position, effects.PartnerLight.Position);
            Assert.Greater(kick.y - bore.y, .015f);
            Assert.Less(kick.z, bore.z);
            Assert.Less(Vector3.Distance(start, effects.PartnerLight.Position), .005f, "Flash left the drawn barrel");
            Frame.Capture("mila-live-recoil");
            yield return new WaitForSeconds(.073f);
            Assert.Less(Vector3.Distance(bore, Mila.Poses.Weapon.GetBarrel()), .09f);
            Mila.TryDamage(200, 0, 0, 0);
            yield return null;
            yield return null;
            Assert.IsFalse(Mila.Poses.IsRaised);
        }

        [UnityTest]
        public IEnumerator ReloadInCoverWithoutSwitchingToAScaledStandingPose()
        {
            Mila.Actor.Warp(new Vector3(0, .05f, -5));
            Orders.Direct(Order.Hold);
            yield return null;
            Vector3 target = Mila.Position + new Vector3(0, 1.17f, 4.93f);
            PlaceEye(-90, true);

            for (int weapon = 0; weapon < 2; weapon++)
            {
                if (weapon == 1)
                {
                    Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
                }

                Mila.Aim(target, true, 1);
                PaperActor pose = Mila.Actor.Ink;
                string kneeling = pose.Current;
                float size = pose.Pivot.lossyScale.y;
                Sprite original = pose.Surface.sprite;
                Assert.IsTrue(kneeling.StartsWith("Kneel"));

                for (int frame = 0; frame <= 45; frame++)
                {
                    Mila.Reload(target, frame / 45f);
                    Assert.AreEqual(MilaMotion.Reload, Mila.Poses.Motion);
                    Assert.IsTrue(Mila.IsCrouching);
                    Assert.AreEqual(size, pose.Pivot.lossyScale.y, .001f);
                    Assert.AreSame(original, pose.Surface.sprite);
                    Assert.AreEqual(Vector3.zero, pose.Pivot.localPosition);
                    Drawing.CheckPose(kneeling);

                    if (frame == 18)
                    {
                        Drawing.CheckBody();
                        Frame.Capture("kneeling-reload-" + weapon);
                    }
                }

                Assert.AreEqual(0, pose.Stance.y);
            }
        }

        private void CheckAngles(string series, Vector3 target, bool isLow)
        {
            Vector3 barrel = default;
            const int Count = 8;

            for (int i = 0; i < Count; i++)
            {
                PlaceEye(i * (360f / Count), isLow);
                Mila.Aim(target, isLow, 1);
                MilaFirearm current = Mila.Poses.Weapon;
                Vector3 muzzle = current.GetBarrel();

                if (i == 0)
                {
                    barrel = muzzle;
                }

                Assert.That(Vector3.Distance(barrel, muzzle), Is.LessThan(.0001f));
                Assert.That(Vector3.Angle(current.Frame.forward, target - muzzle), Is.LessThan(.07f));
                Assert.AreEqual(i, Mila.Actor.Ink.Views.Index);
                Assert.AreEqual(MilaMotion.Aim, Mila.Poses.Motion);
                Assert.AreEqual(isLow, Mila.Actor.Ink.Current.StartsWith("Kneel"));
                Assert.AreEqual(current.IsCarbine, Mila.Actor.Ink.Current.Contains("Rifle"));
                Assert.AreEqual(0, current.Frame.GetComponentsInChildren<MeshRenderer>(true).Length);
                Drawing.CheckBody();
                if (_isSeries || i == 2 || i == Count - 2)
                {
                    Frame.Capture($"carry-{series}-{i:D2}");
                }
            }
        }

        private void CheckMotion(string series, Vector3 target)
        {
            PlaceEye(-59, false);
            Mila.Aim(target, false, 1);
            MilaPoses grip = Mila.Poses;
            string reload = "Reload";
            if (grip.Weapon.IsCarbine)
            {
                reload = "ReloadRifle";
            }

            Vector3 before = grip.Weapon.GetBarrel();
            grip.Fire();
            float kick = 0;

            for (int i = 0; i < 21; i++)
            {
                grip.Advance(.015f);
                Mila.Aim(target, false, 1);
                kick = Mathf.Max(kick, grip.Weapon.GetBarrel().y - before.y);
                Assert.AreEqual(MilaMotion.Aim, grip.Motion);
                Drawing.CheckBody();
            }

            Assert.Greater(kick, .015f);
            Assert.Less(Vector3.Distance(before, grip.Weapon.GetBarrel()), .02f);

            for (int i = 0; i <= 50; i++)
            {
                float phase = i * .02f;
                Mila.Reload(target, phase);
                Assert.AreEqual(MilaMotion.Reload, grip.Motion);
                Drawing.CheckBody();
                Assert.AreEqual(i >= 9 && i <= 38, Mila.Actor.Ink.Current == reload);

                if (i == 19 || _isSeries && i % 3 == 0)
                {
                    Frame.Capture($"exchange-{series}-{i:D2}");
                }

            }

            Mila.Aim(target, false, 1);
            Assert.AreEqual(MilaMotion.Aim, grip.Motion);
            Assert.AreNotEqual(reload, Mila.Actor.Ink.Current);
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
