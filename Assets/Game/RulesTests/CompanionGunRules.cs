using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class CompanionGunRules
    {
        [Test]
        public void KeepRoundsInTheBagUntilTheActionReachesTheSameFeedPointAsThePlayer()
        {
            var pair = new Expedition(new Workshop(), new Loadout());
            CompanionArms arms = pair.PartnerArms;
            Bag pack = pair.Mila.Pack;
            while (pair.Ammunition > 0)
            {
                Assert.IsTrue(pair.TryCompanionShot());
            }

            int before = pack.Count(Item.PistolRounds);
            CycleEvent signal = arms.AdvanceReload(pair.Mila, 1.62f * .702f);
            Assert.AreEqual(CycleEvent.Withdraw | CycleEvent.Insert, signal);
            Assert.IsTrue(arms.IsDryReload);
            Assert.AreEqual(before, pack.Count(Item.PistolRounds));
            Assert.IsFalse(pair.TryCompanionShot());
            arms.CancelReload();
            Assert.AreEqual(0, pair.Ammunition);
            Assert.AreEqual(before, pack.Count(Item.PistolRounds));

            signal = arms.AdvanceReload(pair.Mila, 1.62f * .853f);
            Assert.AreEqual(CycleEvent.Withdraw | CycleEvent.Insert | CycleEvent.Loaded | CycleEvent.Chamber, signal);
            Assert.AreEqual(before - 8, pack.Count(Item.PistolRounds));
            Assert.AreEqual(8, pair.Ammunition);
            Assert.IsFalse(pair.TryCompanionShot());
            Assert.AreEqual(CycleEvent.None, arms.AdvanceReload(pair.Mila, .92f));
            Assert.IsFalse(arms.IsReloading);
            Assert.IsTrue(pair.TryCompanionShot());
            signal = arms.AdvanceReload(pair.Mila, 1.62f * .84f * .702f);
            Assert.IsFalse(arms.IsDryReload);
            Assert.AreEqual(8, pair.Ammunition);
            Assert.AreEqual(CycleEvent.Withdraw | CycleEvent.Insert | CycleEvent.Loaded, signal);
            arms.CancelReload();
            Assert.AreEqual(8, pair.Ammunition);
            Assert.AreEqual(before - 9, pack.Count(Item.PistolRounds));
        }

        [Test]
        public void CancelOnStunOrSwitchAndNeverApplyTheOldMagazineToTheNextGun()
        {
            var pair = new Expedition(new Workshop(), new Loadout());
            CompanionArms arms = pair.PartnerArms;
            Assert.IsTrue(arms.TryTakeCarbine());
            int reserve = pair.Mila.Pack.Count(Item.RifleRounds);
            Assert.IsTrue(pair.TryCompanionShot());
            Assert.AreEqual(CycleEvent.Withdraw, arms.AdvanceReload(pair.Mila, .691f));
            Assert.IsTrue(arms.IsReloading);
            Assert.IsTrue(arms.TrySwitch(pair.Mila.Pack, 3));
            Assert.IsFalse(arms.IsReloading);
            Assert.AreEqual(8, pair.Ammunition);
            Assert.IsTrue(arms.TrySwitch(pair.Mila.Pack, 15));
            Assert.AreEqual(29, pair.Ammunition);
            Assert.AreEqual(CycleEvent.Withdraw, arms.AdvanceReload(pair.Mila, .74f));
            pair.Mila.Body.Hurt(7, .74f);
            Assert.AreEqual(CycleEvent.None, arms.AdvanceReload(pair.Mila, 2));
            Assert.IsFalse(arms.IsReloading);
            Assert.IsFalse(pair.TryCompanionShot());
            Assert.AreEqual(29, pair.Ammunition);
            Assert.AreEqual(reserve, pair.Mila.Pack.Count(Item.RifleRounds));
        }

        [Test]
        public void KeepIndependentMagazinesAndSwitchOnlyOutsideTheTransitionZone()
        {
            var pair = new Expedition(new Workshop(), new Loadout());
            CompanionArms arms = pair.PartnerArms;
            Bag pack = pair.Mila.Pack;
            Assert.IsFalse(arms.TrySwitch(pack, 32));
            Assert.IsTrue(pair.TryCompanionShot());
            Assert.IsTrue(arms.TryTakeCarbine());
            Assert.IsTrue(pair.TryCompanionShot());
            Assert.IsFalse(arms.TryTakeCarbine());
            Assert.AreEqual(29, pair.Ammunition);
            Assert.IsFalse(arms.TrySwitch(pack, 6.42f));
            Assert.IsTrue(arms.TrySwitch(pack, 3.42f));
            Assert.AreEqual(7, pair.Ammunition);
            Assert.IsFalse(arms.TrySwitch(pack, 7.31f));
            Assert.IsTrue(arms.TrySwitch(pack, 11));
            Assert.AreEqual(29, pair.Ammunition);
            Assert.AreEqual(8, pair.Arms.Current.Loaded);
            Assert.AreEqual(30, pair.Arms.Kit.Get(WeaponId.Carbine).Loaded);
        }

        [Test]
        public void SelectALoadedSidearmAndConserveARifleMagazineForMila()
        {
            var pair = new Expedition(new Workshop(), new Loadout());
            CompanionArms weapons = pair.PartnerArms;
            Bag pack = pair.Mila.Pack;
            Assert.IsTrue(pair.Arms.TryEquip(WeaponId.Carbine));
            Assert.AreEqual(30, pair.GetSpareRounds());
            Assert.IsTrue(weapons.TryTakeCarbine());
            Assert.AreEqual(0, pair.GetSpareRounds());

            for (int i = 0; i < 30; i++)
            {
                Assert.IsTrue(pair.TryCompanionShot());
            }

            Assert.IsFalse(pair.TryCompanionShot());
            Assert.IsTrue(weapons.TrySwitch(pack, 17));
            Assert.AreEqual(8, pair.Ammunition);
            Assert.IsFalse(weapons.TrySwitch(pack, 16));

            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue(pair.TryCompanionShot());
            }

            Assert.IsTrue(weapons.TrySwitch(pack, 13));
            Assert.AreEqual(0, pair.Ammunition);
            weapons.AdvanceReload(pair.Mila, 3);
            Assert.AreEqual(30, pair.Ammunition);
            Assert.AreEqual(0, pack.Count(Item.RifleRounds));
            Assert.AreEqual(16, pack.Count(Item.PistolRounds));
            pair.ChangeFireOrder();
            Assert.IsFalse(pair.TryCompanionShot());
            Assert.AreEqual(30, pair.Ammunition);
        }
    }
}
