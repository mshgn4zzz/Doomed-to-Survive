using System.Collections;
using Landing.Behaviour;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public partial class BookTests : LiveRun
    {
        [UnityTest]
        public IEnumerator TurnPagesAndTransfer()
        {
            var rig = Scope.Resolve<FieldRig>();
            var options = Scope.Resolve<FieldOptions>();
            Motor.Warp(rig.PartnerSpawn + Vector3.back * 1.65f);
            yield return null;
            Assert.Less(Vector3.Distance(Mila.Position, Motor.Position), 3);
            Book.Open(BookPage.Supplies);
            yield return new WaitForSecondsRealtime(.29f);
            Frame.Capture("book-bag");
            Assert.AreEqual(0, Time.timeScale);
            var player = Session.Player.Pack;
            var mila = Session.Mila.Pack;
            int original = mila.Count(Item.Water);
            int stock = player.Count(Item.Water);
            Click(BookAction.Select, (int)Item.Water);
            Click(BookAction.Trade);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Assert.IsTrue(Session.Gift.IsActive);
            Assert.AreEqual(stock, player.Count(Item.Water));
            Assert.AreEqual(original, mila.Count(Item.Water));
            yield return AwaitTransfer(() => Session.Gift.IsActive == false, 4, "Mila did not finish taking water");
            Assert.AreEqual(stock - 1, player.Count(Item.Water));
            Assert.AreEqual(original + 1, mila.Count(Item.Water));
            Book.Open(BookPage.Supplies);
            Click(BookAction.Owner, 1);
            float thirst = Session.Mila.Body.Water;
            Click(BookAction.Use);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Assert.AreEqual(original + 1, mila.Count(Item.Water));
            Assert.AreEqual(thirst, Session.Mila.Body.Water);
            Assert.IsTrue(Session.MilaUse.IsActive);
            yield return AwaitCondition(() => Session.MilaUse.IsActive == false, 2.5f, "Drinking did not finish");
            Assert.IsFalse(Session.MilaUse.IsActive);
            Assert.Greater(Session.Mila.Body.Water, thirst);
            Assert.AreEqual(original, mila.Count(Item.Water));
            Book.Open(BookPage.Supplies);
            Click(BookAction.Owner);
            Click(BookAction.Craft, 2);
            Assert.AreEqual(1, player.Count(Item.Filter));
            Click(BookAction.Craft, 1);
            Assert.AreEqual(stock + 1, player.Count(Item.Water));
            Assert.AreEqual(0, player.Count(Item.Filter));
            Click(BookAction.Page, (int)BookPage.Partner);
            Assert.AreEqual(BookPage.Partner, Book.Current);
            yield return new WaitForSecondsRealtime(.26f);
            Frame.Capture("book-mila");
            Click(BookAction.Fire);
            Assert.IsTrue(Session.IsHoldingFire);
            Click(BookAction.Order, (int)Order.Follow);
            Assert.AreEqual(Order.Follow, Session.Order);
            Assert.AreEqual(1, Time.timeScale);

            Book.Open(BookPage.Pause);
            yield return new WaitForSecondsRealtime(.29f);
            Frame.Capture("book-pause");
            float fov = options.Fov;
            Click(BookAction.Increase, 1);
            Assert.Greater(options.Fov, fov);
            Click(BookAction.Page, (int)BookPage.Armory);
            yield return new WaitForSecondsRealtime(.26f);
            Frame.Capture("book-kit");
            Click(BookAction.Inspect, 1);
            Frame.Capture("book-pattern");
            Click(BookAction.Inspect, 4);
            Frame.Capture("book-axe");
            Click(BookAction.Equip);
            Assert.AreEqual(Landing.Combat.WeaponId.Hatchet, Session.Arms.Current.Id);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Book.Open(BookPage.Exercises);
            yield return new WaitForSecondsRealtime(.29f);
            Frame.Capture("book-guide");
            Click(BookAction.Test, 7);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Assert.AreEqual(1, Time.timeScale);
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(2, Enemies.Alive);
            Frame.Capture("book-end");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PrepareTwoMealsSetAsideADressingAndThrowALureFromTheBook()
        {
            Bag pack = Session.Player.Pack;
            pack.Add(Item.Tape, 1);
            pack.Add(Item.Milk, 1);
            yield return Tap(Key.Tab);
            Assert.AreEqual(BookPage.Supplies, Book.Current);
            yield return new WaitForSecondsRealtime(.26f);
            Click(BookAction.Craft, 8);
            Click(BookAction.Craft, 9);
            Assert.AreEqual(2, pack.Count(Item.Broth));
            Assert.AreEqual(2, pack.Count(Item.SweetDrink));
            yield return null;
            Frame.Capture("book-kitchen");
            Click(BookAction.Section, 1);
            Click(BookAction.Craft, 10);
            Assert.AreEqual(1, pack.Count(Item.Dressing));
            yield return null;
            Frame.Capture("book-workshop");
            Click(BookAction.Craft, 11);
            Assert.AreEqual(1, pack.Count(Item.Rattle));
            Click(BookAction.Craft, 11);
            Assert.AreEqual(1, pack.Count(Item.Rattle));
            Click(BookAction.Select, (int)Item.Rattle);
            yield return null;
            Frame.Capture("book-rattle");
            Click(BookAction.Use);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Assert.AreEqual(Item.Rattle, Session.PlayerUse.Item);
            yield return AwaitCondition(() => Session.PlayerUse.IsApplied, 1.4f, "No release");
            Assert.AreEqual(0, pack.Count(Item.Rattle));
            Assert.AreEqual(1, Scope.Resolve<RattleRack>().Throws);
        }

        private void Click(BookAction request, int index = 0)
        {
            var buttons = Object.FindObjectsByType<MenuTap>();

            foreach (MenuTap button in buttons)
            {
                if (button.Request == request && button.Index == index)
                {
                    var data = new PointerEventData(EventSystem.current);
                    ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
                    return;
                }
            }

            Assert.Fail("No matching active command: " + request + " / " + index);
        }
    }
}
