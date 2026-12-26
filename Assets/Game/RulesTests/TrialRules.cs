using Landing.Application;
using Landing.Behaviour;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class TrialRules
    {
        [Test]
        public void StartOnlyOnAnEmptyFloorWithTwoStandingSurvivors()
        {
            var trial = new RebuildTrial();
            Assert.IsFalse(trial.TryStart(false, true));
            Assert.IsFalse(trial.TryStart(true, false));
            Assert.IsFalse(trial.IsActive());
            Assert.IsTrue(trial.TryStart(true, true));
            Assert.IsFalse(trial.TryStart(true, true));
            Assert.AreEqual(TrialPhase.Warning, trial.Phase);
            Assert.IsFalse(trial.TryAdvance(1, true, true, true));
            Assert.Greater(trial.Remaining, 0);
            trial.Reset();
            Assert.IsFalse(trial.IsActive());
            Assert.IsFalse(trial.TryAdvance(20, true, true, true));
            Assert.AreEqual(0, trial.Escapes);
        }

        [Test]
        public void GateEachAssaultOnAFullClearAndRequireBothToExtract()
        {
            var trial = new RebuildTrial();
            ReachExit(trial, 1);
            Assert.IsFalse(trial.TryAdvance(1, true, true, false));
            Assert.IsFalse(trial.TryAdvance(1, true, false, true));
            Assert.IsFalse(trial.TryAdvance(1, false, true, true));
            Assert.IsTrue(trial.TryAdvance(1, true, true, true));
            Assert.AreEqual(TrialPhase.Escaped, trial.Phase);
            Assert.AreEqual(1, trial.Escapes);
            Assert.IsFalse(trial.IsActive());
            Assert.IsFalse(trial.TryAdvance(1, true, true, true));
            Assert.AreEqual(1, trial.Escapes);
        }

        [Test]
        public void KeepOnlyTheFastestFinishAcrossRetries()
        {
            var trial = new RebuildTrial();
            ReachExit(trial, 5);
            Assert.IsTrue(trial.TryAdvance(2, true, true, true));
            float first = trial.Record;
            trial.Reset();
            ReachExit(trial, 3);
            Assert.IsTrue(trial.TryAdvance(2, true, true, true));
            Assert.Less(trial.Record, first);
            float best = trial.Record;
            ReachExit(trial, 9);
            Assert.IsTrue(trial.TryAdvance(2, true, true, true));
            Assert.AreEqual(best, trial.Record);
            Assert.AreEqual(3, trial.Escapes);
        }

        private void ReachExit(RebuildTrial trial, float combatSeconds)
        {
            Assert.IsTrue(trial.TryStart(true, true));

            for (int i = 1; i <= 3; i++)
            {
                Assert.AreEqual(i, trial.Wave);
                Assert.AreEqual(TrialPhase.Warning, trial.Phase);
                Assert.IsTrue(trial.TryAdvance(trial.Remaining, true, false, false));
                Assert.AreEqual(TrialPhase.Assault, trial.Phase);
                Assert.AreEqual(Breed.Porter, trial.GetAttacker(0));

                if (i > 1)
                {
                    Assert.AreEqual(Breed.Announcer, trial.GetAttacker(1));
                }

                Assert.IsFalse(trial.TryAdvance(combatSeconds, false, false, false));
                Assert.IsTrue(trial.TryAdvance(.1f, true, false, false));
            }

            Assert.AreEqual(TrialPhase.Return, trial.Phase);
        }
    }
}
