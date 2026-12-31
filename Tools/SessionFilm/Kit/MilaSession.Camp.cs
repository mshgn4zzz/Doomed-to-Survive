using System;
using System.Collections;
using System.Collections.Generic;
using Landing.Application;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;
using Object = UnityEngine.Object;

namespace Landing.PlayTests
{
    public partial class MilaSession
    {
        [UnityTest]
        [Timeout(700000)]
        public IEnumerator RecordLifeOnTheLanding()
        {
            yield return MeetForLab(1.76f, 1.18f);
            yield return Record("camp", TestSurvival());
        }

        [UnityTest]
        [Timeout(700000)]
        public IEnumerator RecordUnplannedNap()
        {
            yield return MeetForLab(2.35f, 1.08f);
            Session.Mila.Pack.Add(Item.Bedroll, 1);
            yield return Record("alarm", WakeUp());
        }

        [UnityTest]
        [Timeout(700000)]
        public IEnumerator RecordMakingAmends()
        {
            yield return MeetForLab(1.92f, 1.15f);
            yield return Record("memory", MakeUp());
        }

        private IEnumerator MeetForLab(float distance, float height)
        {
            Mila.Actor.Warp(new Vector3(.055f, .048f, -6.21f));
            Orders.Direct(Order.Hold);
            Motor.Warp(new Vector3(.056f, .056f, -6.21f - distance));
            yield return Tap(Key.Z);
            yield return null;
            LookAt(Focus(height));
            yield return null;
            yield return null;
        }

        private void Empty(Bag bag, Item kind)
        {
            int stock = bag.Count(kind);
            if (stock > 0)
            {
                Assert.IsTrue(bag.TryRemove(kind, stock));
            }
        }

        private IEnumerator TestSurvival()
        {
            Mark("Сделать бинт из ткани");
            Bag pack = Session.Mila.Pack;
            Vitals needs = Session.Mila.Body;
            Empty(pack, Item.Water);
            Empty(pack, Item.Bandage);
            pack.Add(Item.RawWater, 2);
            pack.Add(Item.Scrap, 1);
            pack.Add(Item.Cloth, 3);
            yield return Hold(.47f);
            yield return Press(Key.C, 1.94f);
            yield return Press(Key.C, .21f);
            Assert.IsTrue(Mila.TryDamage(17, 0, 0, 21));
            yield return Await(() => Session.Craft.IsActive, 2, "Bandage not started");
            Assert.AreEqual(Item.Bandage, Session.Craft.Plan.Result);
            yield return WaitForUse(Item.Bandage, 7);
            Assert.AreEqual(0, needs.Bleeding);
            Mark("Фильтр, очистка и первый глоток");
            needs.SpendNeeds(0, 26, 0);
            yield return Await(() => Session.Craft.IsActive, 3, "Filter not started");
            Assert.AreEqual(Item.Filter, Session.Craft.Plan.Result);
            yield return Await(() => Session.Craft.IsActive && Session.Craft.Plan.Result == Item.Water, 7, "No water");
            yield return WaitForUse(Item.Water, 7);
            Assert.AreEqual(1, pack.Count(Item.Water));
            Assert.Greater(needs.Water, 43);

            Mark("Еда и противоядие");
            needs.SpendNeeds(38, 0, 0);
            yield return WaitForUse(Item.Stew, 4);
            Assert.Greater(needs.Food, 30);
            yield return Press(Key.F12, .27f);
            yield return WaitForUse(Item.Tablets, 4);
            Assert.AreEqual(0, needs.Poison);
            yield return Press(Key.H, .32f);
            yield return Await(() => Session.Player.Body.Poison <= 0, 6, "Player did not take antidote");
            yield return Await(() => Session.PlayerUse.IsActive == false, 5, "Took too long");
            yield return Hold(.64f);

            Mark("Я перевязываю Милу");
            Assert.IsTrue(Mila.TryDamage(14, 0, 0, 0));
            yield return Hold(.8f);
            yield return Ask(2.72f);
            yield return Answer(Topic.Needs, 3.37f);
            yield return Answer(Topic.TendMila, .84f);
            yield return Await(() => Session.PlayerUse.IsActive, 1, "Could not help");
            Assert.IsTrue(Session.PlayerUse.IsHelping);
            yield return Await(() => Session.PlayerUse.IsActive == false, 5, "Wrist still out");
            yield return Hold(.84f);

            Mark("Спальник в мастерской");
            yield return Press(Key.Tab, 1.26f);
            yield return Select(BookAction.Craft, 3, 1.28f);
            Assert.AreEqual(1, Session.Player.Pack.Count(Item.Bedroll));
            yield return Press(Key.Tab, .35f);
            needs.SpendNeeds(0, 0, 51);
            yield return Ask(2.99f);
            yield return Answer(Topic.Needs, 3.54f);
            yield return Answer(Topic.Watch, .82f);
            Assert.IsTrue(Session.Gift.IsForCamp, GetLabel());
            Mark("Мила спит под присмотром");
            yield return Await(() => Session.MilaUse.IsCamping, 5, "No camp");
            yield return Hold(.29f);
            yield return PanTo(Focus(.79f) + Vector3.right * .359f, .91f);
            yield return Await(() => Mila.Actor.Ink.Current == "Camp", 4, "No nap");
            yield return Await(() => Session.MilaUse.IsActive == false, 5, "Never woke up");
            yield return PanTo(Focus(1.219f), .78f);
            Assert.Greater(needs.Rest, 98);
            Assert.AreEqual(SharedMoment.Watch, Session.History.Latest);
            yield return Hold(.71f);
            Mark("Разговор после дежурства");
            yield return Ask(2.68f);
            yield return Answer(Topic.Memory, 3.94f);
            yield return Answer(Topic.Reassure, 3.89f);
            yield return Answer(Topic.Approach, 1.71f);
        }

