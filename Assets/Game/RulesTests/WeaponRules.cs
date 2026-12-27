using Landing.Combat;
using Landing.Survival;
using NUnit.Framework;

namespace Landing.RulesTests
{
    public class WeaponRules
    {
        private Survivor _owner;
        private WeaponCycle _cycle;

        [SetUp]
        public void Prepare()
        {
            _owner = new Survivor();
            _cycle = new WeaponCycle(_owner, new Loadout());
        }

        [Test]
        public void EquipThreeDifferentGunsAndThreeHandWeapons()
        {
            Loadout kit = _cycle.Kit;
            Assert.AreEqual(6, kit.Size);

            for (int i = 0; i < kit.Size; i++)
            {
                Weapon slot = kit.Get((WeaponId)i);
                Assert.AreEqual(i >= 3, slot.IsMelee);
                Assert.AreEqual(i, (int)slot.Id);
                Assert.Greater(slot.Damage, 0);
            }

            Assert.IsTrue(kit.Get(WeaponId.Carbine).IsAutomatic);
            Assert.IsFalse(kit.Get(WeaponId.Pistol).IsAutomatic);
            Assert.Greater(kit.Get(WeaponId.Pump).Pellets, 1);
            Assert.Greater(kit.Get(WeaponId.Hatchet).Damage, kit.Get(WeaponId.Pipe).Damage);
            Assert.Greater(kit.Get(WeaponId.Pipe).Reach, kit.Get(WeaponId.Knife).Reach);
            Assert.Less(kit.Get(WeaponId.Knife).Interval, kit.Get(WeaponId.Hatchet).Interval);
        }

        [Test]
        public void FollowStablePatternAndResetAfterPause()
        {
            Equip(WeaponId.Carbine);
            Assert.IsTrue(_cycle.TryFire());
            Kick first = _cycle.LastKick;
            Assert.IsFalse(_cycle.TryFire());
            _cycle.Advance(.098f);
            Assert.IsTrue(_cycle.TryFire());
            Assert.AreNotEqual(first.Side, _cycle.LastKick.Side);
            _cycle.Advance(.52f);
            Assert.IsTrue(_cycle.TryFire());
            Assert.AreEqual(first.Side, _cycle.LastKick.Side);
            Assert.AreEqual(first.Rise, _cycle.LastKick.Rise);
            Assert.AreEqual(27, _cycle.Current.Loaded);
        }

        [Test]
        public void KeepAutomaticRateIndependentOfFrameLength()
        {
            Equip(WeaponId.Carbine);
            int shots = 0;

            for (int i = 0; i < 120; i++)
            {
                _cycle.Advance(1f / 60);

                if (_cycle.TryFire())
                {
                    shots++;
                }
            }

            Assert.AreEqual(22, shots);
        }

        [Test]
        public void InsertOneShellAndInterruptNextWithShot()
        {
            Equip(WeaponId.Pump);
            _owner.Pack.Add(Item.Shells, 5);

            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(_cycle.TryFire());
                CycleEvent motion = _cycle.Advance(1);
                Assert.IsTrue(motion.HasFlag(CycleEvent.Pumped));
            }

            Assert.IsFalse(_cycle.TryFire());
            Assert.IsTrue(_cycle.TryReload(.8f));
            Assert.IsFalse(_cycle.TryFire());
            Assert.IsTrue(_cycle.Advance(.55f).HasFlag(CycleEvent.Loaded));
            Assert.AreEqual(WeaponMotion.Reload, _cycle.Action);
            Assert.AreEqual(1, _cycle.Current.Loaded);
            Assert.IsTrue(_cycle.TryFire());
            Assert.AreEqual(WeaponMotion.Fire, _cycle.Action);
            Assert.AreEqual(4, _owner.Pack.Count(Item.Shells));
        }

