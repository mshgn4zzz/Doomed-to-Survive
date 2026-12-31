using System.Collections;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class TacticsTests : LiveRun
    {
        [UnityTest]
        public IEnumerator SeeTheGuardFromBothSidesWithoutTurningHerTowardThePlayer()
        {
            Orders.Direct(Order.Hold);
            yield return AwaitCondition(() => Session.Activity == Plan.Guard, 2, "Guard order was not applied");
            Vector3 post = Mila.Position;
            Vector3 front = Vector3.ProjectOnPlane(Motor.Position - post, Vector3.up).normalized;
            yield return AwaitCondition(() => Mila.Actor.Ink.Current == "Ready", .21f, "Ready");
            Drawing.CheckPose("Ready");
            Assert.IsTrue(Mila.Poses.IsRaised);
            Vector3 postDirection = Mila.Poses.Weapon.Frame.forward;
            Devices.Keys(Key.LeftAlt);
            for (int i = 1; i <= 8; i++)
            {
                Motor.Warp(post + Quaternion.AngleAxis(i * 45f, Vector3.up) * front * 1.94f);
                yield return null;
                yield return null;
                LookAt(Mila.GetChest());
                string expected = Mila.Actor.Ink.Views.Pistol[Mathf.Min(i, 8 - i)];
                yield return AwaitCondition(() => Mila.Actor.Ink.Current == expected, .21f, expected);
                Drawing.CheckPose(expected);
                Drawing.CheckBody();
                Assert.AreEqual(i > 4 && i < 8, Mila.Actor.Ink.Surface.flipX);
                Assert.IsTrue(Mila.Poses.IsRaised);
                Assert.Less(Vector3.Angle(postDirection, Mila.Poses.Weapon.Frame.forward), 6.31f);
                Assert.Less(Vector3.Distance(post, Mila.Position), .04f);
                if (i <= 6)
                {
                    Frame.Capture("Mila-Guard-" + i);
                }
            }
            Devices.Keys();
        }

        [UnityTest]
        public IEnumerator StayLowAndSilentUntilThePlayerBreaksCover()
        {
            Orders.Direct(Order.Follow);
            Orders.ToggleFire();
            Devices.Keys(Key.LeftCtrl);
            yield return AwaitCondition(() => Mila.IsCrouching && Orders.IsTogether(), 4, "Not sneaking");
            Assert.IsTrue(Motor.IsDucked);
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(new Vector3(0, .05f, 4.93f));
            yield return new WaitForSeconds(.51f);
            Assert.AreEqual(Plan.Follow, Session.Activity);
            Assert.IsTrue(Mila.IsCrouching);
            Assert.AreEqual(8, Session.Ammunition);
            Assert.AreEqual(Tactic.CheckNoise, porter.Mind.State);
            Assert.IsTrue(porter.IsSeen);
            Frame.Capture("stealth");
            Devices.Keys();
            yield return new WaitForSeconds(.39f);
            Assert.AreEqual(Tactic.Chase, porter.Mind.State);
            Assert.AreEqual(8, Session.Ammunition);
        }

        [UnityTest]
        public IEnumerator RefuseToShootThroughThePlayerThenFindAnOpenLane()
        {
            Mila.Actor.Warp(new Vector3(0, .05f, -11.26f));
            Orders.Direct(Order.Hold);
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(new Vector3(0, .05f, 4.12f));
            yield return new WaitForSeconds(1.17f);
            Assert.AreEqual(Plan.Engage, Session.Activity);
            Assert.AreEqual(8, Session.Ammunition);
            Assert.AreEqual(porter.Mind.Maximum, porter.Mind.Health);
            Vector3 post = Mila.Position;
            Orders.Direct(Order.Explore);
            yield return AwaitCondition(() => Session.Ammunition < 8, 6, "Companion did not sidestep to fire");
            Assert.Greater(Vector3.Distance(Mila.Position, post), .84f);
            Assert.Less(porter.Mind.Health, porter.Mind.Maximum);
            Assert.AreEqual(100, Session.Player.Body.Health);
        }

        [UnityTest]
        public IEnumerator ReloadFromMilaInventoryThenCrouchToEngageTheAnnouncer()
        {
            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue(Session.TryCompanionShot());
            }

            Assert.AreEqual(0, Session.Ammunition);
            int reserve = Session.Mila.Pack.Count(Item.PistolRounds);
            Orders.Direct(Order.Hold);
            Threat announcer = Enemies.Spawn(Breed.Announcer);
            announcer.Actor.Warp(new Vector3(-1.35f, .05f, 4.64f));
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
            Assert.Less(announcer.Mind.Health, announcer.Mind.Maximum);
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
            Threat announcer = Enemies.Spawn(Breed.Announcer);
            announcer.Actor.Warp(new Vector3(-1.09f, .04f, -5.04f));
            yield return AwaitCondition(() => Session.Activity == Plan.FetchRounds, 4, "No resupply");
            Assert.AreEqual(0, Session.Ammunition);
            yield return AwaitCondition(() => pack.Count(Item.PistolRounds) > 0, 7, "Did not take the rounds");
            int count = pack.Count(Item.PistolRounds);
            yield return AwaitCondition(() => Session.Ammunition > 0, 6, "No reload");
            Assert.AreEqual(count - 8, pack.Count(Item.PistolRounds));
            yield return AwaitCondition(() => Session.Ammunition < 8, 8, "Did not resume firing");
        }

        [UnityTest]
        public IEnumerator GrabRifleRoundsWhenTheSidearmAndTheCarbineAreBothDry()
        {
            while (Session.Ammunition > 0)
            {
                Assert.IsTrue(Session.TryCompanionShot());
            }

            Assert.IsTrue(Session.PartnerArms.TryTakeCarbine());
            int capacity = Session.Ammunition;

            while (Session.Ammunition > 0)
            {
                Assert.IsTrue(Session.TryCompanionShot());
            }

            Bag pack = Session.Mila.Pack;
            pack.TryRemove(Item.PistolRounds, pack.Count(Item.PistolRounds));
            pack.TryRemove(Item.RifleRounds, pack.Count(Item.RifleRounds));
            SupplyPoint cache = null;

            foreach (SupplyPoint stock in Scope.Resolve<LootYard>().Points)
            {
                if (stock.IsShared && stock.Item == Item.PistolRounds)
                {
                    Assert.IsTrue(stock.TryTake(Session.Player));
                }

                if (stock.IsShared && stock.Item == Item.RifleRounds)
                {
                    cache = stock;
                }
            }

            Assert.IsNotNull(cache);
            cache.Target.transform.position = new Vector3(-2.2f, .003f, 6.96f);
            Mila.Actor.Warp(new Vector3(-1.39f, .05f, 4.93f));
            Orders.Direct(Order.Explore);
            Threat threat = Enemies.Spawn(Breed.Announcer);
            threat.Actor.Warp(new Vector3(-1.09f, .04f, -5.04f));
            yield return AwaitCondition(() => Session.Activity == Plan.FetchRounds, 4, "No resupply");
            yield return AwaitCondition(() => cache.IsShowing == false, 5, "Mila ignored rifle ammunition");
            yield return AwaitCondition(() => Session.Ammunition > 0, 7, "Carbine not loaded");
            Assert.IsTrue(Session.PartnerArms.IsCarbineEquipped());
            Assert.AreEqual(Mathf.Min(capacity, cache.Amount), Session.Ammunition);
            Assert.AreEqual(cache.Amount, Session.Ammunition + pack.Count(Item.RifleRounds));
            int magazine = Session.Ammunition;
            yield return AwaitCondition(() => Session.Ammunition < magazine, 6, "Mila did not fire again");
        }

        [UnityTest]
        public IEnumerator SeekCoverWhenTargetedAndShoveOnApproach()
        {
            Mila.Actor.Warp(new Vector3(-2.87f, .05f, .36f));
            Orders.Direct(Order.Explore);
            Threat announcer = Enemies.Spawn(Breed.Announcer);
            announcer.Actor.Warp(new Vector3(-2.78f, .05f, 6.42f));
            Mila.TryDamage(4, 0, 0, 0);
            yield return AwaitCondition(() => Session.Activity == Plan.SeekCover, 3, "No cover selection");
            yield return new WaitForSeconds(.46f);
            Frame.Capture("mila-cover");
            Enemies.Clear();
            Threat porter = Enemies.Spawn(Breed.Porter);
            Vector3 spawn = Mila.Position + Vector3.back * 1.56f;
            porter.Actor.Warp(spawn);
            yield return AwaitCondition(() => porter.Mind.State == Tactic.Stagger, 3, "No defensive shove");
            Assert.Greater(Mila.Actor.Body.height, .6f);
            Assert.Less(Session.Mila.Body.Stamina, 81);
            Assert.Less(porter.Mind.Health, porter.Mind.Maximum);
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
        public IEnumerator AnticipateTheRushAndLeaveItsPathBeforeThePorterMoves()
        {
            Orders.Direct(Order.Explore);
            Orders.ToggleFire();
            Mila.Actor.Warp(new Vector3(0, .05f, -4.18f));
            Threat porter = Enemies.Spawn(Breed.Porter);
            porter.Actor.Warp(new Vector3(0, .05f, 1.74f));
            yield return new WaitForSeconds(.16f);
            Assert.IsTrue(porter.IsLockedOnMila);
            Assert.IsTrue(porter.Lane.IsInPath(Mila.Position));
            yield return new WaitForSeconds(.66f);
            Assert.IsFalse(porter.Lane.IsInPath(Mila.Position));
            Assert.Less(Session.Mila.Body.Stamina, 93);
            LookAt(Mila.GetChest());
            Frame.Capture("mila-sidestep");

            for (int i = 0; i < 51; i++)
            {
                yield return null;
                if (porter.Lane != null)
                {
                    Assert.IsFalse(porter.Lane.IsInPath(Mila.Position), "Crossed back on frame " + i);
                }
            }


            Assert.AreEqual(100, Session.Mila.Body.Health);
        }

        [UnityTest]
        public IEnumerator JumpOverTheWaveWithoutAbandoningThePost()
        {
            Mila.Actor.Warp(new Vector3(-1.04f, .05f, -5.46f));
            Orders.Direct(Order.Hold);
            Orders.ToggleFire();
            Threat announcer = Enemies.Spawn(Breed.Announcer);
            announcer.Actor.Warp(new Vector3(.02f, .05f, 1.26f));
            LookAt(Mila.GetChest());
            yield return AwaitCondition(() => Mila.IsJumping, 3, "Companion did not react to wave");
            yield return new WaitForSeconds(.27f);
            Assert.Greater(Mila.GetFeet().y, PulseFront.Height);
            Assert.AreEqual("Tuck", Mila.Actor.Ink.Current);
            Frame.Capture("mila-jump");
            yield return new WaitForSeconds(.62f);
            Assert.IsFalse(Mila.IsJumping);
            Assert.AreEqual(100, Session.Mila.Body.Health);
            Assert.Less(Session.Player.Body.Health, 100);
            Assert.Less(Vector3.Distance(Mila.Position, Orders.Post), .25f);
        }

        [UnityTest]
        public IEnumerator ResetRepeatedSpawnsAndClearAllWaves()
        {
            PrepareArena();

            for (int i = 0; i < 8; i++)
            {
                yield return Tap(Key.F7);
            }

            Assert.AreEqual(12, Enemies.Alive);
            yield return new WaitForSeconds(1.42f);
            Assert.Greater(Enemies.Waves.Count, 0);
            yield return Tap(Key.F8);
            Assert.AreEqual(0, Enemies.Waves.Count);
            Assert.AreEqual(0, Enemies.Threats.Count);
            Assert.IsTrue(Enemies.IsSafe());
            yield return new WaitForSeconds(1.54f);
            Assert.AreEqual(100, Session.Player.Body.Health);
            Assert.AreEqual(0, Session.Player.Body.Stun);
            Assert.AreEqual(0, Session.Player.Body.Poison);
        }
    }
}
