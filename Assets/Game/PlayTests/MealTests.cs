using System.Collections;
using Landing.Application;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class MealTests : LiveRun
    {
        [UnityTest]
        public IEnumerator LetTheCameraCircleHerWithoutMovingTheSpoonOrTheDrink()
        {
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            Orders.Direct(Order.Hold);
            Mila.Actor.Warp(new Vector3(0, .051f, -5));
            Motor.Warp(new Vector3(2.134f, .051f, -4.216f));
            yield return null;
            var items = new[] { Item.Water, Item.Stew, Item.Broth, Item.SweetDrink, Item.Milk };
            var hands = Mila.Arms.Parcel;
            foreach (Item item in items)
            {
                ItemUse action = TakeBite(item);
                Vector3 point = Vector3.zero;
                for (int step = 0; step < 12; step++)
                {
                    Orbit(step);
                    Mila.ShowUse(action);
                    Assert.IsTrue(hands.IsEating);
                    Assert.AreEqual(step, Mila.Actor.Ink.Views.Index);
                    Assert.IsTrue(hands.Prop.gameObject.activeInHierarchy);
                    Assert.Less(Vector3.Distance(hands.Lips, hands.Contact), .012f);
                    if (step == 0)
                    {
                        point = hands.Prop.position;
                        Assert.AreEqual("Idle", Mila.Actor.Ink.Current);
                    }

                    Assert.Less(Vector3.Distance(point, hands.Prop.position), .0005f);
                    if (isSeries || step == 3)
                    {
                        Frame.Capture($"sip-{item}-{step:D2}");
                    }
                }

                Mila.Show("Idle", Mila.Position + Vector3.forward);
                Assert.IsFalse(hands.IsVisible);
            }
        }

        [UnityTest]
        public IEnumerator StopDrinkingWhenHurtAndOpenTheSameBottleAfterTheStunWearsOff()
        {
            Orders.Direct(Order.Hold);
            Motor.Warp(Mila.Position + Vector3.back * 2.441f);
            yield return null;
            var supplies = Scope.Resolve<SupplyActions>();
            Session.Mila.Pack.Add(Item.Water, 2);
            Session.Mila.Body.SpendNeeds(0, 17, 0);
            int before = Session.Mila.Pack.Count(Item.Water);
            Assert.AreEqual(TransferResult.Done, supplies.Start(Item.Water, true));
            yield return new WaitForSeconds(.788f);
            var hands = Mila.Arms.Parcel;
            Assert.IsTrue(hands.IsEating);
            Transform cap = hands.Lid;
            Transform bottle = hands.Prop;
            Assert.Greater(Vector3.Distance(cap.position, bottle.position), .19f);
            Assert.IsTrue(Mila.TryDamage(1, .242f, 0, 0));
            yield return new WaitForSeconds(.138f);
            Assert.IsFalse(Session.MilaUse.IsActive);
            Assert.IsFalse(hands.IsEating);
            Assert.AreEqual(before, Session.Mila.Pack.Count(Item.Water));
            yield return AwaitCondition(() => hands.IsEating, 1.2f, "Did not resume a drink");
            Assert.IsTrue(Session.MilaUse.IsAutomatic);
            yield return new WaitForSeconds(.083f);
            Assert.IsTrue(hands.IsEating);
            Assert.AreSame(bottle, hands.Prop);
            Assert.AreSame(cap, hands.Lid);
            Assert.Less(Vector3.Distance(cap.localPosition, Vector3.up * .1262f), .003f);
            yield return new WaitForSeconds(1.812f);
            Assert.AreEqual(before - 1, Session.Mila.Pack.Count(Item.Water));
            Assert.IsFalse(hands.IsEating);
        }

        private ItemUse TakeBite(Item item)
        {
            var action = new ItemUse();
            Vitals body = Session.Mila.Body;
            action.Begin(item, body, body, UseIntent.Self, true);
            for (int frame = 0; frame < 142 && action.Phase < .592f; frame++)
            {
                action.Advance(1f / 60, body, body, true, true);
            }

            return action;
        }

        private void Orbit(int step)
        {
            Vector3 offset = Quaternion.AngleAxis(step * 30, Vector3.up) * Vector3.forward;
            Sight.Eye.position = Mila.Position + offset * 1.247f + Vector3.up * 1.472f;
            Sight.Eye.LookAt(Mila.Position + Vector3.up * 1.291f + Vector3.forward * .076f);
        }
    }
}