        [Test]
        public void LoseDroppedMagazineOnlyWhenReloadFinishes()
        {
            _owner.Body.SpendNeeds(0, 0, 82);
            _owner.Pack.Add(Item.PistolRounds, 14);
            EmptyPistol();
            Assert.IsTrue(_cycle.TryReload(.13f));
            _cycle.Advance(.2f);
            Assert.AreEqual(14, _owner.Pack.Count(Item.PistolRounds));
            CycleEvent finish = _cycle.Advance(2.6f);
            Assert.IsTrue(finish.HasFlag(CycleEvent.Dropped));
            Assert.IsFalse(finish.HasFlag(CycleEvent.Insert));
            Assert.AreEqual(8, _cycle.Dropped);
            Assert.AreEqual(0, _cycle.Current.Loaded);
            Assert.AreEqual(6, _owner.Pack.Count(Item.PistolRounds));
            Assert.IsTrue(_cycle.TryReload(.84f));
            Assert.IsTrue(_cycle.Advance(3).HasFlag(CycleEvent.Loaded));
            Assert.AreEqual(6, _cycle.Current.Loaded);
            Assert.AreEqual(0, _owner.Pack.Count(Item.PistolRounds));
        }

        [Test]
        public void CancelReloadByShovingWithoutLosingAmmunition()
        {
            _owner.Pack.Add(Item.PistolRounds, 16);
            EmptyPistol();
            Assert.IsTrue(_cycle.TryReload(.9f));
            _cycle.Advance(.8f);
            Assert.IsTrue(_cycle.TryStrike(WeaponMotion.Shove));
            Assert.IsTrue(_cycle.Advance(.2f).HasFlag(CycleEvent.Strike));
            Assert.Greater(_cycle.GetImpulse(), 7);
            Assert.IsFalse(_cycle.Advance(.25f).HasFlag(CycleEvent.Strike));
            Assert.AreEqual(16, _owner.Pack.Count(Item.PistolRounds));
            Assert.AreEqual(0, _cycle.Current.Loaded);
        }

        [Test]
        public void TimeContactAndChargeHeavyAttackMoreThanQuick()
        {
            Equip(WeaponId.Hatchet);
            Assert.IsTrue(_cycle.TryStrike(WeaponMotion.Quick));
            float quickCost = 100 - _owner.Body.Stamina;
            float quickDamage = _cycle.GetStrikeDamage();
            Assert.IsFalse(_cycle.TryEquip(WeaponId.Pistol));
            Assert.IsFalse(_cycle.Advance(.19f).HasFlag(CycleEvent.Strike));
            Assert.IsTrue(_cycle.Advance(.18f).HasFlag(CycleEvent.Strike));
            Assert.IsFalse(_cycle.Advance(.5f).HasFlag(CycleEvent.Strike));
            float stamina = _owner.Body.Stamina;
            Assert.IsTrue(_cycle.TryStrike(WeaponMotion.Heavy));
            Assert.Greater(_cycle.GetStrikeDamage(), quickDamage * 2);
            Assert.Greater(stamina - _owner.Body.Stamina, quickCost);
            Assert.IsFalse(_cycle.Advance(.55f).HasFlag(CycleEvent.Strike));
            Assert.IsTrue(_cycle.Advance(.24f).HasFlag(CycleEvent.Strike));
            _cycle.Advance(1);
            Assert.IsFalse(_cycle.TryStrike(WeaponMotion.Heavy));
            Assert.IsTrue(_owner.Body.IsExhausted);
        }

        [Test]
        public void PauseAConnectedBlowBrieflyAndNeverDuplicateItsDamage()
        {
            Equip(WeaponId.Hatchet);
            Assert.IsTrue(_cycle.TryStrike(WeaponMotion.Heavy));
            Assert.IsTrue(_cycle.Advance(.78f).HasFlag(CycleEvent.Strike));
            float phase = _cycle.GetPhase();
            _cycle.RegisterImpact();
            Assert.AreEqual(CycleEvent.None, _cycle.Advance(.06f));
            Assert.AreEqual(phase, _cycle.GetPhase());
            Assert.AreEqual(CycleEvent.None, _cycle.Advance(.03f));
            Assert.Greater(_cycle.GetPhase(), phase);
            Assert.AreEqual(CycleEvent.None, _cycle.Advance(.85f));
            Assert.AreEqual(WeaponMotion.Ready, _cycle.Action);
        }

