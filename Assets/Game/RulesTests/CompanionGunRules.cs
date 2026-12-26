using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class CompanionGunRules
    {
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
            pair.ReloadCompanion();
            Assert.AreEqual(30, pair.Ammunition);
            Assert.AreEqual(0, pack.Count(Item.RifleRounds));
            Assert.AreEqual(16, pack.Count(Item.PistolRounds));
            pair.ChangeFireOrder();
            Assert.IsFalse(pair.TryCompanionShot());
            Assert.AreEqual(30, pair.Ammunition);
        }
    }
}
