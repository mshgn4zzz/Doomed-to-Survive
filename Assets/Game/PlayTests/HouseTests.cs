using System.Collections;
using Landing.Behaviour;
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
    public class HouseTests : LiveRun
    {
        private readonly Vector3 _gate = new Vector3(-11.45f, .05f, -15.37f);

        [UnityTest]
        public IEnumerator ConnectTheYardToBothLandingsAndTheApartment()
        {
            var floor = Scope.Resolve<WalkSurface>();
            Vector3 outside = GetSpot(0, 0, 2.19f);
            Vector3[] places =
            {
                GetSpot(1, 0, -2.35f), GetSpot(.25f, 1.53f, -7.89f), GetSpot(-1, 3.06f, -2),
                GetSpot(4.53f, 3.06f, -2), GetSpot(4.79f, 3.06f, -6.21f), GetSpot(8, 3.06f, -7.41f),
                GetSpot(8.27f, 3.06f, -2), GetSpot(10.98f, 3.06f, -2), GetSpot(12, 1.53f, -7.83f),
                GetSpot(13, 0, -2), GetSpot(6, 0, -2.17f)
            };

            foreach (Vector3 spot in places)
            {
                Assert.IsTrue(floor.TryFind(spot, out Vector3 sample, .39f), "No walk surface at " + spot);
                Assert.IsTrue(floor.CanReach(outside, sample), "Disconnected " + spot);
                Assert.That(Mathf.Abs(sample.y - spot.y), Is.LessThan(.24f));
            }

            Assert.IsFalse(floor.HasView(GetSpot(6, 1.44f, -2), GetSpot(6, 4.68f, -2)));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClimbIntoTheFlatAndReturnThroughTheOtherEntrance()
        {
            Motor.Warp(GetSpot(0, 0, 2.93f));
            Mila.Actor.Warp(GetSpot(-1.54f, 0, 2.37f));
            Orders.Direct(Order.Follow);
            yield return new WaitForSeconds(.16f);
            LookAt(GetSpot(0, 1.52f, -3.49f));
            yield return null;
            Frame.Capture("entrance");
            yield return WalkTo(0, -2.17f);
            yield return WalkTo(1.13f, -2.17f);
            LookAt(GetSpot(.115f, 2.312f, -7.622f));
            yield return null;
            Frame.Capture("stairwell");
            yield return WalkTo(1.13f, -7.939f);
            Assert.That(Motor.Position.y, Is.InRange(1.45f, 1.62f));
            yield return WalkTo(-1.121f, -7.978f);
            LookAt(GetSpot(-.57f, 3.731f, -1.65f));
            yield return null;
            Frame.Capture("half-flight");
            yield return WalkTo(-1.113f, -2.1f);
            Assert.That(Motor.Position.y, Is.InRange(3, 3.158f));
            LookAt(GetSpot(4, 4.52f, -2.17f));
            yield return null;
            Frame.Capture("upper");
            yield return WalkTo(4.592f, -2.153f);
            yield return AwaitCondition(() => Mila.Position.y > 2.974f, 6, "Mila failed to use the west stairs");
            LookAt(GetSpot(4.51f, 4.43f, -6.46f));
            yield return null;
            Frame.Capture("flat");
            yield return WalkTo(4.548f, -4.13f);
            LookAt(GetSpot(5.545f, 4.139f, -6.619f));
            yield return null;
            Frame.Capture("television");
            yield return WalkTo(4.707f, -7.531f);
            yield return WalkTo(8.048f, -7.619f);
            LookAt(GetSpot(8.324f, 4.33f, -3.714f));
            yield return null;
            Frame.Capture("bedroom");
            yield return WalkTo(7.965f, -2.141f);
            yield return WalkTo(10.915f, -2.141f);
            yield return AwaitCondition(() => Mila.Position.x > -2.82f && Mila.Position.y > 2.937f, 6, "Mila lost us");
            LookAt(GetSpot(8.473f, 4.493f, -2.493f));
            yield return null;
            Frame.Capture("ninety-nine");
            var chart = Scope.Resolve<ChartPresenter>();
            yield return Tap(Key.M);
            yield return AwaitCondition(() => chart.Fraction == 1, 1, "Map did not open on the upper landing");
            Assert.AreEqual(1, chart.Sheet.Level);
            Assert.GreaterOrEqual(chart.Sheet.Notes.Count, 3);
            Frame.Capture("map-flat");
            yield return Tap(Key.M);
            yield return AwaitCondition(() => chart.IsVisible == false, 1, "Map did not fold before descent");
            yield return WalkTo(10.915f, -7.93f);
            Assert.That(Motor.Position.y, Is.InRange(1.442f, 1.62f));
            yield return WalkTo(13.137f, -7.93f);
            yield return WalkTo(13.137f, -2.161f);
            Assert.That(Motor.Position.y, Is.InRange(-.1f, .108f));
            LookAt(GetSpot(2.435f, 1.477f, -2.136f));
            yield return null;
            Frame.Capture("crossing");
            yield return WalkTo(.013f, -2.136f);
            yield return WalkTo(.016f, 1.842f);
            yield return AwaitCondition(() => Mila.Position.z > -16.8f, 6, "Mila stayed inside the block");
            Assert.IsTrue(Motor.IsGrounded);
            yield return Tap(Key.M);
            yield return AwaitCondition(() => chart.Fraction == 1, 1, "Map did not open in the yard");
            Assert.AreEqual(0, chart.Sheet.Level);
            Frame.Capture("map-corridor");
        }

        [UnityTest]
        public IEnumerator ReachEveryAmbushFromTheYard()
        {
            var floor = Scope.Resolve<WalkSurface>();
            var rig = Scope.Resolve<FieldRig>();
            Assert.AreEqual(3, rig.Areas.Count);

            foreach (EncounterArea area in rig.Areas)
            {
                Assert.GreaterOrEqual(area.Points.Count, 5);

                foreach (Transform point in area.Points)
                {
                    Assert.IsTrue(floor.TryFind(point.position, out Vector3 sample, .34f),
                        "Missing floor in " + area.Title + " at " + point.position);
                    Assert.IsTrue(floor.CanReach(Motor.Position, sample), "No path to " + point.position);
                }
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator HuntFromAnAdjacentRoomOnTheUpperFloor()
        {
            PrepareArena();
            Motor.Warp(GetSpot(3.994f, 3.07f, -2.186f));
            yield return new WaitForSeconds(.14f);
            Threat attacker = Enemies.Spawn(Breed.Porter);
            Assert.That(attacker.Position.y, Is.InRange(3, 3.18f));
            Assert.Greater(Vector3.Distance(attacker.Position, Motor.Position), 4);
            yield return AwaitCondition(() => attacker.Mind.Pending != AttackKind.None, 7.5f,
                "The porter failed to track the player into the flat");
            LookAt(attacker.GetEyes());
            yield return null;
            Frame.Capture("unexpected");
            yield return AwaitCondition(() => Session.Player.Body.Health < 100, 8,
                "The porter failed to get around the television");
        }

        [UnityTest]
        public IEnumerator ConfrontTwoLocalEnemiesInTheUnderpass()
        {
            PrepareArena();
            Motor.Warp(new Vector3(15.393f, .059f, -6.784f));
            yield return new WaitForSeconds(.17f);
            Threat carrier = Enemies.Spawn(Breed.Porter);
            Threat speaker = Enemies.Spawn(Breed.Announcer);

            foreach (Threat enemy in Enemies.Threats)
            {
                Assert.Less(enemy.Position.z, -9);
                Assert.Greater(Vector3.Distance(enemy.Position, Motor.Position), 4);
            }

            Assert.Greater(Vector3.Distance(carrier.Position, speaker.Position), 1.64f);
            yield return AwaitCondition(() => speaker.Mind.IsCalling(), 4, "No ranged threat in the passage");
            LookAt(speaker.GetWeakPoint());
            yield return null;
            Frame.Capture("dark-voice");
        }

        [UnityTest]
        public IEnumerator CheckTheThreeCircuitsAtTheirActualWallSwitches()
        {
            var rig = Scope.Resolve<FieldRig>();
            var interaction = Scope.Resolve<FieldInteraction>();
            Orders.Direct(Order.Hold);
            Assert.AreEqual(6, rig.Breakers.Count);
            Vector3[] stops =
            {
                GetSpot(-.984f, 0, -1.79f),
                GetSpot(1.32f, 3.06f, -1.926f),
                GetSpot(3.233f, 3.06f, -1.731f)
            };

            for (int i = 0; i < stops.Length; i++)
            {
                StairLight lamp = rig.Breakers[2 + i];
                Motor.Warp(stops[i]);
                yield return new WaitForSeconds(.19f);
                LookAt(lamp.Mount.position);
                yield return null;
                Frame.Capture("breaker-" + i);
                Assert.AreSame(lamp, interaction.Focus?.Breaker, "No focus at " + lamp.Mount.position);
                yield return Tap(Key.F);
                Assert.IsFalse(lamp.IsLit);
            }

            Assert.IsTrue(rig.Breakers[1].IsLit);
            yield return Tap(Key.F8);

            foreach (StairLight lamp in rig.Breakers)
            {
                Assert.IsTrue(lamp.IsLit);
            }
        }

        [UnityTest]
        public IEnumerator ScavengeOnTheCorrectStoreyWithoutAnOrder()
        {
            var floor = Scope.Resolve<WalkSurface>();
            Motor.Warp(GetSpot(4.541f, 3.08f, -4.274f));
            Mila.Actor.Warp(GetSpot(4.894f, 3.08f, -7.733f));
            Vector3 from = Mila.Position;
            Assert.IsTrue(floor.TryFind(GetSpot(4.501f, 0, -2.13f), out Vector3 under, .36f));
            Assert.IsTrue(floor.TryMeasure(from, under, out float route));
            Assert.Greater(route, 16);
            int before = Session.Mila.Pack.Count(Item.Water);
            Assert.AreEqual(Order.Explore, Session.Order);
            yield return AwaitCondition(() => Session.Mila.Pack.Count(Item.Water) > before,
                11.6f, "Did not search the table for water");
            Assert.That(Mila.Position.y, Is.InRange(3, 3.2f));
            Assert.AreEqual(Order.Explore, Session.Order);
        }

        [UnityTest]
        public IEnumerator LetTheTelevisionDrawAPatrollingMonster()
        {
            PrepareArena();
            var rig = Scope.Resolve<FieldRig>();
            var focus = Scope.Resolve<FieldInteraction>();
            StairLight knob = rig.Breakers[5];
            Motor.Warp(GetSpot(4.861f, 3.073f, -5.683f));
            yield return new WaitForSeconds(.14f);
            LookAt(knob.Mount.position + Vector3.forward * .315f - Vector3.up * .13f);
            yield return null;
            Assert.IsTrue(knob.IsReceiver);
            Assert.AreSame(knob, focus.Focus?.Breaker);
            Assert.IsTrue(knob.IsLit);
            Frame.Capture("white-noise");
            yield return Tap(Key.F);
            Assert.IsFalse(knob.IsLit);
            Assert.IsTrue(rig.Breakers[4].IsLit);
            yield return new WaitForSeconds(.174f);
            var hands = Scope.Resolve<PaperHands>();
            Vector3 pinch = hands.Camera.WorldToViewportPoint(hands.Equipment.Contact);
            Vector3 control = rig.Camera.WorldToViewportPoint(knob.Lever.position);
            Assert.Less(Vector2.Distance(pinch, control), .008f, $"{pinch} / {control}");
            Frame.Capture("tuned-out");
            yield return new WaitForSeconds(.285f);
            Threat threat = Enemies.Spawn(Breed.Porter);
            threat.Actor.Warp(GetSpot(7.936f, 3.079f, -6.117f));
            yield return Tap(Key.F);
            Assert.IsTrue(knob.IsLit);
            yield return null;
            Assert.AreEqual(Tactic.CheckNoise, threat.Mind.State);
            Assert.Less(Vector3.Distance(threat.LastSeen, knob.Mount.position), .4f);
        }

        [UnityTest]
        public IEnumerator RetrieveWaterFromTheTableInTheFlat()
        {
            var interaction = Scope.Resolve<FieldInteraction>();
            Vector3 spot = GetSpot(4.69f, 3.07f, -8.245f);
            Motor.Warp(spot);
            Mila.Actor.Warp(GetSpot(5.42f, 3.076f, -5.36f));
            Orders.Direct(Order.Hold);
            int before = Session.Mila.Pack.Count(Item.Water);
            yield return new WaitForSeconds(.24f);
            LookAt(new Vector3(-8.183f, 4.013f, -23.989f));
            yield return null;
            Assert.AreEqual(Item.Water, interaction.Focus?.Item);
            Frame.Capture("last-breakfast");
            yield return Tap(Key.G);
            Assert.That(Orders.Approach.y, Is.InRange(3, 3.2f));
            yield return AwaitCondition(() => Session.Mila.Pack.Count(Item.Water) > before,
                8.5f, "Mila failed to collect water on the upper floor");
            Assert.That(Mila.Position.y, Is.InRange(3, 3.2f));
        }

        private Vector3 GetSpot(float x, float height, float z)
        {
            return _gate + new Vector3(x, height, z);
        }

        private IEnumerator WalkTo(float x, float z)
        {
            float deadline = Time.unscaledTime + 6;
            Vector3 goal = GetSpot(x, 0, z);
            goal.y = Sight.Eye.position.y;
            LookAt(goal);
            Devices.Keys(Key.W);

            while (Time.unscaledTime < deadline)
            {
                Vector3 offset = Vector3.ProjectOnPlane(goal - Motor.Position, Vector3.up);

                if (offset.magnitude < .158f)
                {
                    break;
                }

                LookAt(Motor.Position + offset + Vector3.up * Motor.EyeHeight);
                yield return null;
            }

            Devices.Keys();
            yield return new WaitForSeconds(.22f);
            Vector3 remaining = Vector3.ProjectOnPlane(goal - Motor.Position, Vector3.up);
            Assert.Less(remaining.magnitude, .35f, $"Blocked at {Motor.Position} heading toward {goal}");
        }
    }
}
