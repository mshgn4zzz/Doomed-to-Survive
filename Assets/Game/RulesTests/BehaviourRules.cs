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
        public void InterruptChargeWithStrongImpact()
        {
            var porter = new Predator(Breed.Porter);
            porter.Advance(.1f, true, 1.9f);
            Assert.AreEqual(AttackKind.Ram, porter.Pending);
            Assert.AreEqual(AttackKind.None, porter.Advance(.6f, true, 1.9f));
            porter.Damage(12, false, 9.2f);
            Assert.AreEqual(AttackKind.None, porter.Pending);
            Assert.AreEqual(Tactic.Stagger, porter.State);
            Assert.AreEqual(AttackKind.None, porter.Advance(.21f, true, 1));
            Assert.AreEqual(Tactic.Stagger, porter.State);
        }

        [Test]
        public void LockRushAndLeaveThePorterExposedAfterCrashing()
        {
            var porter = new Predator(Breed.Porter);
            porter.Advance(.1f, true, 6);
            Assert.AreEqual(AttackKind.Ram, porter.Pending);
            porter.Damage(10, false, 0);
            Assert.AreEqual(2.9f, porter.Maximum - porter.Health, .001f);
            Assert.AreEqual(AttackKind.Ram, porter.Advance(.93f, false, 14));
            Assert.AreEqual(Tactic.Rush, porter.State);
            Assert.AreEqual(AttackKind.None, porter.Advance(.17f, true, 1));
            porter.FinishRush(true);
            Assert.AreEqual(Tactic.Stagger, porter.State);
            float health = porter.Health;
            porter.Damage(10, false, 0);
            Assert.AreEqual(14.2f, health - porter.Health, .001f);
            porter.Advance(1, true, 1);
            Assert.AreEqual(Tactic.Stagger, porter.State);
            porter.Advance(.72f, true, 1);
            Assert.AreEqual(Tactic.Windup, porter.State);
        }

        [Test]
        public void CancelThePulseOnlyOnAHeartHitOrAHeavyImpact()
        {
            var announcer = new Predator(Breed.Announcer);
            announcer.Advance(.01f, true, 12);
            Assert.AreEqual(AttackKind.Pulse, announcer.Pending);
            announcer.Damage(9, false, 0);
            Assert.AreEqual(AttackKind.Pulse, announcer.Pending);
            float health = announcer.Health;
            announcer.Damage(9, true, 0);
            Assert.AreEqual(9 * 3.35f, health - announcer.Health, .01f);
            Assert.AreEqual(AttackKind.None, announcer.Pending);
            Assert.AreEqual(AttackKind.None, announcer.Advance(1.2f, true, 12));
            Assert.AreEqual(Tactic.Stagger, announcer.State);
            announcer.Advance(.4f, true, 12);
            Assert.AreEqual(AttackKind.Pulse, announcer.Advance(1.18f, true, 12));
            Assert.AreEqual(Tactic.Recover, announcer.State);
            Assert.AreEqual(AttackKind.None, announcer.Advance(.9f, true, 12));
            announcer.Damage(150, false, 0);
            Assert.IsTrue(announcer.IsDead);
            Assert.IsFalse(announcer.Damage(5, true, 0));
            Assert.AreEqual(AttackKind.None, announcer.Advance(1, true, 2));
        }

        [Test]
        public void ResolveEachPulseOnlyOncePerListenerEvenIfTheyJumpOrHide()
        {
            var pulse = new PulseFront();
            pulse.Advance(.4f);
            Assert.IsFalse(pulse.TryPass(false, 5, 0, false));
            Assert.IsFalse(pulse.TryPass(true, 3.4f, .52f, false));
            pulse.Advance(.3f);
            Assert.IsFalse(pulse.TryPass(true, 3.4f, 0, false));
            Assert.IsTrue(pulse.TryPass(false, 5, 0, false));
            Assert.IsFalse(pulse.TryPass(false, 5, 0, false));
            pulse = new PulseFront();
            pulse.Advance(4);
            Assert.IsFalse(pulse.TryPass(false, 8, 0, true));
            Assert.IsFalse(pulse.TryPass(false, 9, 0, false));
            Assert.IsTrue(pulse.IsSpent);
            Assert.AreEqual(PulseFront.Reach, pulse.Radius);
        }

        [Test]
        public void InvestigateNoiseThenLoseContact()
        {
            var creature = new Predator(Breed.Porter);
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
