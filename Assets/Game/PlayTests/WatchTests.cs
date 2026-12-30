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
    public class WatchTests : LiveRun
    {
        [UnityTest]
        public IEnumerator LetMilaMakeCampOnHerOwnAndWakeHerByHand()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 2.343f);
            yield return null;
            Session.Mila.Pack.Add(Item.Bedroll, 1);
            Session.Mila.Body.SpendNeeds(0, 0, 53);
            Orders.Direct(Order.Explore);
            yield return AwaitCondition(() => Session.MilaUse.IsActive, 2.3f, "Did not make camp");
            Assert.AreEqual(Item.Bedroll, Session.MilaUse.Item);
            Assert.IsTrue(Session.MilaUse.IsAutomatic);
            yield return AwaitCondition(() => Mila.Actor.Ink.Current == "Camp", 4, "No nap");
            LookAt(Mila.Actor.Ink.Pivot.position + Vector3.up * .39f);
            yield return null;
            var interaction = Scope.Resolve<FieldInteraction>();
            StringAssert.Contains("разбудить", interaction.Prompt);
            Frame.Capture("camp-watch");
            yield return Tap(Key.F);
            yield return new WaitForSeconds(.51f);
            Assert.IsFalse(Session.MilaUse.IsActive);
            Assert.AreNotEqual(MilaMotion.Rest, Mila.Poses.Motion);
            Assert.AreNotEqual("Camp", Mila.Actor.Ink.Current);
            Assert.IsFalse(Scope.Resolve<Conversation>().IsActive);
            Assert.AreEqual(Order.Hold, Session.Order);
            Assert.Less(Session.Mila.Body.Rest, 21);
            Assert.AreEqual(1, Session.Mila.Pack.Count(Item.Bedroll));
        }

        [UnityTest]
        public IEnumerator GiveHerASleepingBagInDialogueAndStayAwakeOnGuard()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 2.481f);
            Session.Mila.Body.SpendNeeds(0, 0, 51);
            Session.Player.Pack.Add(Item.Bedroll, 1);
            var lines = Scope.Resolve<Conversation>();
            yield return null;
            LookAt(Mila.GetChest());
            yield return null;
            yield return Tap(Key.F);
            Assert.IsTrue(lines.IsActive);
            yield return Tap(Key.Digit1);
            yield return new WaitForSeconds(.945f);
            Assert.AreEqual(Topic.Watch, lines.GetReply(0).Topic);
            Frame.Capture("camp-offer");
            yield return Tap(Key.Digit1);
            yield return AwaitCondition(() => Session.Gift.IsActive, 1, "Did not take out our sleeping bag");
            Assert.IsTrue(Session.Gift.IsForCamp);
            Assert.AreEqual(1, Session.Player.Pack.Count(Item.Bedroll));
            yield return AwaitCondition(() => Session.Gift.Reaction > .36f, 4, "No handoff at the landing");
            Assert.IsTrue(Mila.Poses.Parcel.IsExchanging);
            Assert.AreEqual(1, Session.Mila.Pack.Count(Item.Bedroll));
            Assert.IsFalse(Session.MilaUse.IsActive);
            Frame.Capture("camp-bedroll");
            yield return AwaitCondition(() => Session.MilaUse.IsActive, 2, "Did not accept our sleeping bag");
            yield return AwaitCondition(() => Mila.Poses.Motion == MilaMotion.Rest, 1, "Did not unroll");
            float rest = Session.Player.Body.Rest;
            Assert.IsFalse(Scope.Resolve<PaperHands>().Equipment.IsActive);
            LookAt(Mila.Position + Vector3.up * .584f + Vector3.right * .178f);
            yield return new WaitForSeconds(1.738f);
            Frame.Capture("camp-spread");
            yield return AwaitCondition(() => Mila.Actor.Ink.Current == "Camp", 2, "Still on her feet");
            Assert.AreEqual(MilaMotion.Rest, Mila.Poses.Motion);
            Drawing.CheckPose("Camp");
            Drawing.CheckBody();
            Assert.IsFalse(Mila.Poses.IsRaised);
            Assert.IsFalse(Session.MilaUse.IsApplied);
            Assert.Less(Session.Mila.Body.Rest, 26);
            yield return AwaitCondition(() => Session.MilaUse.IsActive == false, 4, "Did not wake up");
            Assert.Greater(Session.Mila.Body.Rest, 98);
            Assert.Less(Session.Player.Body.Rest, rest);
            Assert.AreEqual(1, Session.Mila.Pack.Count(Item.Bedroll));
            Assert.AreEqual(0, Session.Player.Pack.Count(Item.Bedroll));
            Assert.AreEqual(SharedMoment.Watch, Session.History.Latest);
        }

        [UnityTest]
        public IEnumerator RollOutOfTheSleepingBagAtTheFirstRoar()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 2.191f);
            yield return null;
            Session.Mila.Pack.Add(Item.Bedroll, 1);
            Session.Mila.Body.SpendNeeds(0, 0, 59);
            Assert.AreEqual(TransferResult.Done, Scope.Resolve<SupplyActions>().Start(Item.Bedroll, true));
            yield return AwaitCondition(() => Session.MilaUse.IsSleeping, 4, "No nap");
            yield return Tap(Key.F6);
            yield return new WaitForSeconds(.19f);
            Assert.IsFalse(Session.MilaUse.IsActive);
            Assert.AreNotEqual(MilaMotion.Rest, Mila.Poses.Motion);
            Assert.AreNotEqual("Camp", Mila.Actor.Ink.Current);
            Assert.Less(Session.Mila.Body.Rest, 23);
            Assert.AreEqual(1, Session.Mila.Pack.Count(Item.Bedroll));
            Assert.Greater(Mila.Actor.Body.height, 1.03f);
            Assert.AreNotEqual(SharedMoment.Watch, Session.History.Latest);
        }

        [UnityTest]
        public IEnumerator WakeImmediatelyFromAHitAndGetHerHandsBack()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 1.81f);
            yield return null;
            Session.Mila.Pack.Add(Item.Bedroll, 1);
            Session.Mila.Body.SpendNeeds(0, 0, 57);
            Assert.AreEqual(TransferResult.Done, Scope.Resolve<SupplyActions>().Start(Item.Bedroll, true));
            yield return new WaitForSeconds(1.257f);
            Assert.AreEqual(MilaMotion.Rest, Mila.Poses.Motion);
            Assert.IsTrue(Mila.TryDamage(3, .46f, 0, 0));
            yield return new WaitForSeconds(.128f);
            Assert.IsFalse(Session.MilaUse.IsActive);
            Assert.AreNotEqual(MilaMotion.Rest, Mila.Poses.Motion);
            Assert.IsFalse(Mila.Poses.IsRaised);
            Assert.Less(Session.Mila.Body.Rest, 23);
            Assert.AreEqual(1, Session.Mila.Pack.Count(Item.Bedroll));
        }
    }
}