        [Test]
        public void GiveThePipeAWiderSweepThanTheKnife()
        {
            Equip(WeaponId.Knife);
            Assert.IsTrue(_cycle.TryStrike(WeaponMotion.Heavy));
            float stab = _cycle.GetStrikeThreshold();
            _cycle.Advance(.72f);
            _cycle.Advance(.75f);
            Equip(WeaponId.Pipe);
            Assert.IsTrue(_cycle.TryStrike(WeaponMotion.Heavy));
            Assert.Less(_cycle.GetStrikeThreshold(), stab - .4f);
        }

        [Test]
        public void StopPendingContactWhenOwnerFalls()
        {
            Equip(WeaponId.Knife);
            Assert.IsTrue(_cycle.TryStrike(WeaponMotion.Heavy));
            _owner.Body.Hurt(100);
            Assert.AreEqual(CycleEvent.None, _cycle.Advance(.57f));
            Assert.AreEqual(WeaponMotion.Ready, _cycle.Action);
            Assert.IsFalse(_cycle.TryStrike(WeaponMotion.Quick));
        }

        [Test]
        public void PreserveTheRoundIfATopUpIsInterruptedAndSeatOnlyOnce()
        {
            _owner.Pack.Add(Item.PistolRounds, 8);
            Assert.IsTrue(_cycle.TryFire());
            _cycle.Advance(.4f);
            Weapon gun = _cycle.Current;
            float topUp = gun.GetReloadDuration();
            Assert.Less(topUp, gun.Reload);
            Assert.IsTrue(_cycle.TryReload(.8f));
            Assert.IsFalse(_cycle.IsDryReload);
            Assert.AreEqual(CycleEvent.Withdraw, _cycle.Advance(topUp * .28f));
            _cycle.Cancel();
            Assert.AreEqual(7, gun.Loaded);
            Assert.AreEqual(8, _owner.Pack.Count(gun.Ammo));
            Assert.IsTrue(_cycle.TryReload(.8f));
            CycleEvent feed = _cycle.Advance(topUp * .699f);
            Assert.AreEqual(CycleEvent.Withdraw | CycleEvent.Insert | CycleEvent.Loaded, feed);
            Assert.AreEqual(8, gun.Loaded);
            Assert.AreEqual(7, _owner.Pack.Count(gun.Ammo));
            Assert.AreEqual(CycleEvent.None, _cycle.Advance(topUp * .38f));
            Assert.AreEqual(8, gun.Loaded);
            Assert.AreEqual(7, _owner.Pack.Count(gun.Ammo));
        }

        [Test]
        public void CloseTheSlideOnlyWithAnEmptyWeapon()
        {
            _owner.Pack.Add(Item.PistolRounds, 7);
            EmptyPistol();
            float duration = _cycle.Current.Reload;
            Assert.IsTrue(_cycle.TryReload(.9f));
            Assert.IsTrue(_cycle.IsDryReload);
            CycleEvent click = _cycle.Advance(duration * .723f);
            Assert.AreEqual(CycleEvent.Withdraw | CycleEvent.Insert, click);
            Assert.AreEqual(0, _cycle.Current.Loaded);
            Assert.AreEqual(7, _owner.Pack.Count(Item.PistolRounds));
            CycleEvent lockup = _cycle.Advance(duration * .12f);
            Assert.AreEqual(CycleEvent.Chamber | CycleEvent.Loaded, lockup);
            Assert.AreEqual(7, _cycle.Current.Loaded);
            Assert.AreEqual(0, _owner.Pack.Count(Item.PistolRounds));
            Assert.IsTrue(_cycle.TryStrike(WeaponMotion.Shove));
            Assert.AreEqual(7, _cycle.Current.Loaded);
            Assert.IsFalse(_cycle.IsDryReload);
        }

