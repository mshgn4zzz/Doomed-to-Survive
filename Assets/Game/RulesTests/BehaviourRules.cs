using Landing.Behaviour;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class BehaviourRules
    {
        [Test]
        public void ReviveBeforeEngagingOrCollecting()
        {
            var mind = new CompanionMind();
            var scene = new Situation { IsLootNear = true, IsPartnerDown = true, IsThreatVisible = true };
            Assert.AreEqual(Plan.Revive, mind.Choose(scene));
            scene.IsDown = true;
            Assert.AreEqual(Plan.Down, mind.Choose(scene));
        }

        [Test]
        public void PrioritizeCoverRetreatAndReloadWhenNeeded()
        {
            var mind = new CompanionMind();
            var scene = new Situation
            {
                IsThreatVisible = true,
                IsUnderFire = true,
                IsCoverAvailable = true,
                EnemyDistance = 11
            };

            Assert.AreEqual(Plan.SeekCover, mind.Choose(scene));
            scene.EnemyDistance = 2;
            Assert.AreEqual(Plan.Withdraw, mind.Choose(scene));
            scene.IsOutOfRounds = true;
            scene.IsReserveAvailable = true;
            Assert.AreEqual(Plan.Reload, mind.Choose(scene));
            scene.IsOutOfRounds = false;
            scene.Order = Order.Hold;
            Assert.AreEqual(Plan.Engage, mind.Choose(scene));
        }

        [Test]
        public void CollectAmmunitionOnlyOnSafeApproachesAndRespectHold()
        {
            var mind = new CompanionMind();
            var scene = new Situation
            {
                IsThreatVisible = true,
                IsCacheSafe = true,
                IsOutOfRounds = true,
                EnemyDistance = 11
            };

            Assert.AreEqual(Plan.FetchRounds, mind.Choose(scene));
            scene.Order = Order.Hold;
            Assert.AreEqual(Plan.Engage, mind.Choose(scene));
            scene.Order = Order.Explore;
            scene.IsCacheSafe = false;
            Assert.AreEqual(Plan.Engage, mind.Choose(scene));
            scene.IsCacheSafe = true;
            scene.EnemyDistance = 2;
            Assert.AreEqual(Plan.Withdraw, mind.Choose(scene));
            scene.IsThreatVisible = false;
            scene.IsReserveAvailable = true;
            Assert.AreEqual(Plan.Reload, mind.Choose(scene));
        }

        [Test]
        public void OnlyFollowOnRequest()
        {
            var mind = new CompanionMind();
            var scene = new Situation { PartnerDistance = 12 };
            Assert.AreEqual(Plan.Explore, mind.Choose(scene));
            scene.IsLootNear = true;
            Assert.AreEqual(Plan.Collect, mind.Choose(scene));
            scene.Order = Order.Hold;
            Assert.AreEqual(Plan.Guard, mind.Choose(scene));
            scene.Order = Order.Follow;
            Assert.AreEqual(Plan.Follow, mind.Choose(scene));
            scene.IsPartnerHurt = true;
            scene.IsAidAvailable = true;
            Assert.AreEqual(Plan.GiveAid, mind.Choose(scene));
            scene.IsSelfCareNeeded = true;
            Assert.AreEqual(Plan.Recover, mind.Choose(scene));
        }

        [Test]
        public void InterruptTelegraphedSwingWithStrongImpact()
        {
            var zina = new Predator(Breed.Butcher);
            zina.Advance(.1f, true, 1.9f);
            Assert.AreEqual(AttackKind.Cleaver, zina.Pending);
            Assert.AreEqual(AttackKind.None, zina.Advance(.6f, true, 1.9f));
            zina.Damage(12, false, 9.2f);
            Assert.AreEqual(AttackKind.None, zina.Pending);
            Assert.AreEqual(Tactic.Stagger, zina.State);
            Assert.AreEqual(AttackKind.None, zina.Advance(.21f, true, 1));
            Assert.AreEqual(Tactic.Stagger, zina.State);
        }

        [Test]
        public void GrantLongerRecoveryForMissedCleaver()
        {
            var zina = new Predator(Breed.Butcher);
            zina.Advance(.1f, true, 1);
            Assert.AreEqual(AttackKind.Cleaver, zina.Advance(.81f, false, 4));
            zina.Advance(1, true, 1);
            Assert.AreEqual(Tactic.Recover, zina.State);
            zina.Advance(.72f, true, 1);
            Assert.AreEqual(Tactic.Windup, zina.State);
        }

        [Test]
        public void AlternateWebAndBulletsAndExposeWeakSpotDuringWindup()
        {
            var spider = new Predator(Breed.Weaver);
            spider.Advance(.01f, true, 12);
            Assert.AreEqual(AttackKind.Web, spider.Pending);
            float health = spider.Health;
            spider.Damage(9, true, 0);
            Assert.AreEqual(9 * 3.35f, health - spider.Health, .01f);
            Assert.AreEqual(AttackKind.Web, spider.Advance(1, true, 12));
            spider.Advance(.96f, true, 12);
            Assert.AreEqual(AttackKind.Sidearm, spider.Pending);
            Assert.AreEqual(AttackKind.Sidearm, spider.Advance(.68f, true, 12));
            spider.Damage(150, false, 0);
            Assert.IsTrue(spider.IsDead);
            Assert.IsFalse(spider.Damage(5, true, 0));
            Assert.AreEqual(AttackKind.None, spider.Advance(1, true, 2));
        }

        [Test]
        public void InvestigateNoiseThenLoseContact()
        {
            var creature = new Predator(Breed.Butcher);
            creature.Hear(9, 5);
            creature.Advance(.1f, false, 9);
            Assert.AreEqual(Tactic.Roam, creature.State);
            creature.Hear(9, 15);
            creature.Advance(.1f, false, 9);
            Assert.AreEqual(Tactic.CheckNoise, creature.State);
            creature.Advance(6, false, 9);
            Assert.AreEqual(Tactic.Roam, creature.State);
        }
    }
}
