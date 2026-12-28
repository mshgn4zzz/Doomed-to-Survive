using System.Collections;
using Landing.Behaviour;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class ResidentTests : LiveRun
    {
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        [UnityTest]
        public IEnumerator MoveThePaintedTargetAndItsShadowTogetherDuringAStaggerAndFall()
        {
            PrepareArena();
            yield return null;
            yield return CheckReaction(Breed.Porter);
            Enemies.Clear();
            yield return CheckReaction(Breed.Announcer);
        }

        [UnityTest]
        public IEnumerator GiveEveryEnemyDrawingASurfaceAndItsOwnLitSilhouette()
        {
            PrepareArena();
            var art = Scope.Resolve<ArtLibrary>();
            var bank = art.GetShadows(false);
            Assert.AreNotSame(art.Shadows, bank);
            Assert.AreEqual(24, art.GetRelief(false).FormCount);
            string[] porterFrames =
            {
                "Porter", "Brace", "Ram", "MarchA", "MarchB", "MarchC", "Reel", "RushA", "RushB", "RushC",
                "Wind", "Swing", "Drag", "Knees", "Fallen"
            };

            string[] screamFrames =
            {
                "Announcer", "Tune", "Shout", "DriftA", "DriftB", "DriftC", "Stunned", "Fold", "Lost"
            };

            CheckVolumes(Breed.Porter, porterFrames, bank);
            Enemies.Clear();
            CheckVolumes(Breed.Announcer, screamFrames, bank);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FollowTheThroatLightAsTheAnnouncerDrawsBreathAndReleasesAShockwave()
        {
            PrepareArena();
            var foe = Enemies.Spawn(Breed.Announcer);
            foe.Actor.Warp(Motor.Position + Vector3.forward * 5.29f);
            yield return AwaitCondition(foe.Mind.IsCalling, 1, "The announcer never inhaled");
            LookAt(foe.GetWeakPoint());
            float first = 0;
            float peak = 0;
            float sway = 0;

            for (int i = 0; i < 80; i++)
            {
                yield return null;
                foe.Actor.Ink.Surface.GetPropertyBlock(_properties);
                Vector4 light = _properties.GetVector("_Wound");
                Vector4 bend = _properties.GetVector("_MilaPulse");
                sway = Mathf.Max(sway, Mathf.Abs(bend.x));
                peak = Mathf.Max(peak, light.w);
                Assert.Less(Vector3.Distance(foe.GetWeakPoint(), (Vector3)light), .002f);
                if (i == 0)
                {
                    first = light.w;
                    Frame.Capture("inhale-start");
                }

                if (i == 52)
                {
                    Frame.Capture("inhale-end");
                }

                if (i == 72)
                {
                    Frame.Capture("inhale-pulse");
                }
            }

            Assert.Greater(peak, first * 2.45f);
            Assert.Greater(sway, .0167f);
            Assert.Greater(Enemies.Waves.Count, 0);
        }

        [Test]
        public void InvertTheMotionNearElbowsAndAtTheNeck()
        {
            foreach (float polarity in new[] { -1f, 1f })
            {
                var pulse = new Vector4(.074f, -.049f, .039f, -.047f);
                var bend = new InkBend(pulse * polarity);
                for (int i = 0; i <= 100; i++)
                {
                    var local = new Vector2(.31f, i * .01f);
                    Vector2 moved = local + bend.GetOffset(local.y);
                    Vector2 mapped = bend.GetDrawingPoint(moved);
                    Assert.Less((mapped - local).magnitude, .00056f, local.ToString());
                }
            }
        }

        private IEnumerator CheckReaction(Breed breed)
        {
            var enemy = Enemies.Spawn(breed);
            enemy.Actor.Warp(Motor.Position + Vector3.forward * 3.91f);
            yield return null;
            yield return null;
            LookAt(enemy.GetWeakPoint() - Vector3.up * .39f);
            Frame.Capture("ready-" + breed);
            var actor = enemy.Actor.Ink;
            Vector3 point = enemy.GetWeakPoint();
            Vector3 direction = (point - Sight.Eye.position).normalized;
            Assert.IsTrue(Enemies.Damage(enemy, 22, point, direction, 4.12f, true));
            Vector4 maximum = default;
            var volume = actor.Pivot.GetComponentInChildren<MeshRenderer>();
            Assert.IsNotNull(volume);
            int i = 0;
            for (; i < 23; i++)
            {
                yield return null;
                actor.Surface.GetPropertyBlock(_properties);
                Vector4 pulse = _properties.GetVector("_MilaPulse");
                volume.GetPropertyBlock(_properties);
                Assert.AreEqual(pulse, _properties.GetVector("_MilaPulse"));
                if (pulse.sqrMagnitude > maximum.sqrMagnitude)
                {
                    maximum = pulse;
                }

                Vector3 target = enemy.GetWeakPoint();
                var ray = new Ray(Sight.Eye.position, target - Sight.Eye.position);
                Assert.IsTrue(actor.TryIntersect(ray, 18, out Vector3 hit), actor.Current);
                Assert.Less((hit - target).magnitude, .004f);
                Assert.IsTrue(enemy.IsCritical(hit));

                if (i == 4 || i == 19)
                {
                    Frame.Capture($"stagger-{breed}-{i}");
                }
            }

            Assert.Greater(maximum.magnitude, .027f);
            Assert.IsTrue(Enemies.Damage(enemy, 400, enemy.GetWeakPoint(), direction, 0, true));
            int[] drops = { 3, 11, 24, 45, 59 };
            for (i = 0; i < 60; i++)
            {
                yield return null;
                if (System.Array.IndexOf(drops, i) >= 0)
                {
                    Frame.Capture($"fall-{breed}-{i}");
                }
            }

            actor.Surface.GetPropertyBlock(_properties);
            Assert.AreEqual(Vector4.zero, _properties.GetVector("_MilaPulse"));
        }

        private void CheckVolumes(Breed breed, string[] frames, ShadowBank bank)
        {
            var enemy = Enemies.Spawn(breed);
            enemy.Actor.Warp(Motor.Position + Vector3.forward * 3.15f);
            var actor = enemy.Actor.Ink;
            var volume = actor.Pivot.GetComponentInChildren<MeshFilter>();
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";

            foreach (string pose in frames)
            {
                actor.Show(pose);
                Assert.AreSame(bank.Get(pose), volume.sharedMesh);
                Assert.AreEqual(ShadowCastingMode.Off, actor.Surface.shadowCastingMode);
                Assert.AreEqual(ShadowCastingMode.ShadowsOnly, volume.GetComponent<MeshRenderer>().shadowCastingMode);
                actor.Surface.GetPropertyBlock(_properties);
                Assert.AreEqual(5, _properties.GetVector("_MilaBody").w);
                var map = (RenderTexture)_properties.GetTexture("_Relief");
                Assert.IsTrue(map.IsCreated(), pose);
                Assert.Greater(map.width, 118);
                Assert.Greater(map.height, 166);
                if (isSeries)
                {
                    LookAt(enemy.Position + Vector3.up * 1.07f);
                    Frame.Capture("body-" + pose);
                }
            }
        }
    }
}
