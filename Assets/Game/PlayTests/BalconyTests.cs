using System.Collections;
using Landing.Behaviour;
using Landing.Presentation;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class BalconyTests : LiveRun
    {
        [UnityTest]
        public IEnumerator CrossBothThresholdsWithMilaAndKeepTheRailingSolid()
        {
            var floor = Scope.Resolve<WalkSurface>();
            var west = new Vector3(7.46f, .05f, -13.74f);
            var middle = new Vector3(10.64f, .05f, -18.4f);
            var east = new Vector3(14.02f, .05f, -13.66f);
            Assert.IsTrue(floor.CanReach(west, middle), "West entrance sealed on the navigation surface");
            Assert.IsTrue(floor.CanReach(middle, east), "East entrance sealed on the navigation surface");
            Motor.Warp(west);
            Mila.Actor.Warp(west + Vector3.left * 1.43f);
            Orders.Direct(Order.Follow);
            yield return new WaitForSeconds(.16f);
            LookAt(new Vector3(7.46f, 1.51f, -19.25f));
            yield return null;
            Frame.Capture("balcony-way");
            Devices.Keys(Key.W);
            yield return new WaitForSeconds(1.7f);
            Devices.Keys();
            Assert.That(Motor.Position.z, Is.InRange(-19.42f, -18.88f));
            Assert.IsTrue(Motor.IsGrounded);
            Frame.Capture("abyss");
            Devices.Keys(Key.LeftAlt);
            yield return null;
            yield return null;
            Assert.IsFalse(Scope.Resolve<FieldPresenter>().IsVisible);
            Frame.Capture("shaft");
            LookAt(new Vector3(8.691f, -11.04f, -26.519f));
            yield return null;
            Frame.Capture("depth");
            Devices.Keys();
            LookAt(new Vector3(14.062f, 1.465f, -17.58f));
            yield return null;
            Devices.Keys(Key.W);
            yield return new WaitForSeconds(1.41f);
            Devices.Keys();
            yield return new WaitForSeconds(.17f);
            Assert.Greater(Motor.Position.x, 12.12f);
            Assert.Less(Motor.Position.z, -16.88f);
            LookAt(new Vector3(8.97f, 1.426f, -16.54f));
            yield return AwaitCondition(() => Mila.Position.z < -16.05f, 4, "Mila could not reach the balcony");
            Frame.Capture("balcony-return");
            LookAt(new Vector3(14.02f, 1.64f, -15.44f));
            yield return null;
            Devices.Keys(Key.W);
            yield return new WaitForSeconds(1.09f);
            Devices.Keys();
            yield return new WaitForSeconds(.1f);
            Assert.Greater(Motor.Position.z, -14.88f);
            Assert.IsTrue(Scope.Resolve<FieldPresenter>().IsVisible);
            Frame.Capture("return-landing");
        }

        [UnityTest]
        public IEnumerator ControlTheBalconyAndTheLandingIndependently()
        {
            var rig = Scope.Resolve<FieldRig>();
            StairLight passage = rig.Breakers[0];
            StairLight balcony = rig.Breakers[1];
            var interaction = Scope.Resolve<FieldInteraction>();
            Motor.Warp(new Vector3(11.25f, .05f, -17.284f));
            Mila.Actor.Warp(new Vector3(8.721f, .05f, -17.879f));
            Orders.Direct(Order.Hold);
            yield return new WaitForSeconds(.3f);
            LookAt(balcony.Mount.position);
            yield return null;
            Assert.AreSame(balcony, interaction.Focus?.Breaker);
            Assert.IsTrue(balcony.IsLit);
            Frame.Capture("balcony-switch");
            yield return Tap(Key.F);
            Assert.IsFalse(balcony.IsLit);
            Assert.IsTrue(passage.IsLit);
            LookAt(new Vector3(8.65f, 1.18f, -17.439f));
            yield return new WaitForSeconds(.54f);
            Frame.Capture("balcony-dark");
            Devices.Keys(Key.LeftAlt);
            yield return null;
            yield return null;
            Frame.Capture("unlit");
            Devices.Keys();
            LookAt(balcony.Mount.position);
            yield return null;
            yield return Tap(Key.F);
            Assert.IsTrue(balcony.IsLit);
            LookAt(new Vector3(8.65f, 1.18f, -17.439f));
            yield return new WaitForSeconds(.61f);
            Frame.Capture("balcony-lit");
            Devices.Keys(Key.LeftAlt);
            yield return null;
            yield return null;
            Frame.Capture("lamp");
            Devices.Keys();
            Motor.Warp(new Vector3(12.81f, .05f, -18.42f));
            yield return new WaitForSeconds(.52f);
            LookAt(new Vector3(8.699f, 1.21f, -17.28f));
            yield return null;
            Frame.Capture("evening-repeat");
        }
    }
}
