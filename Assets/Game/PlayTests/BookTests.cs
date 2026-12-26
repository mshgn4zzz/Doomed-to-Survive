using System.Collections;
using Landing.Entry;
using Landing.Application;
using Landing.Behaviour;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class BookTests
    {
        [UnityTest]
        public IEnumerator TurnPagesAndTransfer()
        {
            yield return SceneManager.LoadSceneAsync("Playground");
            yield return null;
            yield return null;
            var scope = Object.FindAnyObjectByType<RangeScope>();
            var book = scope.Container.Resolve<BookPresenter>();
            var session = scope.Container.Resolve<Expedition>();
            var rig = scope.Container.Resolve<FieldRig>();
            var mate = scope.Container.Resolve<MilaPawn>();
            var options = scope.Container.Resolve<FieldOptions>();
            var motor = scope.Container.Resolve<PlayerMotor>();
            var render = new GameFrame();
            motor.Warp(rig.PartnerSpawn + Vector3.back * 1.65f);
            yield return null;
            Assert.Less(Vector3.Distance(mate.Position, motor.Position), 3);
            book.Open(BookPage.Supplies);
            yield return new WaitForSecondsRealtime(.29f);
            render.Capture("book-bag");
            Assert.AreEqual(0, Time.timeScale);
            var player = session.Player.Pack;
            var mila = session.Mila.Pack;
            int original = mila.Count(Item.Water);
            int stock = player.Count(Item.Water);
            Click(BookAction.Select, (int)Item.Water);
            Click(BookAction.Trade);
            Assert.AreEqual(stock - 1, player.Count(Item.Water));
            Assert.AreEqual(original + 1, mila.Count(Item.Water));
            Click(BookAction.Owner, 1);
            float thirst = session.Mila.Body.Water;
            Click(BookAction.Use);
            Assert.Greater(session.Mila.Body.Water, thirst);
            Assert.AreEqual(original, mila.Count(Item.Water));
            Click(BookAction.Owner);
            Click(BookAction.Craft, 2);
            Assert.AreEqual(1, player.Count(Item.Filter));
            Click(BookAction.Craft, 1);
            Assert.AreEqual(stock + 1, player.Count(Item.Water));
            Assert.AreEqual(0, player.Count(Item.Filter));
            Click(BookAction.Page, (int)BookPage.Partner);
            Click(BookAction.Dialogue, 1);
            yield return new WaitForSecondsRealtime(.26f);
            render.Capture("book-mila");
            Click(BookAction.Fire);
            Assert.IsTrue(session.IsHoldingFire);
            Click(BookAction.Order, (int)Order.Follow);
            Assert.AreEqual(Order.Follow, session.Order);
            Assert.AreEqual(1, Time.timeScale);

            book.Open(BookPage.Pause);
            yield return new WaitForSecondsRealtime(.29f);
            render.Capture("book-pause");
            float fov = options.Fov;
            Click(BookAction.Increase, 1);
            Assert.Greater(options.Fov, fov);
            Click(BookAction.Page, (int)BookPage.Armory);
            yield return new WaitForSecondsRealtime(.26f);
            render.Capture("book-kit");
            Click(BookAction.Inspect, 1);
            render.Capture("book-pattern");
            Click(BookAction.Inspect, 4);
            render.Capture("book-axe");
            Click(BookAction.Equip);
            Assert.AreEqual(Landing.Combat.WeaponId.Hatchet, session.Arms.Current.Id);
            Assert.AreEqual(BookPage.Closed, book.Current);
            book.Open(BookPage.Exercises);
            yield return new WaitForSecondsRealtime(.29f);
            render.Capture("book-guide");
            Click(BookAction.Test, 7);
            Assert.AreEqual(BookPage.Closed, book.Current);
            Assert.AreEqual(1, Time.timeScale);
            yield return new WaitForSeconds(.4f);
            var enemies = scope.Container.Resolve<Encounter>();
            Assert.AreEqual(2, enemies.Alive);
            render.Capture("book-end");
            LogAssert.NoUnexpectedReceived();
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
