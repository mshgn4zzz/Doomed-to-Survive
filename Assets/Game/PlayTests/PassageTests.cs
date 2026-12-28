using System.Collections;
using Landing.Behaviour;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class PassageTests : LiveRun
    {
        [UnityTest]
        public IEnumerator TurnOffTheLandingAndLightMilaByHand()
        {
            StairLight circuit = Scope.Resolve<FieldRig>().Breakers[0];
            var interaction = Scope.Resolve<FieldInteraction>();
            Assert.IsTrue(circuit.IsLit);
            Orders.Direct(Order.Hold);
            Motor.Warp(new Vector3(13.294f, .05f, -13.759f));
            Mila.Actor.Warp(new Vector3(16.423f, .05f, -12.686f));
            Orders.Direct(Order.Hold);
            yield return new WaitForSeconds(.51f);
            LookAt(Mila.Position + Vector3.up * 1.116f);
            yield return new WaitForSeconds(.06f);
            Frame.Capture("landing-lit");
            LookAt(circuit.Mount.position);
            yield return null;
            Assert.IsNotNull(interaction.Focus);
            Assert.AreEqual(Station.Breaker, interaction.Focus.Station);
            Frame.Capture("breaker");
            yield return Tap(Key.F);
            Assert.IsFalse(circuit.IsLit);
            yield return new WaitForSeconds(.104f);
            var hands = Scope.Resolve<PaperHands>();
            Assert.IsTrue(hands.Equipment.IsActive);
            Assert.IsNull(hands.Equipment.Prop);
            var fingertip = hands.Camera.WorldToViewportPoint(hands.Equipment.Contact);
            var lever = Sight.Eye.GetComponent<Camera>().WorldToViewportPoint(circuit.Lever.position);
            Assert.Less(Vector2.Distance(fingertip, lever), .02f, $"{fingertip} / {lever}");
            Frame.Capture("press-breaker");
            yield return new WaitForSeconds(.456f);
            Assert.IsFalse(hands.Equipment.IsActive);
            LookAt(Mila.Position + Vector3.up * 1.116f);
            yield return new WaitForSeconds(.061f);
            Frame.Capture("landing-dark");
            yield return Tap(Key.T);
            yield return new WaitForSeconds(.86f);
            Assert.IsTrue(Session.IsLampOn);
            Assert.IsFalse(circuit.IsLit);
            Frame.Capture("landing-torch");
            LookAt(circuit.Mount.position);
            yield return null;
            yield return Tap(Key.F);
            Assert.IsTrue(circuit.IsLit);
            Assert.IsTrue(Session.IsLampOn);
            yield return Tap(Key.F);
            Assert.IsFalse(circuit.IsLit);
            yield return Tap(Key.F8);
            Assert.IsTrue(circuit.IsLit);
        }

        [UnityTest]
        public IEnumerator FollowThroughTheElbowAndReachTheOtherOpening()
        {
            var approach = new Vector3(10.349f, .05f, -13.924f);
            var turn = new Vector3(15.537f, .05f, -13.483f);
            var exit = new Vector3(14.947f, .05f, -4.121f);
            var floor = Scope.Resolve<WalkSurface>();
            Assert.IsTrue(floor.CanReach(approach, turn));
            Assert.IsTrue(floor.CanReach(turn, exit));
            Mila.Actor.Warp(approach);
            Orders.Direct(Order.Follow);
            Motor.Warp(turn);
            yield return new WaitForSeconds(.11f);
            LookAt(approach + Vector3.up * 1.222f);
            Frame.Capture("passage");
            yield return AwaitCondition(() => Mila.Position.x > 13.2f, 9, "Did not enter the landing");
            Motor.Warp(new Vector3(15.35f, .06f, -8.063f));
            yield return new WaitForSeconds(.42f);
            LookAt(turn + Vector3.up * 1.239f);
            yield return new WaitForSeconds(.63f);
            Frame.Capture("elbow");
            yield return AwaitCondition(() => Mila.Position.z > -10.8f, 9, "Did not take the corner");
            Motor.Warp(exit);
            yield return AwaitCondition(() => Mila.Position.z > -6.94f, 9, "Could not return to the yard");
            Assert.AreEqual(Order.Follow, Session.Order);
        }

        [UnityTest]
        public IEnumerator StoreGeometryAndConsumablesStayOnTheirSupports()
        {
            var shelf = Scope.Resolve<LootYard>();
            var models = Scope.Resolve<StructureLibrary>();
            Orders.Direct(Order.Hold);
            Motor.Warp(new Vector3(2.061f, .046f, -9.627f));
            yield return new WaitForSeconds(.38f);
            LookAt(new Vector3(4.16f, 1.414f, -8.792f));
            yield return null;
            Frame.Capture("provisions");
            int meshCount = 0;

            foreach (SupplyPoint stock in shelf.Points)
            {
                if (stock.Station != Station.Supplies)
                {
                    continue;
                }

                var geometry = stock.Target.GetComponentInChildren<MeshFilter>(true);
                Assert.IsNotNull(geometry);
                Assert.AreSame(models.Load(stock.Item.ToString()), geometry.sharedMesh);
                Assert.IsNull(stock.Target.GetComponentInChildren<SpriteRenderer>(true));
                float freeSpace = geometry.GetComponent<MeshRenderer>().bounds.min.y;
                Assert.Greater(freeSpace, -.017f);
                meshCount++;
            }

            Assert.GreaterOrEqual(meshCount, 27);
            Motor.Warp(new Vector3(6.39f, .05f, -13.89f));
            yield return new WaitForSeconds(.13f);
            LookAt(new Vector3(11.451f, 1.399f, -13.612f));
            Frame.Capture("passage-entry");
            Motor.Warp(new Vector3(.321f, .05f, -10.39f));
            yield return new WaitForSeconds(.13f);
            LookAt(new Vector3(0, 1.496f, -14.892f));
            Frame.Capture("shelter");
        }
    }
}
