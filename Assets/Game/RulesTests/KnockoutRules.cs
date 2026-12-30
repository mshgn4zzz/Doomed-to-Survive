using Landing.Application;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class KnockoutRules
    {
        private Expedition _session;
        private WeaponCycle _arms;
        private Survivor _player;
        private Weapon _pistol;

        [SetUp]
        public void Prepare()
        {
            _session = new Expedition(new Workshop(), new Loadout());
            _arms = _session.Arms;
            _player = _session.Player;
            _pistol = _arms.Kit.Get(WeaponId.Pistol);
        }

        [TestCase(WeaponId.Carbine)]
        [TestCase(WeaponId.Pump)]
        [TestCase(WeaponId.Knife)]
        [TestCase(WeaponId.Pipe)]
        [TestCase(WeaponId.Hatchet)]
        public void DrawOnlyTheOwnedSidearmAndReturnToThePreviousWeapon(WeaponId weapon)
        {
            Assert.IsTrue(_arms.TryFire());
            _arms.Advance(.4f);
            Assert.IsTrue(_arms.TryEquip(weapon));
            _arms.Advance(.35f);
            Weapon original = _arms.Current;
            int originalRounds = original.Loaded;
            int reserve = _player.Pack.Count(Item.PistolRounds);
            KnockDown();
            Assert.AreSame(_pistol, _arms.Current);
            Assert.IsTrue(_arms.CanDefend());
            Assert.AreEqual(7, _pistol.Loaded);
            Assert.IsFalse(_arms.TryEquip(WeaponId.Carbine));
            Assert.IsFalse(_arms.TryStrike(WeaponMotion.Shove));
            Assert.IsFalse(_arms.TryStrike(WeaponMotion.Heavy));
            Assert.IsTrue(_arms.TryFire());
            Assert.IsFalse(_arms.TryFire());
            _arms.Advance(.28f);
            Assert.IsTrue(_arms.TryFire());
            Assert.AreEqual(5, _pistol.Loaded);
            Assert.AreEqual(reserve, _player.Pack.Count(Item.PistolRounds));
            Assert.IsTrue(_session.TryRescue(_player));
            Assert.IsFalse(_arms.CanDefend());
            Assert.AreSame(original, _arms.Current);
            Assert.AreEqual(originalRounds, original.Loaded);
            Assert.AreEqual(5, _pistol.Loaded);
        }

        [Test]
        public void KeepTheEmptyChamberAndSpendRealReservesWhileDown()
        {
            KnockDown();
            for (int i = 0; i < _pistol.Capacity; i++)
            {
                Assert.IsTrue(_arms.TryFire());
                _arms.Advance(.26f);
            }

            Assert.IsFalse(_arms.TryFire());
            int reserve = _player.Pack.Count(Item.PistolRounds);
            Assert.IsTrue(_arms.TryReload(.9f));
            Assert.IsFalse(_arms.TryFire());
            _arms.Advance(2);
            Assert.AreEqual(_pistol.Capacity, _pistol.Loaded);
            Assert.AreEqual(reserve - _pistol.Capacity, _player.Pack.Count(Item.PistolRounds));
            Assert.IsTrue(_arms.TryFire());
        }

        [Test]
        public void RefuseToFireWhenOnlyThePipeIsEquipped()
        {
            Assert.IsTrue(_arms.TryEquip(WeaponId.Pipe));
            _arms.Kit.SetOwned(WeaponId.Pistol, false);
            _arms.Advance(.45f);
            Assert.IsFalse(_arms.TryEquip(WeaponId.Pistol));
            KnockDown();
            Assert.IsFalse(_arms.CanDefend());
            Assert.IsFalse(_arms.TryFire());
            Assert.IsFalse(_arms.TryReload(.9f));
            Assert.IsFalse(_arms.TryStrike(WeaponMotion.Quick));
            Assert.AreEqual(WeaponId.Pipe, _arms.Current.Id);
            Assert.AreEqual(_pistol.Capacity, _pistol.Loaded);
            Assert.IsTrue(_session.TryReturnToLift(true));
            Assert.AreEqual(WeaponId.Pipe, _arms.Current.Id);
            Assert.IsFalse(_arms.Kit.IsOwned(WeaponId.Pistol));
        }

        [Test]
        public void KeepThePistolOutOfTheRotationUntilItIsPickedUp()
        {
            Loadout kit = _arms.Kit;
            kit.SetOwned(WeaponId.Pistol, false);
            _arms.Advance(.1f);
            Assert.AreEqual(WeaponId.Knife, _arms.Current.Id);
            Assert.AreEqual(WeaponId.Carbine, kit.GetNextOwned(WeaponId.Pipe, 1));
            Assert.AreEqual(WeaponId.Pipe, kit.GetNextOwned(WeaponId.Carbine, -1));
            KnockDown();
            Assert.IsFalse(_arms.CanDefend());
            Assert.IsTrue(_session.TryReturnToLift(true));
            kit.SetOwned(WeaponId.Pistol, true);
            Assert.AreEqual(WeaponId.Pistol, kit.GetNextOwned(WeaponId.Pipe, 1));
            _player.Body.EndProtection();
            KnockDown();
            Assert.IsTrue(_arms.CanDefend());
        }

        [Test]
        public void InterruptLongGunReloadWhenFallingWithoutCreatingRounds()
        {
            Assert.IsTrue(_arms.TryEquip(WeaponId.Carbine));
            _arms.Advance(.4f);
            Assert.IsTrue(_arms.TryFire());
            _arms.Advance(.2f);
            int reserve = _player.Pack.Count(Item.RifleRounds);
            int chamber = _arms.Current.Loaded;
            Assert.IsTrue(_arms.TryReload(.9f));
            _arms.Advance(.22f);
            KnockDown();
            _arms.Advance(2);
            Assert.IsTrue(_session.TryReturnToLift(true));
            Assert.AreEqual(WeaponId.Carbine, _arms.Current.Id);
            Assert.AreEqual(chamber, _arms.Current.Loaded);
            Assert.AreEqual(reserve, _player.Pack.Count(Item.RifleRounds));
        }

        [Test]
        public void ReturnOnlyThePlayerIfBothAreDown()
        {
            _session.Command(Order.Hold);
            Assert.IsTrue(_session.Mila.Body.Hurt(120));
            _session.Advance(3);
            int supplies = _session.Mila.Pack.Count(Item.Bandage);
            Assert.IsFalse(_session.TryReturnToLift(true));
            KnockDown();
            Assert.IsTrue(_session.TryReturnToLift(false));
            Assert.IsFalse(_player.Body.IsDown);
            Assert.IsFalse(_player.Body.Hurt(110));
            Assert.IsTrue(_session.Mila.Body.IsDown);
            Assert.AreEqual(3, _session.Mila.Body.DownSeconds);
            Assert.AreEqual(0, _session.Mila.Body.Health);
            Assert.AreEqual(0, _session.Rescues);
            Assert.AreEqual(Order.Hold, _session.Order);
            Assert.AreEqual(supplies, _session.Mila.Pack.Count(Item.Bandage));
            Assert.AreEqual(SharedMoment.Return, _session.History.Latest);
            Assert.IsFalse(_session.TryReturnToLift(false));
            Assert.IsTrue(_session.TryRescue(_session.Mila));
            Assert.AreEqual(1, _session.Rescues);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ReturnAfterSurrenderOrTimeoutAndLeaveTheRescuerAlone(bool isSurrendering)
        {
            _session.Mila.Body.Hurt(19);
            KnockDown();
            _session.Advance(Expedition.BleedOutSeconds - .1f);
            Assert.IsFalse(_session.TryReturnToLift(false));
            if (isSurrendering == false)
            {
                _session.Advance(.2f);
            }

            Assert.IsTrue(_session.TryReturnToLift(isSurrendering));
            Assert.IsFalse(_player.Body.IsDown);
            Assert.AreEqual(0, _player.Body.DownSeconds);
            Assert.AreEqual(81, _session.Mila.Body.Health);
            Assert.AreEqual(0, _session.Rescues);
        }

        private void KnockDown()
        {
            Assert.IsTrue(_player.Body.Hurt(130));
            Assert.IsFalse(_arms.TryFire());
            Assert.AreEqual(CycleEvent.None, _arms.Advance(.05f));
            Assert.IsFalse(_arms.TryFire());
            _arms.Advance(.5f);
        }
    }
}
