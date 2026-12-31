using System.Collections;
using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class DialogueTests : LiveRun
    {
        private Conversation _lines;
        private DialogueView _view;

        [UnityTest]
        public IEnumerator SeeMilaTurnToSpeakAskHerAboutTheRescueAndMakeAPlan()
        {
            Session.History.Remember(SharedMoment.SavedMila);
            yield return Meet(2.4f);
            Assert.AreEqual(Mood.Grateful, _lines.Expression);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Assert.AreEqual(1, Time.timeScale);
            Assert.IsFalse(Scope.Resolve<FieldPresenter>().IsVisible);
            Assert.IsFalse(Scope.Resolve<FieldInteraction>().IsMila);
            var position = Mila.Position;
            var camera = Scope.Resolve<FieldRig>().Camera;
            bool isOpenSeen = false;
            bool isClosedSeen = false;
            int phrases = Scope.Resolve<Soundstage>().Speech.Count;
            bool isSpeakingSeen = false;

            for (int i = 0; i < 74; i++)
            {
                yield return null;
                if (Mila.Actor.Ink.IsSpeaking)
                {
                    if (isOpenSeen == false && i > 34)
                    {
                        Frame.Capture("talk-speaking");
                    }

                    isOpenSeen |= i > 34;
                }
                else
                {
                    isClosedSeen = true;
                }

                if (i > 8)
                {
                    string pose = Mila.Actor.Ink.Current;
                    CollectionAssert.Contains(new[] { "Speak", "EaseUp" }, pose);
                    isSpeakingSeen |= pose == "Speak";
                    Drawing.CheckBody();
                }
            }

            Assert.IsTrue(isOpenSeen && isClosedSeen && isSpeakingSeen);
            Assert.Greater(Scope.Resolve<Soundstage>().Speech.Count, phrases);
            Vector3 face = camera.WorldToViewportPoint(position + Vector3.up * 1.48f);
            Assert.That(face.x, Is.InRange(.22f, .391f));
            Assert.That(face.y, Is.InRange(.45f, .81f));
            Assert.Less(Vector3.Distance(Mila.Position, position), .14f);
            Frame.Capture("talk-greeting");
            Frame.Capture("talk-narrow", 1024, 768);
            Frame.Capture("talk-wide", 2100, 900);
            yield return Tap(Key.Digit2);
            Frame.Capture("talk-player");
            yield return new WaitForSeconds(.98f);
            StringAssert.Contains("шаги", _lines.Line);
            Frame.Capture("talk-rescue");
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(1.09f);
            Assert.AreEqual(Mood.Relieved, _lines.Expression);
            Assert.AreEqual(Topic.Approach, _lines.GetReply(0).Topic);
            yield return Tap(Key.Digit1);
            yield return AwaitCondition(() => _lines.IsActive == false, 1.4f, "Dialogue did not finish");
            yield return null;
            Assert.AreEqual(Order.Follow, Session.Order);
            Assert.IsTrue(Scope.Resolve<FieldPresenter>().IsVisible);
            Assert.AreEqual(WeaponId.Pistol, Session.Arms.Current.Id);
            Assert.AreEqual(0, Feedback.ShotCount);
        }

        [UnityTest]
        public IEnumerator HoldMouseOverTheLastAnswerWithoutFiringAndLeaveOnARealThreat()
        {
            yield return Meet(1.52f);
            yield return new WaitForSeconds(.64f);
            var screenPoint = _view.GetCentre(2);
            Devices.Point(screenPoint, false);
            yield return null;
            Frame.Capture("talk-hover");
            Devices.Point(screenPoint, true);
            yield return new WaitForSeconds(1.13f);
            Assert.AreEqual(Topic.Fire, _lines.GetReply(2).Topic);
            Devices.Point(screenPoint, false);
            yield return null;
            Devices.Point(screenPoint, true);
            yield return new WaitForSeconds(1.32f);
            Assert.IsFalse(_lines.IsActive);
            Assert.IsTrue(Session.IsHoldingFire);
            Assert.AreEqual(0, Feedback.ShotCount);
            Devices.Point(screenPoint, false);
            yield return null;
            yield return Meet(2.13f);
            Enemies.Spawn(Breed.Porter);
            yield return null;
            yield return null;
            Assert.IsFalse(_lines.IsActive);
            Assert.IsTrue(Scope.Resolve<FieldPresenter>().IsVisible);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            yield return Tap(Key.F);
            Assert.IsFalse(_lines.IsActive);
        }

        [UnityTest]
        public IEnumerator ShareOneOfTwoCraftedPortionsWhileTalking()
        {
            Assert.AreEqual(TransferResult.Done, Session.Assemble(8, false, false));
            yield return Meet(1.76f);
            float water = Session.Mila.Body.Water;
            float food = Session.Mila.Body.Food;
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(1.17f);
            Assert.AreEqual(Topic.OfferMeal, _lines.GetReply(0).Topic);
            Assert.AreEqual(Item.Broth, _lines.Provision);
            Frame.Capture("talk-supper");
            yield return Tap(Key.Digit1);
            yield return AwaitCondition(() => Session.Gift.IsActive, 1.6f, "No offer");
            yield return new WaitForSeconds(.31f);
            HeldSupplies held = Scope.Resolve<PaperHands>().Equipment;
            Assert.IsTrue(held.IsActive);
            Assert.AreEqual("BrothCup", held.Prop.name);
            Assert.IsTrue(Mila.Poses.Parcel.IsExchanging);
            Assert.IsFalse(Mila.Poses.Parcel.IsIllustrated);
            Transform sharedCup = held.Prop;
            Assert.IsNull(Mila.Poses.Weapon);
            Assert.AreEqual(2, Session.Player.Pack.Count(Item.Broth));
            Assert.AreEqual(0, Session.Mila.Pack.Count(Item.Broth));
            Frame.Capture("talk-share");
            yield return AwaitCondition(() => Session.Gift.IsAccepted, .6f, "No dinner");
            Assert.IsNull(held.Prop);
            Assert.IsTrue(Mila.Poses.Parcel.IsIllustrated);
            Drawing.CheckPose("PassBroth1");
            Assert.IsFalse(sharedCup.gameObject.activeInHierarchy);
            Assert.AreEqual(1, Session.Player.Pack.Count(Item.Broth));
            Assert.AreEqual(1, Session.Mila.Pack.Count(Item.Broth));
            Assert.AreEqual(Item.Broth, Session.MilaUse.Item);
            Assert.IsTrue(Session.MilaUse.IsActive);
            Frame.Capture("talk-accepted");
            yield return new WaitForSeconds(1.43f);
            Assert.AreEqual(MilaMotion.Meal, Mila.Poses.Motion);
            Assert.IsFalse(sharedCup.gameObject.activeInHierarchy);
            Drawing.CheckPose("BrothSip");
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Drawing.CheckBody();
            Assert.IsFalse(held.IsActive);
            Frame.Capture("talk-shared-meal");
            yield return AwaitCondition(() => Session.MilaUse.IsActive == false, 1.04f, "Still eating");
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Assert.IsNull(Mila.Poses.Weapon);
            yield return new WaitForSeconds(.23f);
            Assert.IsNull(Mila.Poses.Weapon);
            Assert.AreEqual("Idle", Mila.Actor.Ink.Current);
            Frame.Capture("talk-thanks");
            yield return AwaitCondition(() => Mila.Poses.Motion == MilaMotion.Guard, 1, "Did not return to guard");
            Assert.AreEqual(0, Session.Mila.Pack.Count(Item.Broth));
            Assert.AreEqual(SharedMoment.SharedCup, Session.History.Latest);
            Assert.Greater(Session.Mila.Body.Water, water + 17);
            Assert.Greater(Session.Mila.Body.Food, food + 26);
        }

        [UnityTest]
        public IEnumerator HandOverWaterAndSeeTheActualDrink()
        {
            yield return Meet(1.85f);
            int before = Session.Player.Pack.Count(Item.Water);
            int hers = Session.Mila.Pack.Count(Item.Water);
            float water = Session.Mila.Body.Water;
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(Topic.OfferWater, _lines.GetReply(0).Topic);
            yield return Tap(Key.Digit1);
            yield return AwaitCondition(() => Session.MilaUse.IsActive, 2.4f, "Mila never reached for the bottle");
            Assert.IsFalse(_lines.IsActive);
            Assert.AreEqual(before - 1, Session.Player.Pack.Count(Item.Water));
            Assert.AreEqual(hers + 1, Session.Mila.Pack.Count(Item.Water));
            Assert.AreEqual(Item.Water, Session.MilaUse.Item);
            yield return new WaitForSeconds(.8f);
            Frame.Capture("talk-bottle");
            yield return new WaitForSeconds(1.57f);
            Assert.AreEqual(hers, Session.Mila.Pack.Count(Item.Water));
            Assert.Greater(Session.Mila.Body.Water, water);
        }

        [UnityTest]
        public IEnumerator RequestTheSpareMagazineAndReceiveItAtArmsLength()
        {
            yield return Meet(1.57f);
            Bag stock = Session.Player.Pack;
            stock.TryRemove(Item.PistolRounds, stock.Count(Item.PistolRounds));
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(1.06f);
            Assert.AreEqual(Topic.ShareAmmo, _lines.GetReply(1).Topic);
            yield return Tap(Key.Digit2);
            yield return AwaitCondition(() => Session.Gift.IsActive, 1.71f, "Mila did not reach for her reserve");
            Assert.IsTrue(Session.Gift.IsFromMila);
            Assert.IsTrue(Session.Gift.IsAmmunition);
            yield return new WaitForSeconds(.415f);
            Frame.Capture("talk-offer-ammo");
            Assert.IsTrue(Mila.Poses.Parcel.IsIllustrated);
            Drawing.CheckPose("PassPistolRounds1");
            Assert.AreEqual(0, stock.Count(Item.PistolRounds));
            yield return AwaitCondition(() => Session.Gift.IsAccepted, .61f, "The magazine stayed with Mila");
            Assert.AreEqual(8, stock.Count(Item.PistolRounds));
            Assert.AreEqual(8, Session.Mila.Pack.Count(Item.PistolRounds));
            Assert.AreEqual("PistolBox", Scope.Resolve<PaperHands>().Equipment.Prop.name);
            Frame.Capture("talk-take-ammo");
            yield return new WaitForSeconds(.62f);
            Assert.IsFalse(Mila.Poses.Parcel.IsExchanging);
            Assert.AreEqual(SharedMoment.OfferedRounds, Session.History.Latest);
        }

        [UnityTest]
        public IEnumerator DoNotSpendWhenEitherPersonIsHurtOrMovesAwayMidReply()
        {
            yield return Meet(1.72f);
            int available = Session.Player.Pack.Count(Item.Water);
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(1);
            yield return Tap(Key.Digit1);
            Mila.TryDamage(10, .2f, 0, 0);
            yield return null;
            Assert.IsFalse(_lines.IsActive);
            yield return new WaitForSeconds(.8f);
            Assert.AreEqual(available, Session.Player.Pack.Count(Item.Water));
            Assert.IsFalse(Session.MilaUse.IsActive);
            yield return Meet(1.92f);
            Motor.Warp(new Vector3(3, .04f, -8.8f));
            yield return null;
            Assert.IsFalse(_lines.IsActive);
            Assert.AreEqual(Time.timeScale, 1);
        }

        [UnityTest]
        public IEnumerator CycleJournalPagesOncePerPressWithoutLeaningOrPickingAWeapon()
        {
            yield return Tap(Key.Tab);
            Assert.AreEqual(BookPage.Supplies, Book.Current);
            Devices.Keys(Key.E);
            yield return new WaitForSecondsRealtime(.29f);
            Assert.AreEqual(BookPage.Partner, Book.Current);
            Devices.Keys();
            yield return null;
            yield return Tap(Key.E);
            Assert.AreEqual(BookPage.Armory, Book.Current);
            yield return Tap(Key.Q);
            Assert.AreEqual(BookPage.Partner, Book.Current);
            yield return Tap(Key.Q);
            yield return Tap(Key.Q);
            Assert.AreEqual(BookPage.Pause, Book.Current);
            yield return Tap(Key.E);
            Assert.AreEqual(BookPage.Supplies, Book.Current);
            yield return Tap(Key.Escape);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            Assert.AreEqual(0, Motor.Lean);
            Assert.AreEqual(WeaponId.Pistol, Session.Arms.Current.Id);
        }

        [UnityTest]
        public IEnumerator SeeTheDifferenceBetweenAnAccusationAndAnApology()
        {
            yield return Meet(2.76f);
            yield return new WaitForSeconds(.64f);
            Frame.Capture("talk-concern");
            yield return Tap(Key.Digit2);
            yield return new WaitForSeconds(.93f);
            Assert.AreEqual(Mood.Worried, _lines.Expression);
            Frame.Capture("talk-remember");
            yield return Tap(Key.Digit2);
            yield return new WaitForSeconds(1.47f);
            Assert.AreEqual(Mood.Offended, _lines.Expression);
            Drawing.CheckPose("CrossArms");
            Frame.Capture("talk-offended");
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(.58f);
            Assert.AreEqual(Mood.Relieved, _lines.Expression);
            Drawing.CheckPose("EaseUp");
            Frame.Capture("talk-blink");
            yield return new WaitForSeconds(.9f);
            Drawing.CheckPose("Smile");
            Frame.Capture("talk-apology");
            yield return Tap(Key.Escape);
            Assert.IsFalse(_lines.IsActive);
            Assert.AreEqual(BookPage.Closed, Book.Current);
        }

        [UnityTest]
        public IEnumerator AskForARealDressingInPerson()
        {
            yield return Meet(1.45f);
            Session.Player.Body.Hurt(20);
            yield return null;
            Assert.IsFalse(_lines.IsActive);
            yield return Meet(1.45f);
            int stock = Session.Mila.Pack.Count(Item.Bandage);
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(1);
            Assert.AreEqual(Topic.TendPlayer, _lines.GetReply(1).Topic);
            yield return Tap(Key.Digit2);
            yield return AwaitCondition(() => Session.MilaUse.IsActive, 1.5f, "No dressing");
            Assert.IsTrue(Session.MilaUse.IsHelping);
            Assert.AreEqual(Item.Bandage, Session.MilaUse.Item);
            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(stock - 1, Session.Mila.Pack.Count(Item.Bandage));
            Assert.Greater(Session.Player.Body.Health, 80);
        }

        private IEnumerator Meet(float distance)
        {
            _view = Scope.Resolve<DialogueView>();
            _lines = Scope.Resolve<Conversation>();
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * distance);
            yield return null;
            LookAt(Mila.GetChest());
            yield return null;
            Assert.IsTrue(Scope.Resolve<FieldInteraction>().IsMila);
            yield return Tap(Key.F);
            Assert.IsTrue(_lines.IsActive);
        }
    }
}
