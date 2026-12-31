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
        [Timeout(800000)]
        public IEnumerator RecordRoundTrip()
        {
            Motor.Warp(At(0, 2.93f));
            Mila.Actor.Warp(At(-1.54f, 2.37f));
            Orders.Direct(Order.Follow);
            yield return new WaitForSeconds(.16f);
            LookAt(At(0, -3.49f, 1.52f));
            yield return null;
            yield return Record("landing", Visit());
        }

        private Vector3 At(float x, float z, float y = 0)
        {
            return new Vector3(x - 11.45f, .05f + y, z - 15.37f);
        }

        private IEnumerator Visit()
        {
            Mark("Подъезд · Заходим вместе");
            yield return Hold(.55f);
            yield return PanTo(Focus(1.064f), .67f);
            yield return FollowView(.62f);
            yield return Press(Key.Z, .31f);
            yield return GoTo(At(0, -2.17f), .83f, false, .119f, -.65f);
            yield return GoTo(At(1.13f, -2.17f), .73f, false, .106f, -.182f);
            yield return GoTo(At(1.13f, -7.939f), .974f, false, .123f, .92f);
            Assert.That(Motor.Position.y, Is.InRange(1.45f, 1.62f));
            yield return GoTo(At(-1.121f, -7.978f), .69f, false, .134f, -.51f);
            yield return PanTo(At(1.04f, -6.22f, 2.091f), 1.467f);
            yield return FollowView(1.157f, .977f);
            yield return GoTo(At(-1.113f, -2.1f), .93f, false, .119f, .98f);
            Assert.That(Motor.Position.y, Is.InRange(3, 3.158f));
            yield return GoTo(At(4.592f, -2.153f), .95f, false, .133f, -.35f);
            yield return PanTo(At(1.02f, -2.16f, 4.197f), 1.311f);
            yield return WatchFor(() => Mila.Position.y > 2.974f, 6, "No one followed upstairs");
            yield return FollowView(.806f);

            Mark("Квартира · Телевизор и вода со стола");
            yield return GoTo(At(4.548f, -4.13f), .9f, false, .104f, -.23f);
            yield return GoTo(At(4.861f, -5.683f), .39f, false, .137f, -.29f);
            StairLight knob = _rig.Breakers[5];
            yield return PanTo(knob.Mount.position + Vector3.forward * .315f - Vector3.up * .13f, .77f);
            yield return Hold(.6f);
            Assert.AreSame(knob, _use.Focus?.Breaker, GetLabel());
            yield return Press(Key.F, .994f);
            Assert.IsFalse(knob.IsLit);
            yield return GoTo(At(4.19f, -6.781f), .804f, false, .121f, -.437f);
            int before = Session.Mila.Pack.Count(Item.Water);
            yield return PanTo(new Vector3(-8.183f, 4.013f, -23.989f), .696f);
            yield return Hold(.657f);
            Assert.AreEqual(Item.Water, _use.Focus?.Item, GetLabel());
            yield return Press(Key.G, .113f);
            yield return Walk(.3f, Key.S);
            yield return PanTo(At(4.41f, -8.293f, 4.12f), .61f);
            yield return WatchFor(() => Session.Mila.Pack.Count(Item.Water) > before, 9.1f,
                "No water on this floor", 1.07f);
            yield return FollowView(1.39f, 1.16f);
            if (Session.Order != Order.Follow)
            {
                yield return Press(Key.X, .78f);
            }

            Assert.AreEqual(Order.Follow, Session.Order);
            yield return GoTo(At(5.265f, -7.531f), .71f, false, .087f, -.121f);
            yield return GoTo(At(8.048f, -7.619f), .72f, false, .29f, -.418f);
            yield return PanTo(At(8.324f, -3.714f, 4.33f), .897f);
            yield return Hold(.73f);
            yield return GoTo(At(7.965f, -2.141f), .376f, false, .13f, -.239f);
            yield return GoTo(At(10.915f, -2.141f), .88f, false, .125f, -.31f);
            yield return PanTo(At(8.473f, -2.493f, 4.457f), 1.277f);
            yield return WatchFor(() => Mila.Position.x > -2.82f && Mila.Position.y > 2.937f, 6, "Lost on the way");
            yield return FollowView(.827f, 1.23f);

            Mark("Карта второго этажа · Другая лестница");
            var chart = Scope.Resolve<ChartPresenter>();
            yield return Press(Key.M, 2.49f);
            Assert.AreEqual(1, chart.Sheet.Level);
            Assert.GreaterOrEqual(chart.Sheet.Notes.Count, 3);
            yield return Press(Key.M, .46f);
            yield return GoTo(At(10.915f, -7.93f), .879f, false, .111f, -2.31f);
            Assert.That(Motor.Position.y, Is.InRange(1.442f, 1.62f));
            yield return GoTo(At(13.137f, -7.93f), .825f, false, .126f, -.446f);
            yield return GoTo(At(13.137f, -2.161f), .804f, false, .134f, -2.09f);
            Assert.That(Motor.Position.y, Is.InRange(-.1f, .108f));
            yield return PanTo(At(13.39f, -5.9f, 2.227f), 1.274f);
            yield return FollowView(1.16f);
            Mark("Сквозной проход обратно на полигон");
            yield return GoTo(At(.013f, -2.136f), .879f, true, .328f, -.667f);
            yield return GoTo(At(.016f, 1.842f), .83f, false, .123f, -.357f);
            yield return PanTo(At(0, -1.407f, 1.398f), 1.397f);
            yield return WatchFor(() => Mila.Position.z > -16.8f, 6, "Left her behind", 1.12f);
            yield return FollowView(1.11f, 1.09f);
            Assert.IsTrue(Motor.IsGrounded);
            yield return Press(Key.M, 2.16f);
            Assert.AreEqual(0, chart.Sheet.Level);
            yield return Press(Key.M, .82f);
            yield return FollowView(1.38f);
        }
    }
}
