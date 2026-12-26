using Landing.Behaviour;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class PredatorRules
    {
        [Test]
        public void GetAroundTheWardrobeBeforeCommittingToARush()
        {
            var porter = new Predator(Breed.Porter);
            porter.Advance(.1f, true, 4.93f, isClear: false);
            Assert.AreEqual(Tactic.Chase, porter.State);
            Assert.AreEqual(AttackKind.None, porter.Pending);
            porter.Advance(.1f, true, 4.6f);
            Assert.AreEqual(AttackKind.Ram, porter.Pending);
        }

        [TestCase(3.12f)]
        [TestCase(-3.12f)]
        public void ChaseInsteadOfStrikingThroughAFloor(float elevation)
        {
            foreach (Breed kind in new[] { Breed.Porter, Breed.Announcer })
            {
                var attacker = new Predator(kind);
                attacker.Advance(.1f, true, 4.31f, elevation);
                Assert.AreEqual(Tactic.Chase, attacker.State);
                Assert.AreEqual(AttackKind.None, attacker.Pending);
                Assert.IsFalse(attacker.CanReachWithHook(1.81f, .84f, elevation));
            }

            var wave = new PulseFront();
            wave.Advance(.53f);
            Assert.IsFalse(wave.TryPass(false, 4, elevation, false));
            Assert.IsTrue(wave.TryPass(true, 4, .039f, false));
        }

        [Test]
        public void StartShortHookUpCloseAndLeaveTheBackVulnerable()
        {
            var porter = new Predator(Breed.Porter);
            porter.Advance(.1f, true, 1.38f);
            Assert.AreEqual(AttackKind.Hook, porter.Pending);
            Assert.IsTrue(porter.CanReachWithHook(1.76f, .52f));
            Assert.IsFalse(porter.CanReachWithHook(1, -.2f));
            Assert.IsFalse(porter.CanReachWithHook(2.4f, 1));
            Assert.AreEqual(AttackKind.None, porter.Advance(.4f, false, 1));
            Assert.AreEqual(AttackKind.Hook, porter.Advance(.2f, true, 1));
            Assert.AreEqual(Tactic.Recover, porter.State);
            porter.Advance(.59f, true, 1);
            Assert.AreEqual(AttackKind.None, porter.Pending);
            porter.Advance(.45f, true, 1);
            Assert.AreEqual(AttackKind.Hook, porter.Pending);
            porter.Damage(3, false, 5);
            Assert.AreEqual(Tactic.Stagger, porter.State);
            Assert.AreEqual(AttackKind.None, porter.Pending);
        }

        [Test]
        public void ReleaseOnlyOneEchoAtHalfHealth()
        {
            var caller = new Predator(Breed.Announcer);
            caller.Damage(caller.Maximum * .5f, false, 0);
            caller.Advance(.04f, true, 10);
            Assert.AreEqual(AttackKind.Pulse, caller.Pending);
            Assert.AreEqual(AttackKind.Pulse, caller.Advance(1.26f, false, 10));
            Assert.AreEqual(AttackKind.Echo, caller.Pending);
            Assert.IsTrue(caller.IsCalling());
            Assert.AreEqual(AttackKind.None, caller.Advance(.87f, true, 8));
            Assert.AreEqual(AttackKind.Echo, caller.Advance(.25f, true, 8));
            Assert.IsFalse(caller.IsCalling());
            Assert.AreEqual(Tactic.Recover, caller.State);
            Assert.AreEqual(AttackKind.None, caller.Advance(1.7f, true, 8));
            Assert.AreEqual(AttackKind.None, caller.Pending);
        }

        [Test]
        public void PreventTheSecondPulseByBreakingTheCall()
        {
            var caller = new Predator(Breed.Announcer);
            caller.Advance(.04f, true, 9.2f);
            caller.Damage(70, false, 0);
            Assert.AreEqual(AttackKind.Pulse, caller.Advance(1.2f, true, 9));
            Assert.AreEqual(AttackKind.Echo, caller.Pending);
            caller.Damage(2, true, 0);
            Assert.AreEqual(Tactic.Stagger, caller.State);
            Assert.IsFalse(caller.IsCalling());
            Assert.AreEqual(AttackKind.None, caller.Advance(1.25f, true, 9));
            Assert.AreEqual(61.3f, caller.Health, .01f);
        }
    }
}
