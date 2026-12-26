using Landing.Application;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class MemoryRules
    {
        private Expedition _pair;
        private Conversation _lines;

        [SetUp]
        public void StartDay()
        {
            _pair = new Expedition(new Workshop(), new Loadout());
            _lines = new Conversation(_pair);
        }

        [Test]
        public void RememberWhoReachedOutEvenAfterADressingOrAKill()
        {
            _pair.Mila.Body.Hurt(100);
            Assert.IsTrue(_pair.TryRescue(_pair.Mila));
            string first = _lines.Answer(1, null, true);
            Assert.AreEqual(SharedMoment.SavedMila, _pair.History.Latest);
            Assert.Greater(_pair.History.Pause, 0);
            _pair.Advance(3);
            Assert.AreEqual(0, _pair.History.Pause);
            _pair.RegisterKill();
            Assert.AreEqual(first, _lines.Answer(1, null, true));
            _pair.Player.Body.Hurt(100);
            Assert.IsTrue(_pair.TryRescue(_pair.Player));
            Assert.AreEqual(SharedMoment.SavedPlayer, _pair.History.Latest);
            Assert.AreNotEqual(first, _lines.Answer(1, null, true));
            _pair.Command(Order.Hold);
            Assert.AreEqual(0, _pair.History.Pause);
            _pair.Advance(26);
            _pair.RegisterKill();
            Assert.AreEqual(SharedMoment.SawFight, _pair.History.Latest);
        }

        [Test]
        public void ObserveDangerAndDistanceBeforeRecountingAnEscape()
        {
            _pair.History.Remember(SharedMoment.Escape);
            string recollection = _lines.Answer(1, null, true);
            Assert.AreNotEqual(recollection, _lines.Answer(1, Breed.Announcer, true));
            Assert.AreNotEqual(recollection, _lines.Answer(1, null, false));
            Assert.AreEqual(recollection, _lines.Answer(1, null, true));
            _pair.History.Remember(SharedMoment.Return);
            string first = _lines.Answer(1, null, true);
            _pair.History.Remember(SharedMoment.Return);
            Assert.AreNotEqual(first, _lines.Answer(1, null, true));
            Assert.AreEqual(2, _pair.History.Returns);
            Assert.IsFalse(_pair.TryRescue(new Survivor()));
        }

        [Test]
        public void BreakAReunionForACloseThreatOrADownedPartner()
        {
            var mind = new CompanionMind();
            var scene = new Situation { IsReuniting = true, IsSelfCareNeeded = true };
            Assert.AreEqual(Plan.Regroup, mind.Choose(scene));
            scene.IsThreatVisible = true;
            scene.EnemyDistance = 1.65f;
            Assert.AreEqual(Plan.Withdraw, mind.Choose(scene));
            scene.IsPartnerDown = true;
            Assert.AreEqual(Plan.Revive, mind.Choose(scene));
        }
    }
}
