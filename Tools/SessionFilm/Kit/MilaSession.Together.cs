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
        [Timeout(1400000)]
        public IEnumerator RecordFirstWalkWithMila()
        {
            yield return Record("together", MeetAtTheLift());
        }

        private IEnumerator MeetAtTheLift()
        {
            Mark("Разведка у лифта");
            int count = Session.Mila.Pack.Revision;
            yield return Hold(.49f);
            yield return Press(Key.Z, .31f);
            yield return PanTo(Focus(1.13f), .59f);
            yield return Hold(.32f);
            Devices.Keys(Key.W);
            yield return FollowView(.42f, 1.18f);
            Devices.Keys();
            yield return FollowView(.32f, 1.24f);
            yield return Press(Key.T, .35f);
            Devices.Keys(Key.LeftAlt, Key.A, Key.S);
            yield return FollowView(.726f, 1.08f, 101, 9.2f);
            Devices.Keys(Key.LeftAlt, Key.S);
            yield return FollowView(.59f, 1.02f);
            Devices.Keys(Key.LeftAlt);
            yield return FollowView(.65f, .97f);
            Devices.Keys();
            yield return Hold(.26f);
            yield return Press(Key.T, .33f);
            yield return WatchFor(() => Session.Mila.Pack.Revision > count, 10, "No supplies picked up", 1.05f);
            yield return FollowView(1.1f, 1.12f);
            yield return Press(Key.X);
            yield return WatchFor(Orders.IsTogether, 7, "Did not approach");
            yield return FollowView(.92f, 1.23f);
            Assert.AreEqual(Order.Follow, Session.Order);

            Mark("Разговор и поручение");
            yield return Ask(4.01f);
            yield return Answer(Topic.Plan, 3.4f);
            yield return Answer(Topic.Search, 3.38f);
            yield return Answer(Topic.ChooseSupply, 2.96f);
            int before = Session.Player.Pack.Count(Item.Water);
            yield return Answer(Topic.BringWater, .65f);
            Assert.IsTrue(Orders.IsDelivering, "Water not seen · " + GetLabel());
            Mark("Возвращение с водой");
            yield return WatchFor(() => Orders.IsReturning, 10, "Did not find water", 1.03f);
            yield return WatchFor(() => Session.Gift.IsActive, 10, "No return", 1.1f);
            yield return Await(() => Session.Gift.IsActive == false, 4, "No water delivered");
            Assert.AreEqual(before + 1, Session.Player.Pack.Count(Item.Water));
            Devices.Keys(Key.S);
            yield return FollowView(.123f, 1.248f, 90);
            Devices.Keys();
            yield return FollowView(1.04f, 1.258f, 90);

            Mark("Что она слышала по дороге");
            yield return Ask(2.51f);
            yield return Answer(Topic.Memory, 4.65f);
            yield return Answer(Topic.Reassure, 4.12f);
            yield return Answer(Topic.Resume, 2.29f);
            Mark("Обед на двоих");
            yield return Answer(Topic.Needs, 4.43f);
            yield return Answer(Topic.Combine, 3.83f);
            yield return Answer(Topic.Prepare, .83f);
            yield return Await(() => Session.Cooking.IsActive, 1, "Meal not started");
            yield return Await(() => Session.Cooking.IsActive == false, 6, "Meal unfinished");
            Assert.AreEqual(SharedMoment.Supper, Session.History.Latest);
            yield return Hold(.96f);

            Mark("Состояние и вещи Милы");
            yield return Press(Key.C, 3.42f);
            Assert.AreEqual(BookPage.Partner, Book.Current);
            yield return Press(Key.C, .44f);
            yield return FollowView(.67f, 1.23f, 78);
            yield return Press(Key.Tab, 1.53f);
            yield return Select(BookAction.Select, (int)Item.Bandage, .89f);
            yield return Select(BookAction.Trade, 0, .15f);
            yield return FinishExchange();
            yield return Press(Key.Tab, .74f);
            yield return Select(BookAction.Owner, 1, 1.24f);
            yield return Select(BookAction.Select, (int)Item.Broth, 1.25f);
            yield return Select(BookAction.Use, 0, .24f);
            Assert.IsTrue(Session.MilaUse.IsActive, "No broth · " + GetLabel());
            yield return Await(() => Session.MilaUse.IsActive == false, 5, "Broth unfinished");
            yield return Hold(.69f);

            Mark("Авоська с припасами");
            yield return Press(Key.Tab, .67f);
            yield return Select(BookAction.Owner, 0, .65f);
            foreach (Item part in new[] { Item.Water, Item.Stew, Item.Bandage })
            {
                yield return Select(BookAction.Select, (int)part, .22f);
                yield return Select(BookAction.Pack, 1, .34f);
            }
            yield return Select(BookAction.Trade, 0, .19f);
            Assert.IsTrue(Session.Gift.IsBundle);
            yield return FinishExchange();

            Mark("Осмотр и возврат оружия");
            yield return Share(WeaponId.Hatchet);
            yield return Share(WeaponId.Hatchet);
            yield return Share(WeaponId.Carbine);
            Assert.IsTrue(Session.PartnerArms.IsCarrying(WeaponId.Carbine));

            Mark("Приказ идти к точке");
            var point = new Vector3(.84f, .015f, -3.48f);
            yield return PanTo(point, 1.17f);
            yield return Hold(.47f);
            yield return Press(Key.G, .23f);
            Assert.IsTrue(Orders.IsHeading, "No command · " + GetLabel());
            yield return WatchFor(() => Orders.IsHeading == false, 9, "Did not reach", 1.03f);
            yield return FollowView(.8f, 1.04f);

            Mark("Подкрасться без стрельбы");
            yield return Press(Key.C, 1.73f);
            yield return Select(BookAction.Fire, 0, 1.29f);
            yield return Select(BookAction.Order, (int)Order.Follow, .017f);
            Assert.IsTrue(Session.IsHoldingFire);
            Devices.Keys(Key.LeftCtrl);
            yield return FollowView(1.48f, .79f);
            Devices.Keys(Key.LeftCtrl, Key.S, Key.LeftAlt);
            yield return FollowView(.7f, .74f);
            Assert.IsTrue(Mila.IsCrouching);
            Devices.Keys(Key.LeftCtrl, Key.LeftAlt);
            yield return FollowView(1.76f, .77f);
            Devices.Keys(Key.LeftAlt);
            yield return FollowView(.88f, 1.08f);
            Devices.Keys();
            yield return Press(Key.B, .74f);
            Assert.IsFalse(Session.IsHoldingFire);

            Mark("Ранение и помощь Милы");
            yield return Press(Key.F3, .46f);
            yield return WatchFor(() => Session.MilaUse.IsActive, 10, "No first aid", 1.14f);
            yield return Await(() => Session.MilaUse.IsActive == false, 6, "Interrupted aid");
            Assert.Greater(Session.Player.Body.Health, 60);
            yield return Hold(.63f);
            yield return FollowView(.55f, 1.25f, 72);
            Assert.AreEqual(Order.Follow, Session.Order);

            Mark("Мила поднимает героя");
            yield return Press(Key.Digit4, 1.21f);
            yield return Press(Key.F10, .45f);
            Assert.IsTrue(Session.Player.Body.IsDown);
            yield return Await(() => Session.Player.Body.IsDown == false, 9, "No rescue");
            Assert.AreEqual(SharedMoment.SavedPlayer, Session.History.Latest);
            yield return Hold(1.51f);
            yield return Ask(3.15f);
            yield return Answer(Topic.Memory, 4.27f);
            yield return Answer(Topic.Reassure, 4.24f);
            yield return Answer(Topic.Approach, 1.23f);
            Assert.AreEqual(WeaponId.Knife, Session.Arms.Current.Id);

            Mark("Поднять Милу и остаться рядом");
            yield return Press(Key.Digit1, 1.25f);
            yield return Press(Key.F4, .21f);
            yield return StandHerUp();
            yield return Ask(3.19f);
            yield return Answer(Topic.Memory, 4.33f);
            yield return Answer(Topic.Reassure, 4.24f);
            yield return Answer(Topic.Approach, .94f);
            Mark("Перевязка после спасения");
            yield return Await(() => Session.MilaUse.IsActive, 1.2f, "Did not dress wound");
            Assert.IsTrue(Session.MilaUse.IsAutomatic);
            yield return Await(() => Session.MilaUse.IsActive == false, 4, "Not done yet");
            yield return Hold(1);
            yield return Await(() => Session.MilaUse.IsActive == false, 5, "Triage unfinished");
            yield return Hold(1.1f);
            yield return Await(() => Session.MilaUse.IsActive == false, 4, "Wait for our gear");
            Assert.AreEqual(2, Session.Rescues);

            Mark("Вместе в следующий пролёт");
            yield return PanTo(new Vector3(1.1f, 1.52f, 3.78f), .89f);
            yield return Walk(1.45f, Key.W, Key.LeftShift);
            yield return Hold(.22f);
            yield return PanTo(Mila.GetChest(), 1.58f);
            Devices.Keys(Key.LeftAlt);
            yield return FollowView(1.94f, 1.128f);
            Devices.Keys();
            yield return Hold(.44f);
        }

        private IEnumerator StandHerUp()
        {
            Assert.IsTrue(Session.Mila.Body.IsDown);
            yield return PanTo(Mila.GetChest(), .54f);
            yield return Hold(.56f);
            Assert.IsTrue(_use.IsMila, _use.Prompt + GetLabel());
            Devices.Keys(Key.F);
            yield return Await(() => Session.Mila.Body.IsDown == false, 4, "No rescue for her");
            Devices.Keys();
            yield return Hold(1.39f);
            Assert.AreEqual(SharedMoment.SavedMila, Session.History.Latest);
        }

        private IEnumerator Share(WeaponId weapon)
        {
            yield return Press(Key.K, 1.22f);
            yield return Select(BookAction.Inspect, (int)weapon, .93f);
            yield return Select(BookAction.ShareWeapon, 0, .18f);
            Assert.IsTrue(Session.Gift.IsWeapon, "Weapon stayed put · " + GetLabel());
            yield return FinishExchange();
        }

        private IEnumerator FinishExchange()
        {
            Assert.IsTrue(Session.Gift.IsActive, "Nothing to exchange · " + GetLabel());
            yield return Await(() => Session.Gift.IsActive == false, 6, "Offer unfinished");
            yield return Hold(.59f);
        }
    }
}