        [Test]
        public void FireTheNewShellBeforeTheSupportingHandReturns()
        {
            Equip(WeaponId.Pump);
            Weapon gun = _cycle.Current;
            _owner.Pack.Add(Item.Shells, 2);

            for (int i = 0; i < gun.Capacity; i++)
            {
                Assert.IsTrue(_cycle.TryFire());
                _cycle.Advance(1);
            }

            Assert.IsTrue(_cycle.TryReload(.1f));
            Assert.IsTrue(_cycle.IsFirstShell);
            Assert.IsFalse(_cycle.IsLastShell);
            Assert.IsFalse(_cycle.TryFire());
            Assert.AreEqual(CycleEvent.Insert | CycleEvent.Loaded, _cycle.Advance(gun.Reload * .71f));
            Assert.IsTrue(_cycle.TryFire());
            Assert.AreEqual(0, gun.Loaded);
            Assert.AreEqual(1, _owner.Pack.Count(gun.Ammo));
            _cycle.Advance(1);
            Assert.IsTrue(_cycle.TryReload(.1f));
            Assert.IsTrue(_cycle.IsFirstShell);
            Assert.IsTrue(_cycle.IsLastShell);
            _cycle.Advance(1);
            Assert.AreEqual(WeaponMotion.Ready, _cycle.Action);
            Assert.AreEqual(1, gun.Loaded);
            Assert.AreEqual(0, _owner.Pack.Count(gun.Ammo));
        }

        [Test]
        public void SignalTheFastPartOfTheSwingAndReboundOnlyAfterContact()
        {
            Equip(WeaponId.Pipe);
            Assert.IsTrue(_cycle.TryStrike(WeaponMotion.Heavy));
            float length = _cycle.Current.GetHeavyInterval();
            float sound = _cycle.GetSwingPoint();
            float contact = _cycle.GetContactPoint();
            Assert.Less(sound, contact);
            Assert.AreEqual(CycleEvent.None, _cycle.Advance((sound - .05f) * length));
            _cycle.RegisterImpact();
            Assert.IsFalse(_cycle.IsRebounding);
            Assert.AreEqual(CycleEvent.Swing, _cycle.Advance(length * .063f));
            Assert.AreEqual(CycleEvent.Strike, _cycle.Advance((contact - sound) * length));
            _cycle.RegisterImpact(true);
            Assert.IsTrue(_cycle.IsRebounding);
            Assert.IsTrue(_cycle.IsSolidHit);
            Assert.AreEqual(_cycle.GetPhase(), _cycle.ImpactPhase);
            Assert.IsTrue(_cycle.ImpactPhase > contact);
            Assert.AreEqual(CycleEvent.None, _cycle.Advance(.052f));
            Assert.AreEqual(_cycle.ImpactPhase, _cycle.GetPhase());
            Assert.AreEqual(CycleEvent.None, _cycle.Advance(1));
            Assert.IsFalse(_cycle.IsRebounding);
            Assert.IsFalse(_cycle.IsSolidHit);
            Assert.AreEqual(0, _cycle.ImpactPhase);
        }

        private void Equip(WeaponId weapon)
        {
            Assert.IsTrue(_cycle.TryEquip(weapon));
            _cycle.Advance(.35f);
            Assert.AreEqual(WeaponMotion.Ready, _cycle.Action);
        }

        private void EmptyPistol()
        {
            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue(_cycle.TryFire());
                _cycle.Advance(.24f);
            }

            Assert.IsFalse(_cycle.TryFire());
        }
    }
}
