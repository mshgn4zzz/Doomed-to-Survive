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
        [Timeout(300000)]
        public IEnumerator RecordSimultaneousKnockout()
        {
            Mila.Actor.Warp(new Vector3(-1.57f, .05f, -3.58f));
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 1.31f);
            yield return Tap(Key.Z);
            LookAt(Focus(1.23f));
            yield return null;
            yield return Record("both", BringHerBack());
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator RecordSurrender()
        {
            PrepareArena();
            yield return Tap(Key.Z);
            LookAt(new Vector3(0, 1.131f, -3.4f));
            yield return null;
            yield return Record("surrender", GiveUp());
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator RecordThirst()
        {
            Empty(Session.Player.Pack, Item.Water);
            Session.Player.Body.SpendNeeds(0, 71, 0);
            yield return Tap(Key.Z);
            LookAt(Focus(1.159f));
            yield return null;
            yield return Record("resupply", FetchWater());
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator RecordLostClip()
        {
            Orders.Direct(Order.Hold);
            Session.Player.Body.SpendNeeds(0, 0, 81);
            yield return Tap(Key.Z);
            yield return Tap(Key.Digit2);
            yield return WaitUntilReady();
            LookAt(new Vector3(.06f, 1.27f, 7.41f));
            yield return null;
            yield return Record("dropped", PickUpClip());
        }

        private IEnumerator BringHerBack()
        {
            Mark("Оба в нокдауне · Возвращается только игрок");
            var director = Scope.Resolve<MilaDirector>();
            yield return Hold(.93f);
            yield return Tap(Key.F10);
            yield return Await(() => director.ReviveTime > 1, 4, "Mila never reached my hand");
            Assert.IsTrue(Mila.Assist.Rescue.IsHolding);
            Vector3 point = Mila.Position;
            yield return Tap(Key.F4);
            Assert.IsFalse(Session.Player.Body.IsDown);
            Assert.IsTrue(Session.Mila.Body.IsDown);
            Assert.Less(Vector3.Distance(_rig.Spawn, Motor.Position), .21f);
            yield return Hold(.98f);
            Assert.Less(Vector3.Distance(point, Mila.Position), .017f);
            Assert.AreEqual("Down", Mila.Actor.Ink.Current);
            yield return PanTo(Focus(.51f), .567f);
            yield return Hold(1.194f);
            Mark("Вернуться за Милой и поднять её");
            yield return GoTo(point, .38f, false, 1.53f, -1.32f);
            yield return StandHerUp();
            yield return PanTo(Focus(1.149f), .655f);
            yield return FollowView(1.3f, 1.19f);
            Assert.AreEqual(1, Session.Rescues);
        }

        private IEnumerator GiveUp()
        {
            Mark("Последний выстрел с пола · Сдаться");
            yield return Hold(.57f);
            yield return Press(Key.Digit4, 1.03f);
            yield return Tap(Key.F10);
            yield return Await(() => Session.Arms.CanDefend(), 2, "Sidearm missing");
            yield return Hold(.76f);
            Threat target = SetUpFight(Breed.Announcer, new Vector3(0, .04f, -3.4f));
            yield return Hold(.32f);
            int start = _tick;
            while (Feedback.ShotCount < 1 && _tick - start < Frames(1.54f))
            {
                Cover(target.GetWeakPoint(), _tick - start > Frames(.52f));
                yield return null;
            }

            Devices.Aim(false, false);
            yield return Hold(.34f);
            Assert.IsTrue(Session.Player.Body.IsDown);
            Assert.AreEqual(1, Feedback.ShotCount);
            Assert.Less(target.Mind.Health, target.Mind.Maximum);
            float health = target.Mind.Health;
            yield return Tap(Key.Enter);
            Assert.IsFalse(Session.Player.Body.IsDown);
            Assert.AreEqual(1, Enemies.Alive);
            Assert.AreEqual(health, target.Mind.Health);
            Assert.AreEqual(0, Session.Rescues);
            yield return Hold(1.32f);
            yield return Press(Key.Digit1, .584f);
            yield return Tap(Key.B);
            yield return Crossfire(target, .75f, true);
        }

        private IEnumerator FetchWater()
        {
            Mark("Личная инициатива · Мила ищет и приносит воду");
            yield return Press(Key.Tab, 1.82f);
            yield return Press(Key.Tab, .43f);
            yield return Press(Key.T, .916f);
            yield return PanTo(new Vector3(3.21f, 1.345f, -7.94f), 1.05f);
            yield return Hold(1.58f);
            yield return PanTo(Focus(1.19f), 1.15f);
            yield return WatchFor(() => Session.Activity == Plan.ShareProvisions, 22, "No spare flask");
            Assert.AreEqual(0, Session.Player.Pack.Count(Item.Water));
            Assert.Greater(Session.Mila.Pack.Count(Item.Water), 1);
            yield return WatchFor(() => Session.Player.Pack.Count(Item.Water) > 0, 12, "Did not bring the flask");
            Assert.IsTrue(Orders.IsTogether());
            Assert.AreEqual(SharedMoment.OfferedWater, Session.History.Latest);
            yield return FollowView(1.07f, 1.15f);
            yield return Press(Key.Tab, .836f);
            yield return Select(BookAction.Select, (int)Item.Water, .742f);
            yield return Select(BookAction.Use, 0, .46f);
            yield return Await(() => Session.PlayerUse.IsActive == false, 5, "Drink not finished");
            yield return FollowView(1.2f);
            Assert.Greater(Session.Player.Body.Water, 20);
        }

        private IEnumerator PickUpClip()
        {
            Mark("Недосып · Поручить Миле поднять магазин");
            int stock = Session.Mila.Pack.Count(Item.RifleRounds);
            int reserve = Session.Player.Pack.Count(Item.RifleRounds);
            yield return Hold(.61f);
            Devices.Aim(true, true);
            yield return Await(() => Feedback.ShotCount == 6, 3, "No six-shot volley");
            Devices.Aim(false, false);
            yield return Hold(.43f);
            Assert.IsTrue(Session.Arms.TryReload(.12f));
            yield return Hold(1.94f);
            yield return Await(() => Session.Arms.Action == WeaponMotion.Ready, 4, "Magazine stayed in");
            Assert.AreEqual(reserve - 6, Session.Player.Pack.Count(Item.RifleRounds));
            yield return PanTo(Motor.Position + Vector3.forward * .78f + Vector3.up * .047f, .8f);
            yield return Hold(.65f);
            yield return Tap(Key.G);
            SupplyPoint request = Orders.Request;
            Assert.IsNotNull(request, GetLabel());
            Assert.IsNotNull(request.Drop);
            Assert.AreEqual(6, request.Amount);
            Devices.Keys(Key.S);
            yield return PanTo(Motor.Position + Vector3.forward * .625f + Vector3.up * .86f, .362f);
            Devices.Keys();
            yield return FollowView(.22f, .79f);
            yield return WatchFor(() => request.IsExpired, 6, "Magazine was not collected", .739f);
            Assert.AreEqual(stock + 6, Session.Mila.Pack.Count(Item.RifleRounds));
            yield return FollowView(1.71f, 1.176f);
            Assert.AreEqual(reserve - 6, Session.Player.Pack.Count(Item.RifleRounds));
        }
    }
}