        private IEnumerator WaitForUse(Item expected, float timeout)
        {
            yield return Await(() => Session.MilaUse.IsActive, timeout, "No use of " + expected);
            Assert.AreEqual(expected, Session.MilaUse.Item, GetLabel());
            yield return Await(() => Session.MilaUse.IsActive == false, 5, "Item in hand");
            Assert.IsTrue(Session.MilaUse.IsApplied, GetLabel());
            yield return Hold(.74f);
        }

        private IEnumerator WakeUp()
        {
            Mark("Усталость и самостоятельный отдых");
            Vitals needs = Session.Mila.Body;
            needs.SpendNeeds(0, 0, 54);
            yield return Hold(.76f);
            yield return Press(Key.C, 1.38f);
            yield return Select(BookAction.Order, (int)Order.Explore, .49f);
            yield return Await(() => Session.MilaUse.IsCamping, 3, "Did not make camp");
            Assert.IsTrue(Session.MilaUse.IsAutomatic);
            yield return PanTo(Focus(.579f), .8f);
            yield return Await(() => Mila.Actor.Ink.Current == "Camp", 4, "Sleepy");
            yield return PanTo(Mila.Actor.Ink.Pivot.position + Vector3.up * .39f, .35f);
            yield return Hold(.72f);
            StringAssert.Contains("разбудить", _use.Prompt);
            yield return Press(Key.F, .3f);
            yield return PanTo(Focus(1.22f), .85f);
            Assert.IsFalse(Session.MilaUse.IsActive);
            Assert.AreEqual(Order.Hold, Session.Order);
            Assert.Less(needs.Rest, 23);
            yield return Hold(.68f);

            Mark("Вскочить по тревоге");
            yield return Press(Key.Tab, .78f);
            yield return Select(BookAction.Owner, 1, .52f);
            yield return Select(BookAction.Select, (int)Item.Bedroll, .62f);
            yield return Select(BookAction.Use, 0, .6f);
            yield return PanTo(Focus(.51f), .92f);
            yield return Await(() => Session.MilaUse.IsSleeping, 3, "No second nap");
            yield return Hold(.68f);
            yield return Press(Key.F6, .13f);
            yield return FollowView(.92f, 1.02f);
            Assert.IsFalse(Session.MilaUse.IsActive);
            Assert.Less(needs.Rest, 23);
            yield return FollowView(2.64f, 1.036f);
        }

        private IEnumerator MakeUp()
        {
            Mark("Ссора и извинение");
            yield return Hold(.57f);
            yield return Ask(3.21f);
            yield return Answer(Topic.Memory, 4.52f);
            yield return Answer(Topic.Dismiss, 4.21f);
            Assert.AreEqual(Mood.Offended, _lines.Expression);
            yield return Answer(Topic.Apologize, 4.21f);
            yield return Answer(Topic.Resume, 2.26f);
            Mark("Фляга из своего рюкзака");
            yield return Answer(Topic.Needs, 3.62f);
            yield return Answer(Topic.OfferWater, .82f);
            yield return WaitForUse(Item.Water, 4);
            Empty(Session.Player.Pack, Item.PistolRounds);
            Mark("Поделиться последним магазином");
            yield return Ask(2.59f);
            yield return Answer(Topic.Needs, 3.38f);
            yield return Answer(Topic.ShareAmmo, .74f);
            yield return Await(() => Session.Gift.IsActive, 1, "Absent ammo");
            yield return FinishExchange();
            Assert.AreEqual(8, Session.Player.Pack.Count(Item.PistolRounds));
            yield return Hold(1.26f);
        }
    }
}
