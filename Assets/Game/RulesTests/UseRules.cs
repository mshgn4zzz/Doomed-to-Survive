using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class UseRules
    {
        private Expedition _session;

        [SetUp]
        public void Prepare()
        {
            _session = new Expedition(new Workshop(), new Loadout());
        }

        [Test]
        public void ApplyOnlyAtSwallowAndDoNotRefundAfterContact()
        {
            Survivor player = _session.Player;
            float thirst = player.Body.Water;
            int stock = player.Pack.Count(Item.Water);
            Assert.AreEqual(TransferResult.Done, _session.StartUse(Item.Water, false, false, false));
            Assert.AreEqual(TransferResult.Busy, _session.Exchange(Item.Water, false, true));
            Assert.AreEqual(UseStep.None, _session.AdvanceUse(false, .82f, false, false));
            Assert.AreEqual(thirst, player.Body.Water);
            Assert.AreEqual(stock, player.Pack.Count(Item.Water));
            Assert.AreEqual(UseStep.Applied, _session.AdvanceUse(false, .27f, false, false));
            Assert.Greater(player.Body.Water, thirst);
            Assert.AreEqual(UseStep.None, _session.AdvanceUse(false, .01f, false, false));
            _session.PlayerUse.Cancel();
            Assert.AreEqual(UseStep.None, _session.AdvanceUse(false, 2, false, false));
            Assert.AreEqual(stock - 1, player.Pack.Count(Item.Water));
        }

        [Test]
        public void DoNotReportSuccessIfTheStockIsGoneAtContact()
        {
            Survivor player = _session.Player;
            float thirst = player.Body.Water;
            Assert.AreEqual(TransferResult.Done, _session.StartUse(Item.Water, false, false, false));
            player.Pack.TryRemove(Item.Water, player.Pack.Count(Item.Water));
            Assert.AreEqual(UseStep.Interrupted, _session.AdvanceUse(false, 1.2f, false, false));
            Assert.IsFalse(_session.PlayerUse.IsActive);
            Assert.IsFalse(_session.PlayerUse.IsApplied);
            Assert.AreEqual(thirst, player.Body.Water);
        }

        [Test]
        public void KeepTheBandageOnInterruptionAndAllowBleedingDuringCare()
        {
            Survivor player = _session.Player;
            int stock = player.Pack.Count(Item.Bandage);
            player.Body.Hurt(45, 0, 0, 9);
            Assert.AreEqual(TransferResult.Done, _session.StartHealing(false, false, false));
            _session.Advance(.43f);
            Assert.AreEqual(UseStep.None, _session.AdvanceUse(false, .43f, false, false));
            Assert.IsTrue(_session.PlayerUse.IsActive);
            player.Body.Hurt(2);
            Assert.AreEqual(UseStep.Interrupted, _session.AdvanceUse(false, 5, false, false));
            Assert.AreEqual(stock, player.Pack.Count(Item.Bandage));
            Assert.AreEqual(TransferResult.Done, _session.StartHealing(false, false, false));
            _session.Advance(2);
            Assert.AreEqual(UseStep.Applied, _session.AdvanceUse(false, 2, false, false));
            Assert.AreEqual(0, player.Body.Bleeding);
            Assert.AreEqual(stock - 1, player.Pack.Count(Item.Bandage));
        }

        [Test]
        public void InterruptOnAnActualHitToEitherPatientButContinueThroughBleeding()
        {
            foreach (bool isMila in new[] { true, false })
            {
                _session = new Expedition(new Workshop(), new Loadout());
                Survivor medic = _session.Player;
                Survivor patient = _session.Mila;
                if (isMila)
                {
                    medic = _session.Mila;
                    patient = _session.Player;
                }

                int stock = medic.Pack.Count(Item.Bandage);
                patient.Body.Hurt(38, bleedSeconds: 7);
                Assert.AreEqual(TransferResult.Done, _session.StartHealing(isMila, true, true));
                _session.Advance(.62f);
                Assert.AreEqual(UseStep.None, _session.AdvanceUse(isMila, .62f, true, true));
                patient.Body.Hurt(7, stunSeconds: .62f);
                Assert.AreEqual(UseStep.Interrupted, _session.AdvanceUse(isMila, 1, true, true));
                Assert.AreEqual(stock, medic.Pack.Count(Item.Bandage));
                Assert.AreEqual(TransferResult.Busy, _session.StartHealing(isMila, true, true));
                _session.Advance(.77f);
                Assert.AreEqual(TransferResult.Done, _session.StartHealing(isMila, true, true));
                Assert.AreEqual(UseStep.Applied, _session.AdvanceUse(isMila, 1.47f, true, true));
                Assert.AreEqual(stock - 1, medic.Pack.Count(Item.Bandage));
            }
        }

        [Test]
        public void ResolveCompetingTreatmentsWithoutDoubleSpending()
        {
            int bandages = _session.Mila.Pack.Count(Item.Bandage);
            _session.Player.Body.Hurt(51);
            TransferResult aid = _session.StartUse(Item.Bandage, true, true, false, UseIntent.Tend);
            Assert.AreEqual(TransferResult.Done, aid);
            Assert.AreEqual(TransferResult.Done, _session.StartHealing(false, false, false));
            Assert.IsFalse(_session.MilaUse.IsActive);
            Assert.AreEqual(UseStep.None, _session.AdvanceUse(true, 4, true, true));
            Assert.AreEqual(UseStep.Applied, _session.AdvanceUse(false, 4, true, true));
            Assert.AreEqual(81, _session.Player.Body.Health);
            Assert.AreEqual(bandages, _session.Mila.Pack.Count(Item.Bandage));
        }

        [Test]
        public void StopWhenPatientLeavesOrPackIsEmptied()
        {
            Survivor player = _session.Player;
            player.Body.Hurt(61);
            int stock = _session.Mila.Pack.Count(Item.Bandage);
            Assert.AreEqual(TransferResult.Done, _session.StartHealing(true, true, true));
            Assert.AreEqual(UseStep.Interrupted, _session.AdvanceUse(true, 3, false, true));
            Assert.AreEqual(stock, _session.Mila.Pack.Count(Item.Bandage));
            Assert.AreEqual(TransferResult.Done, _session.StartHealing(true, true, true));
            _session.Mila.Pack.TryRemove(Item.Bandage, stock);
            _session.Mila.Pack.Add(Item.Medkit, 1);
            Assert.AreEqual(UseStep.Interrupted, _session.AdvanceUse(true, 2, true, true));
            Assert.AreEqual(39, player.Body.Health);
            Assert.AreEqual(1, _session.Mila.Pack.Count(Item.Medkit));
        }

        [Test]
        public void KeepIndependentActionsSeparateAndRecheckDangerBeforeRest()
        {
            _session.Mila.Pack.Add(Item.Bedroll, 1);
            _session.Mila.Body.SpendNeeds(0, 0, 65);
            Assert.AreEqual(TransferResult.Missing, _session.StartUse(Item.Milk, false, true, true));
            Assert.AreEqual(TransferResult.Done, _session.StartUse(Item.Stew, false, true, true));
            Assert.AreEqual(TransferResult.Done, _session.StartUse(Item.Bedroll, true, true, true));
            Assert.AreEqual(UseStep.Interrupted, _session.AdvanceUse(true, 2.4f, true, false));
            Assert.AreEqual(UseStep.Applied, _session.AdvanceUse(false, 4, false, false));
            Assert.AreEqual(100, _session.Player.Body.Food);
            Assert.Less(_session.Mila.Body.Rest, 25);
            Assert.AreEqual(1, _session.Mila.Pack.Count(Item.Bedroll));
            Assert.AreEqual(TransferResult.NotNeeded, _session.StartUse(Item.Tape, false, true, true));
        }
    }
}
