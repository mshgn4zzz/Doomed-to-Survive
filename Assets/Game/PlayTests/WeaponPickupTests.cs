using System.Collections;
using Landing.Application;
using Landing.Combat;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class WeaponPickupTests : LiveRun
    {
        private FieldInteraction _field;
        private PaperHands _hands;
        private bool _isSeries;

        [UnityTest]
        public IEnumerator KeepTheLoanWithMilaAtTheRackAfterRestocking()
        {
            PrepareRack();
            WeaponId id = WeaponId.Carbine;
            Weapon weapon = Session.Arms.Kit.Get(id);
            Assert.AreEqual(TransferResult.Done, Session.PassWeapon(id, false, true, true));
            Assert.AreEqual(UseStep.Applied, Session.AdvanceHandover(5, true, true));
            yield return Tap(Key.F8);
            SupplyPoint rack = Find(id);
            yield return StandBy(rack);
            StringAssert.Contains("У Милы", _field.Prompt);
            int reserve = Session.Player.Pack.Count(weapon.Ammo);
            yield return Tap(Key.F);
            yield return new WaitForSeconds(.38f);
            Assert.IsFalse(_field.Pickup.IsActive);
            Assert.IsTrue(rack.IsShowing);
            Assert.IsFalse(Session.Arms.Kit.IsOwned(id));
            Assert.IsTrue(Session.PartnerArms.IsCarrying(id));
            Assert.AreEqual(reserve, Session.Player.Pack.Count(weapon.Ammo));
            Assert.IsFalse(Session.Arms.TryEquip(id));
        }

        [UnityTest]
        public IEnumerator LetGoOfTheLastWeaponReachForEachGripAndDrawItFromTheDisplay()
        {
            PrepareRack();
            for (int i = 0; i < Session.Arms.Kit.Size; i++)
            {
                WeaponId slot = (WeaponId)i;
                SupplyPoint rack = Find(slot);
                yield return StandBy(rack);
                yield return Lift(rack);
            }
        }

        [UnityTest]
        public IEnumerator InterruptBeforeContactButKeepTheNewMagazinesOnceTheWeaponLeavesTheShelf()
        {
            PrepareRack();
            SupplyPoint rack = Find(WeaponId.Carbine);
            var gun = Session.Arms.Kit.Get(rack.Weapon);
            int reserve = Session.Player.Pack.Count(gun.Ammo);
            yield return StandBy(rack);
            yield return Tap(Key.F);
            yield return new WaitForSeconds(.116f);
            Assert.IsTrue(_field.Pickup.IsActive);
            Assert.IsTrue(_hands.Rack.IsReaching);
            yield return Tap(Key.F3);
            Assert.IsFalse(_field.Pickup.IsActive);
            Assert.AreEqual(WeaponId.Pistol, Session.Arms.Current.Id);
            Assert.AreEqual(reserve, Session.Player.Pack.Count(gun.Ammo));
            Assert.IsTrue(rack.IsShowing);
            LookAt(rack.Position);
            yield return null;
            yield return Tap(Key.F);
            yield return AwaitCondition(() => _field.Pickup.IsHeld, 1, "The weapon was never picked up");
            Assert.AreEqual(reserve + gun.Capacity * 2, Session.Player.Pack.Count(gun.Ammo));
            Assert.IsFalse(rack.IsShowing);
            yield return new WaitForSeconds(.441f);
            yield return Tap(Key.F);
            Assert.AreEqual(reserve + gun.Capacity * 2, Session.Player.Pack.Count(gun.Ammo));
            yield return AwaitCondition(() => rack.IsShowing, 3, "The empty hook was not restocked");
            Assert.IsTrue(rack.Target.enabled);
        }

        [UnityTest]
        public IEnumerator DoNotGiveASecondCarbineWhenMilaGetsToItFirst()
        {
            PrepareRack();
            SupplyPoint rack = Find(WeaponId.Carbine);
            yield return StandBy(rack);
            var gun = Session.Arms.Kit.Get(rack.Weapon);
            int reserve = Session.Player.Pack.Count(gun.Ammo);
            yield return Tap(Key.F);
            yield return new WaitForSeconds(.098f);
            Assert.IsTrue(_field.Pickup.IsActive);
            rack.LiftWeapon();
            yield return null;
            Assert.IsFalse(_field.Pickup.IsActive);
            Assert.AreEqual(WeaponId.Pistol, Session.Arms.Current.Id);
            Assert.AreEqual(reserve, Session.Player.Pack.Count(gun.Ammo));
        }

        [UnityTest]
        public IEnumerator ReturnTheHandsToIdleIfThePlayerTurnsAwayWhileReaching()
        {
            PrepareRack();
            SupplyPoint rack = Find(WeaponId.Pump);
            yield return StandBy(rack);
            yield return Tap(Key.F);
            yield return new WaitForSeconds(.103f);
            Assert.IsTrue(_hands.Rack.IsReaching);
            LookAt(Motor.Position + Vector3.right * 4 + Vector3.up);
            yield return null;
            Assert.IsTrue(rack.IsShowing);
            Assert.IsFalse(_field.Pickup.IsActive);
            Assert.IsFalse(_hands.Rack.IsReaching);
            Assert.AreEqual(1, _hands.Rack.Scale);
        }

        [UnityTest]
        public IEnumerator LetThePlayerShootInsteadOfTakingTheKnifeAndDoNotDuplicateTheDisplay()
        {
            PrepareRack();
            SupplyPoint rack = Find(WeaponId.Knife);
            yield return StandBy(rack);
            yield return Tap(Key.F);
            yield return new WaitForSeconds(.11f);
            Assert.IsTrue(_hands.Rack.IsReaching);
            int rounds = Session.Arms.Current.Loaded;
            Devices.Aim(true, false);
            yield return null;
            Devices.Aim(false, false);
            yield return null;
            Assert.IsFalse(_field.Pickup.IsActive);
            Assert.IsFalse(_hands.Rack.IsReaching);
            Assert.IsTrue(rack.IsShowing);
            Assert.AreEqual(rounds - 1, Session.Arms.Current.Loaded);
            Assert.AreEqual(WeaponId.Pistol, Session.Arms.Current.Id);
        }

        private void PrepareRack()
        {
            PrepareArena();
            _field = Scope.Resolve<FieldInteraction>();
            _hands = Scope.Resolve<PaperHands>();
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
        }

        private SupplyPoint Find(WeaponId slot)
        {
            var yard = Scope.Resolve<LootYard>();
            foreach (SupplyPoint stock in yard.Points)
            {
                if (stock.Station == Station.Weapon && stock.Weapon == slot)
                {
                    return stock;
                }
            }

            throw new System.InvalidOperationException("No display for " + slot);
        }

        private IEnumerator StandBy(SupplyPoint rack)
        {
            Motor.Warp(rack.Position + Vector3.right * 1.316f - Vector3.up * 1.247f);
            yield return null;
            yield return null;
            LookAt(rack.Position);
            yield return null;
            yield return null;
            Assert.AreSame(rack, _field.Focus, rack.Weapon.ToString());
        }

        private IEnumerator Lift(SupplyPoint rack)
        {
            var exchange = _field.Pickup;
            var weapon = Session.Arms.Kit.Get(rack.Weapon);
            var before = Session.Arms.Current;
            int reserve = Session.Player.Pack.Count(weapon.Ammo);
            yield return Tap(Key.F);
            Assert.IsTrue(exchange.IsActive);
            var pivot = _hands.Camera.transform.Find("Grip");
            var gun = pivot.Find(weapon.Id.ToString());
            bool isSeen = false;
            int frames = 0;
            while (exchange.IsActive && frames < 50)
            {
                if (exchange.IsHeld)
                {
                    Assert.IsTrue(gun.gameObject.activeInHierarchy);
                    Assert.IsFalse(rack.IsShowing);
                    Assert.IsFalse(rack.Mount.gameObject.activeSelf);
                    Assert.AreSame(weapon, Session.Arms.Current);
                    Assert.IsFalse(_hands.Rack.IsReaching);
                    if (isSeen == false)
                    {
                        isSeen = true;
                        Assert.Less(_hands.Rack.Scale, .965f);
                        Assert.Greater(_hands.Rack.Scale, .27f);
                        Vector3 projected = Sight.Eye.GetComponent<Camera>().WorldToViewportPoint(rack.Mount.position);
                        Vector3 at = GetDisplayedPoint(_hands, gun.position);
                        Assert.Less(Vector2.Distance(projected, at), .02f, $"{at} / {projected}");
                    }
                }
                else
                {
                    Assert.IsTrue(rack.IsShowing);
                    Assert.IsTrue(rack.Mount.gameObject.activeSelf);
                    Assert.AreSame(before, Session.Arms.Current);
                    Assert.AreEqual(reserve, Session.Player.Pack.Count(weapon.Ammo));
                }

                if (_isSeries && frames % 2 == 0 || frames == 10 || frames == 18)
                {
                    Frame.Capture($"lift-{rack.Weapon}-{frames:D2}");
                }

                frames++;
                yield return null;
            }

            Assert.IsTrue(isSeen);
            Assert.IsFalse(exchange.IsActive);
            Assert.AreEqual(1, _hands.Rack.Scale);
            Assert.IsTrue(gun.gameObject.activeInHierarchy);
            Assert.AreEqual(WeaponMotion.Ready, Session.Arms.Action);
            if (weapon.IsMelee == false)
            {
                Assert.AreEqual(reserve + weapon.Capacity * 2, Session.Player.Pack.Count(weapon.Ammo));
            }
        }
    }
}
