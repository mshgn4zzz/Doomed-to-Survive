using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class DeliveryTests : LiveRun
    {
        private Conversation _lines;
        private int _beforePlayer;
        private int _beforeMila;

        [UnityTest]
        public IEnumerator AskForWaterThroughTheConversationAndRememberTheTripBack()
        {
            yield return Meet();
            yield return Tap(Key.F);
            Assert.IsTrue(_lines.IsActive);
            yield return Tap(Key.Digit3);
            yield return new WaitForSeconds(.946f);
            Assert.AreEqual(Topic.Search, _lines.GetReply(1).Topic);
            yield return Tap(Key.Digit2);
            yield return new WaitForSeconds(1.04f);
            Assert.AreEqual(Topic.ChooseSupply, _lines.GetReply(1).Topic);
            Frame.Capture("errand-ask");
            yield return Tap(Key.Digit2);
            yield return new WaitForSeconds(1.27f);
            Assert.AreEqual(Topic.BringWater, _lines.GetReply(0).Topic);
            Frame.Capture("errand-water");
            Count(Item.Water);
            yield return Tap(Key.Digit1);
            yield return AwaitCondition(() => _lines.IsActive == false, 1.33f, "Did not make a choice");
            Assert.IsTrue(Orders.IsDelivering, Feedback.Line);
            yield return CheckTrip(Item.Water);
            LookAt(Mila.GetChest());
            yield return null;
            yield return Tap(Key.F);
            Assert.IsTrue(_lines.IsActive);
            yield return Tap(Key.Digit2);
            yield return new WaitForSeconds(1.16f);
            StringAssert.Contains("обратном пути", _lines.Line);
            Frame.Capture("errand-remember");
        }

        [UnityTest]
        public IEnumerator BringFoodAndFirstAidUsingTheSameSafeReturnPath()
        {
            yield return Meet();
            foreach (Item item in new[] { Item.Stew, Item.Bandage, Item.Tablets })
            {
                Count(item);
                Assert.IsTrue(Orders.Bring(item), item + "  " + Feedback.Line);
                yield return CheckTrip(item);
            }
        }

        [UnityTest]
        public IEnumerator BringOnlyOneMagazineToThePlayerAndKeepTheRest()
        {
            Orders.Direct(Order.Hold);
            Mila.Actor.Warp(new Vector3(-11.49f, .046f, -5.66f));
            Motor.Warp(new Vector3(-11.51f, .045f, -7.387f));
            yield return new WaitForSeconds(.218f);
            LookAt(Mila.GetChest());
            Count(Item.RifleRounds);
            Assert.IsTrue(Orders.Bring(Item.RifleRounds), Feedback.Line);
            yield return CheckTrip(Item.RifleRounds, 30);
        }

        [UnityTest]
        public IEnumerator RespectAChangedOrderEvenAfterTakingTheBottle()
        {
            yield return Meet();
            Count(Item.Water);
            Assert.IsTrue(Orders.Bring(Item.Water), Feedback.Line);
            int found = Orders.Request.Amount;
            yield return AwaitCondition(() => Orders.IsReturning, 5, "Never picked up the bottle");
            Orders.Direct(Order.Hold);
            Assert.IsFalse(Orders.IsAssigned);
            yield return new WaitForSeconds(1.618f);
            Assert.AreEqual(_beforeMila + found, Session.Mila.Pack.Count(Item.Water));
            Assert.AreEqual(_beforePlayer, Session.Player.Pack.Count(Item.Water));
            Assert.IsFalse(Session.Gift.IsActive);
            Assert.IsFalse(Orders.IsDelivering);
        }

        [UnityTest]
        public IEnumerator StopWhenTheTargetIsTakenAndDoNotWalkBlindlyToHiddenOrDistantItems()
        {
            yield return Meet();
            Assert.IsFalse(Orders.Bring(Item.SweetDrink));
            Assert.IsFalse(Orders.IsAssigned);
            Count(Item.Water);
            Assert.IsTrue(Orders.Bring(Item.Water));
            SupplyPoint chosen = Orders.Request;
            Assert.IsTrue(chosen.TryTake(Session.Player));
            yield return new WaitForSeconds(.6f);
            Assert.IsFalse(Orders.IsAssigned);
            Assert.AreEqual(_beforePlayer + chosen.Amount, Session.Player.Pack.Count(Item.Water));
            Assert.AreEqual(_beforeMila, Session.Mila.Pack.Count(Item.Water));
            Assert.IsFalse(Session.Gift.IsActive);
        }

        private IEnumerator Meet()
        {
            _lines = Scope.Resolve<Conversation>();
            Orders.Direct(Order.Hold);
            Mila.Actor.Warp(new Vector3(.84f, .053f, -8.67f));
            Motor.Warp(new Vector3(-1.078f, .05f, -8.722f));
            yield return new WaitForSeconds(.281f);
            LookAt(Mila.GetChest());
            yield return null;
        }

        private void Count(Item item)
        {
            _beforePlayer = Session.Player.Pack.Count(item);
            _beforeMila = Session.Mila.Pack.Count(item);
        }

        private IEnumerator CheckTrip(Item item, int amount = 1)
        {
            SupplyPoint point = Orders.Request;
            Assert.AreEqual(item, point.Item);
            yield return AwaitCondition(() => Orders.IsReturning, 6, item + "  not collected");
            int found = point.Amount;
            Assert.IsFalse(point.IsShowing);
            Assert.AreEqual(_beforeMila + found, Session.Mila.Pack.Count(item));
            Assert.AreEqual(_beforePlayer, Session.Player.Pack.Count(item));
            LookAt(Mila.GetChest());
            yield return new WaitForSeconds(.227f);
            Frame.Capture("found-" + item);
            if (item == Item.RifleRounds)
            {
                LookAt(Motor.Position + Vector3.up + Vector3.right * 5);
                yield return AwaitCondition(() => Orders.IsWaiting, 6, "Did not call the player");
                int revision = Feedback.Revision;
                yield return new WaitForSeconds(.63f);
                Assert.IsTrue(Orders.IsWaiting);
                Assert.IsFalse(Session.Gift.IsActive);
                Assert.AreEqual(revision, Feedback.Revision);
                Assert.AreEqual(_beforePlayer, Session.Player.Pack.Count(item));
                Frame.Capture("errand-call");
            }

            float end = Time.time + 6;
            while (Session.Gift.IsActive == false && Time.time < end)
            {
                LookAt(Mila.GetChest());
                yield return null;
            }

            Assert.IsTrue(Session.Gift.IsActive, item + "  not returned");
            Assert.IsFalse(Orders.IsDelivering);
            Handover gift = Session.Gift;
            Assert.IsTrue(gift.IsDelivery);
            Assert.AreEqual(item, gift.Item);
            Assert.AreEqual(amount, gift.Amount);
            yield return AwaitCondition(() => gift.Phase > .437f, 2, "Did not extend hands");
            Assert.AreEqual(_beforePlayer, Session.Player.Pack.Count(item));
            Assert.IsTrue(Mila.Poses.Parcel.IsIllustrated);
            Drawing.CheckPose("Pass" + item + "1");
            Frame.Capture("receive-" + item);
            var view = Scope.Resolve<FieldRig>().Camera.WorldToViewportPoint(Mila.Poses.Parcel.Centre);
            Assert.That(view.x, Is.InRange(.1f, .9f));
            Assert.That(view.y, Is.InRange(.08f, .92f));
            yield return AwaitCondition(() => gift.IsActive == false, 2, "Transfer stalled");
            Assert.AreEqual(_beforePlayer + amount, Session.Player.Pack.Count(item));
            Assert.AreEqual(_beforeMila + found - amount, Session.Mila.Pack.Count(item));
            Assert.AreEqual(SharedMoment.Errand, Session.History.Latest);
            Assert.AreEqual(Order.Hold, Session.Order);
        }
    }
}
