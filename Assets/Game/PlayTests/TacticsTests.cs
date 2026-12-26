using System.Collections;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public class TacticsTests : LiveRun
    {
        [UnityTest]
        public IEnumerator StayLowAndSilentUntilThePlayerBreaksCover()
        {
            Orders.Direct(Order.Follow);
            Orders.ToggleFire();
            Devices.Keys(Key.LeftCtrl);
            yield return AwaitCondition(() => Mila.IsCrouching && Orders.IsTogether(), 4, "Not sneaking");
            Assert.IsTrue(Motor.IsDucked);
            Threat butcher = Enemies.Spawn(Breed.Butcher);
            butcher.Actor.Warp(new Vector3(0, .05f, 4.93f));
            yield return new WaitForSeconds(.51f);
            Assert.AreEqual(Plan.Follow, Session.Activity);
            Assert.IsTrue(Mila.IsCrouching);
            Assert.AreEqual(8, Session.Ammunition);
            Assert.AreEqual(Tactic.CheckNoise, butcher.Mind.State);
            Assert.IsTrue(butcher.IsSeen);
            Frame.Capture("stealth");
            Devices.Keys();
            yield return new WaitForSeconds(.39f);
            Assert.AreEqual(Tactic.Chase, butcher.Mind.State);
            Assert.AreEqual(8, Session.Ammunition);
        }

        [UnityTest]
        public IEnumerator RefuseToShootThroughThePlayerThenFindAnOpenLane()
        {
            Mila.Actor.Warp(new Vector3(0, .05f, -11.26f));
            Orders.Direct(Order.Hold);
            Threat butcher = Enemies.Spawn(Breed.Butcher);
            butcher.Actor.Warp(new Vector3(0, .05f, 4.12f));
            yield return new WaitForSeconds(1.17f);
            Assert.AreEqual(Plan.Engage, Session.Activity);
            Assert.AreEqual(8, Session.Ammunition);
            Assert.AreEqual(butcher.Mind.Maximum, butcher.Mind.Health);
            Vector3 post = Mila.Position;
            Orders.Direct(Order.Explore);
            yield return AwaitCondition(() => Session.Ammunition < 8, 6, "Companion did not sidestep to fire");
            Assert.Greater(Vector3.Distance(Mila.Position, post), .84f);
            Assert.Less(butcher.Mind.Health, butcher.Mind.Maximum);
            Assert.AreEqual(100, Session.Player.Body.Health);
        }

        [UnityTest]
        public IEnumerator ReloadFromMilaInventoryThenCrouchToEngageTheWeaver()
        {
            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue(Session.TryCompanionShot());
            }

            Assert.AreEqual(0, Session.Ammunition);
            int reserve = Session.Mila.Pack.Count(Item.PistolRounds);
            Orders.Direct(Order.Hold);
            Threat spider = Enemies.Spawn(Breed.Weaver);
            spider.Actor.Warp(new Vector3(-1.35f, .05f, 4.64f));
            yield return AwaitCondition(() => Session.Activity == Plan.Reload, 4, "No reload");
            LookAt(Mila.GetChest());
            Frame.Capture("mila-reload");
            yield return AwaitCondition(() => Session.Ammunition > 0, 7, "Reload stalled");
            Assert.AreEqual(reserve - 8, Session.Mila.Pack.Count(Item.PistolRounds));
            Assert.AreEqual(8, Session.Ammunition);
            yield return AwaitCondition(() => Mila.IsCrouching, 3, "Companion never took a knee");
            LookAt(Mila.GetChest());
            Frame.Capture("mila-kneel");
            yield return AwaitCondition(() => Session.Ammunition < 8, 5, "Companion did not fire");
            Assert.Less(spider.Mind.Health, spider.Mind.Maximum);
        }

        [UnityTest]
        public IEnumerator RecoverAmmunitionFromTheFloorAndResumeFiring()
        {
            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue(Session.TryCompanionShot());
            }

            var pack = Session.Mila.Pack;
            pack.TryRemove(Item.PistolRounds, pack.Count(Item.PistolRounds));
            Mila.Actor.Warp(new Vector3(-1.39f, .05f, 4.93f));
            Orders.Direct(Order.Explore);
            Threat weaver = Enemies.Spawn(Breed.Weaver);
            weaver.Actor.Warp(new Vector3(-1.09f, .04f, -5.04f));
            yield return AwaitCondition(() => Session.Activity == Plan.FetchRounds, 4, "No resupply");
            Assert.AreEqual(0, Session.Ammunition);
            yield return AwaitCondition(() => pack.Count(Item.PistolRounds) > 0, 7, "Did not take the rounds");
            int count = pack.Count(Item.PistolRounds);
            yield return AwaitCondition(() => Session.Ammunition > 0, 6, "No reload");
            Assert.AreEqual(count - 8, pack.Count(Item.PistolRounds));
            yield return AwaitCondition(() => Session.Ammunition < 8, 8, "Did not resume firing");
        }

        [UnityTest]
        public IEnumerator SeekCoverWhenTargetedAndShoveOnApproach()
        {
            Mila.Actor.Warp(new Vector3(-2.87f, .05f, .36f));
            Orders.Direct(Order.Explore);
            Threat spider = Enemies.Spawn(Breed.Weaver);
            spider.Actor.Warp(new Vector3(-2.78f, .05f, 6.42f));
            Mila.TryDamage(4, 0, 0, 0);
            yield return AwaitCondition(() => Session.Activity == Plan.SeekCover, 3, "No cover selection");
            yield return new WaitForSeconds(.46f);
            Frame.Capture("mila-cover");
            Enemies.Clear();
            Threat butcher = Enemies.Spawn(Breed.Butcher);
            Vector3 spawn = Mila.Position + Vector3.back * 1.56f;
            butcher.Actor.Warp(spawn);
            yield return AwaitCondition(() => butcher.Mind.State == Tactic.Stagger, 3, "No defensive shove");
            Assert.Greater(Mila.Actor.Body.height, .6f);
            Assert.Less(Session.Mila.Body.Stamina, 81);
            Assert.Less(butcher.Mind.Health, butcher.Mind.Maximum);
            LookAt(Mila.GetChest());
            Frame.Capture("mila-push");
        }

        [UnityTest]
        public IEnumerator IgnoreOrdersWhileDownAndRetainTheLastPost()
        {
            Orders.Direct(Order.Hold);
            int revision = Orders.Revision;
            Vector3 post = Orders.Post;
            yield return Tap(Key.F4);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            yield return Tap(Key.X);
            yield return Tap(Key.G);
            yield return Tap(Key.B);
            Assert.AreEqual(Order.Hold, Session.Order);
            Assert.AreEqual(post, Orders.Post);
            Assert.AreEqual(revision, Orders.Revision);
            Assert.IsFalse(Session.IsHoldingFire);
            Assert.IsFalse(Orders.IsHeading);
            Assert.AreEqual(Plan.Down, Session.Activity);
        }

        [UnityTest]
        public IEnumerator ResetRepeatedSpawnsAndClearEveryProjectile()
        {
            PrepareArena();

            for (int i = 0; i < 8; i++)
            {
                yield return Tap(Key.F7);
            }

            Assert.AreEqual(12, Enemies.Alive);
            yield return new WaitForSeconds(1.13f);
            yield return Tap(Key.F8);
            Assert.AreEqual(0, Enemies.Threats.Count);
            Assert.IsTrue(Enemies.IsSafe());
            yield return new WaitForSeconds(1.54f);
            Assert.AreEqual(100, Session.Player.Body.Health);
            Assert.AreEqual(0, Session.Player.Body.Snare);
            Assert.AreEqual(0, Session.Player.Body.Poison);
        }
    }
}
