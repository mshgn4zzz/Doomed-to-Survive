using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class PackingRules
    {
        private Expedition _pair;
        private Bag _player;
        private Bag _mila;
        private Handful _pack;

        [SetUp]
        public void Prepare()
        {
            _pair = new Expedition(new Workshop(), new Loadout());
            _player = _pair.Player.Pack;
            _mila = _pair.Mila.Pack;
            _pack = new Handful();
        }

        [Test]
        public void SendTheSelectedStacksOnceAndOnlyWhenTheHandsMeet()
        {
            _pack.Pack(Item.Water, 1);
            _pack.Pack(Item.PistolRounds, 8);
            _pack.Pack(Item.Scrap, 3);
            _pack.Pack(Item.Water, 2);
            _pack.Unpack(Item.Water, 1);
            _pack.Unpack(Item.PistolRounds, 12);
            Assert.AreEqual(2, _pack.Count);
            Assert.AreEqual(TransferResult.Done, _pair.PassItems(_pack, false, true, true));
            _pack.Clear();
            _pack.Pack(Item.Lamp, 1);
            Handover gift = _pair.Gift;
            Assert.IsTrue(gift.IsBundle);
            Assert.IsTrue(gift.IsInventory);
            Assert.AreEqual(2, gift.Kinds);
            Assert.AreEqual(Item.Scrap, gift.GetItem(1));
            Assert.AreEqual(2, gift.GetAmount(Item.Water));
            Assert.AreEqual(TransferResult.Busy, _pair.Exchange(Item.Scrap, false, true));
            Assert.AreEqual(TransferResult.Busy, _pair.PassItems(_pack, false, true, true));
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(.72f, true, true));
            Assert.AreEqual(3, _player.Count(Item.Water));
            Assert.AreEqual(1, _mila.Count(Item.Water));
            Assert.AreEqual(0, _mila.Count(Item.Scrap));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(.12f, true, true));
            Assert.AreEqual(1, _player.Count(Item.Water));
            Assert.AreEqual(3, _mila.Count(Item.Water));
            Assert.AreEqual(3, _mila.Count(Item.Scrap));
            Assert.AreEqual(0, _player.Count(Item.Scrap));
            Assert.AreEqual(1, _player.Count(Item.Lamp));
            Assert.IsFalse(_pair.MilaUse.IsActive);
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(1, true, true));
            Assert.AreEqual(1, gift.Phase);
            Assert.IsTrue(gift.IsActive);
            Assert.That(gift.Reaction, Is.InRange(.1f, .9f));
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceHandover(.05f, false, true));
            Assert.AreEqual(3, _mila.Count(Item.Scrap));
            Assert.AreEqual(3, _mila.Count(Item.Water));
        }

        [Test]
        public void RecheckEveryStackBeforeMovingAnyOfThem()
        {
            _pack.Pack(Item.Water, 1);
            _pack.Pack(Item.Stew, 2);
            Assert.AreEqual(TransferResult.TooFar, _pair.PassItems(_pack, false, false, true));
            Assert.AreEqual(TransferResult.Unsafe, _pair.PassItems(_pack, false, true, false));
            Assert.AreEqual(TransferResult.Missing, _pair.PassItems(_pack, true, true, true));
            Assert.AreEqual(TransferResult.Done, _pair.PassItems(_pack, false, true, true));
            Assert.IsTrue(_player.TryRemove(Item.Stew, 2));
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceHandover(1, true, true));
            Assert.AreEqual(3, _player.Count(Item.Water));
            Assert.AreEqual(1, _mila.Count(Item.Water));
            Assert.AreEqual(1, _mila.Count(Item.Stew));
            _player.Add(Item.Stew, 1);
            Assert.AreEqual(TransferResult.Done, _pair.PassItems(_pack, false, true, true));
            _mila.Add(Item.Stew, int.MaxValue - 1);
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceHandover(3, true, true));
            Assert.AreEqual(1, _mila.Count(Item.Water));
            Assert.AreEqual(3, _player.Count(Item.Water));
            Assert.AreEqual(2, _player.Count(Item.Stew));
        }

        [Test]
        public void DistinguishCartridgesFromSeveralPackagesAndNeverConsumeTheGift()
        {
            _pack.Pack(Item.RifleRounds, 15);
            Assert.AreEqual(TransferResult.Done, _pair.PassItems(_pack, false, true, true));
            Assert.IsFalse(_pair.Gift.IsBundle);
            Assert.IsTrue(_pair.Gift.IsAmmunition);
            Assert.AreEqual(1, _pair.Gift.GetPackages(Item.RifleRounds));
            Assert.AreEqual(0, _pair.Gift.GetPackages(Item.Bandage));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(5, true, true));
            Assert.AreEqual(45, _mila.Count(Item.RifleRounds));
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(5, true, true));
            _pack.Pack(Item.RifleRounds, 15);
            Assert.AreEqual(TransferResult.Done, _pair.PassItems(_pack, true, true, true));
            Assert.IsTrue(_pair.Gift.IsBundle);
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(5, true, true));
            Assert.AreEqual(2, _pair.Gift.GetPackages(Item.RifleRounds));
            Assert.AreEqual(15, _mila.Count(Item.RifleRounds));
            Assert.AreEqual(105, _player.Count(Item.RifleRounds));
            _pack.Clear();
            _pack.Pack(Item.Milk, 1);
            _player.Add(Item.Milk, 1);
            Assert.AreEqual(TransferResult.Done, _pair.PassItems(_pack, false, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(5, true, true));
            Assert.IsFalse(_pair.MilaUse.IsActive);
            Assert.AreEqual(1, _mila.Count(Item.Milk));
        }

        [TestCase(WeaponId.Pistol)]
        [TestCase(WeaponId.Carbine)]
        [TestCase(WeaponId.Pump)]
        [TestCase(WeaponId.Knife)]
        [TestCase(WeaponId.Hatchet)]
        [TestCase(WeaponId.Pipe)]
        public void KeepTheSameWeaponAndLoadedRoundsOnItsReturn(WeaponId id)
        {
            WeaponCycle arms = _pair.Arms;
            Weapon chosen = arms.Kit.Get(id);
            if (chosen.IsMelee == false)
            {
                Assert.IsTrue(chosen.TryFire());
            }

            int count = chosen.Loaded;
            Weapon original = _pair.PartnerArms.Current;
            Assert.AreEqual(TransferResult.Missing, _pair.PassWeapon(id, true, true, true));
            Assert.AreEqual(TransferResult.Done, _pair.PassWeapon(id, false, true, true));
            Assert.IsTrue(_pair.Gift.IsWeapon);
            Assert.AreSame(chosen, _pair.Gift.Weapon);
            Assert.IsFalse(_pair.TryCompanionShot());
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(.56f, true, true));
            Assert.IsTrue(arms.Kit.IsOwned(id));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(.29f, true, true));
            Assert.IsTrue(_pair.PartnerArms.IsCarrying(id));
            Assert.IsFalse(arms.Kit.IsOwned(id));
            Assert.AreNotSame(chosen, arms.Current);
            Assert.IsFalse(arms.TryEquip(id));
            Assert.IsFalse(_pair.TryCompanionShot());
            arms.Advance(.4f);
            Assert.AreEqual(UseStep.None, _pair.AdvanceHandover(4, true, true));
            Assert.AreEqual(count, chosen.Loaded);
            if (id == WeaponId.Carbine || id == WeaponId.Pistol)
            {
                Assert.AreSame(chosen, _pair.PartnerArms.Current);
                Assert.IsTrue(_pair.TryCompanionShot());
                count--;
            }

            Assert.AreEqual(TransferResult.Done, _pair.PassWeapon(id, true, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(2, true, true));
            Assert.IsTrue(arms.Kit.IsOwned(id));
            Assert.AreSame(original, _pair.PartnerArms.Current);
            Assert.AreSame(chosen, arms.Kit.Get(id));
            Assert.AreEqual(count, chosen.Loaded);
            Assert.IsFalse(_pair.PartnerArms.IsCarrying(id));
        }

        [Test]
        public void KeepTheMagazinesWithTheirWeaponsAcrossMultipleLoansAndTheLift()
        {
            CompanionArms partner = _pair.PartnerArms;
            WeaponCycle arms = _pair.Arms;
            Weapon pistol = arms.Kit.Get(WeaponId.Pistol);
            Weapon rifle = arms.Kit.Get(WeaponId.Carbine);
            int sidearm = pistol.Loaded;
            int magazine = rifle.Loaded;
            Assert.AreEqual(TransferResult.Done, _pair.PassWeapon(WeaponId.Pistol, false, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(5, true, true));
            arms.Advance(.4f);
            Assert.AreEqual(TransferResult.Done, _pair.PassWeapon(WeaponId.Carbine, false, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(5, true, true));
            arms.Advance(.4f);
            Assert.AreSame(rifle, partner.Current);
            Assert.IsTrue(_pair.TryCompanionShot());
            Assert.IsTrue(partner.TrySwitch(_mila, 3));
            Assert.AreSame(pistol, partner.Current);
            Assert.IsTrue(_pair.TryCompanionShot());
            Assert.IsTrue(partner.TrySwitch(_mila, 13));
            Assert.AreSame(rifle, partner.Current);
            Assert.IsTrue(_pair.TryCompanionShot());
            _pair.Player.Body.EndProtection();
            _pair.Player.Body.Hurt(150);
            arms.UpdatePosture();
            Assert.IsFalse(arms.TryFire());
            Assert.IsTrue(_pair.TryReturnToLift(true));
            arms.Advance(.4f);
            Assert.IsFalse(arms.TryEquip(WeaponId.Pistol));
            Assert.IsFalse(arms.TryEquip(WeaponId.Carbine));
            Assert.AreEqual(TransferResult.Done, _pair.PassWeapon(WeaponId.Carbine, true, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(2, true, true));
            Assert.AreSame(pistol, partner.Current);
            Assert.AreEqual(TransferResult.Done, _pair.PassWeapon(WeaponId.Pistol, true, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(2, true, true));
            Assert.AreNotSame(pistol, partner.Current);
            Assert.AreEqual(magazine - 2, rifle.Loaded);
            Assert.AreEqual(sidearm - 1, pistol.Loaded);
        }

        [Test]
        public void LeaveBothSurvivorsArmedAndKeepPersonalWeaponsDistinct()
        {
            Assert.IsTrue(_pair.PartnerArms.TryTakeCarbine());
            Weapon original = _pair.PartnerArms.Current;
            Assert.AreEqual(TransferResult.Done, _pair.PassWeapon(WeaponId.Carbine, false, true, true));
            Assert.AreEqual(UseStep.Interrupted, _pair.AdvanceHandover(1, true, false));
            Assert.IsTrue(_pair.Arms.Kit.IsOwned(WeaponId.Carbine));
            Assert.AreEqual(TransferResult.Done, _pair.PassWeapon(WeaponId.Carbine, false, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(1, true, true));
            Assert.AreNotSame(original, _pair.PartnerArms.Current);
            _pair.Gift.Cancel();
            Assert.AreEqual(TransferResult.Done, _pair.PassWeapon(WeaponId.Carbine, true, true, true));
            Assert.AreEqual(UseStep.Applied, _pair.AdvanceHandover(2, true, true));
            Assert.AreSame(original, _pair.PartnerArms.Current);

            for (int i = 1; i < _pair.Arms.Kit.Size; i++)
            {
                _pair.Arms.Kit.SetOwned((WeaponId)i, false);
            }

            Assert.AreEqual(TransferResult.LastWeapon, _pair.PassWeapon(WeaponId.Pistol, false, true, true));
            Assert.IsFalse(_pair.Gift.IsActive);
        }
    }
}
