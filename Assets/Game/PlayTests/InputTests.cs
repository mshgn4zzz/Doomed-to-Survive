using System.Collections;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public class InputTests : LiveRun
    {
        [UnityTest]
        public IEnumerator DriveThroughVirtualKeyboardAndMouse()
        {
            Vector3 initial = Motor.Position;
            Devices.Keys(Key.W, Key.LeftShift);
            yield return new WaitForSeconds(.58f);
            Assert.IsTrue(Motor.IsRunning);
            Assert.Greater(Motor.Position.z, initial.z + 2.4f);
            Assert.Less(Session.Player.Body.Stamina, 98);
            Devices.Keys(Key.Space);
            yield return null;
            Devices.Keys();
            yield return new WaitForSeconds(.16f);
            Assert.Greater(Motor.Position.y, .52f);
            yield return new WaitForSeconds(.62f);
            Assert.IsTrue(Motor.IsGrounded);
            Devices.Keys(Key.LeftCtrl, Key.E);
            yield return new WaitForSeconds(.38f);
            Assert.IsTrue(Motor.IsDucked);
            Assert.Greater(Motor.Lean, .85f);
            Assert.Less(Motor.EyeHeight, 1.17f);
            Frame.Capture("lean");
            Devices.Keys();
            Devices.Aim(false, false, 82, 15);
            yield return new WaitForSeconds(.26f);
            Assert.Greater(Sight.Yaw, 5);
            Assert.Less(Sight.Pitch, 3.5f);
            yield return Tap(Key.T);
            Assert.IsTrue(Session.PlayerUse.IsActive);
            Assert.IsFalse(Session.IsLampOn);
            yield return AwaitCondition(() => Session.PlayerUse.IsActive == false, 2, "Flashlight stalled");
            Assert.IsTrue(Session.IsLampOn);
            yield return Tap(Key.X);
            Assert.AreEqual(Order.Follow, Session.Order);
            yield return Tap(Key.B);
            Assert.IsTrue(Session.IsHoldingFire);
            yield return Tap(Key.Digit2);
            yield return WaitUntilReady();
            Assert.AreEqual(WeaponId.Carbine, Session.Arms.Current.Id);
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.32f);
            Assert.Greater(Sight.Aim, .98f);
            Frame.Capture("ads");
            Devices.Aim(true, true);
            yield return new WaitForSeconds(.49f);
            Devices.Aim(false, true);
            yield return null;
            int loaded = Session.Arms.Current.Loaded;
            Assert.LessOrEqual(loaded, 26);
            Assert.GreaterOrEqual(loaded, 23);
            yield return new WaitForSeconds(.16f);
            Assert.AreEqual(loaded, Session.Arms.Current.Loaded);
            Devices.Aim(false, false);
            yield return Tap(Key.R);
            Assert.AreEqual(WeaponMotion.Reload, Session.Arms.Action);
            yield return new WaitForSeconds(.76f);
            Frame.Capture("reload");
            yield return WaitUntilReady();
            Assert.AreEqual(30, Session.Arms.Current.Loaded);
        }

        [UnityTest]
        public IEnumerator PauseRespondsToRealPointerAndSuppressesCombatInput()
        {
            yield return Tap(Key.Tab);
            Assert.AreEqual(BookPage.Supplies, Book.Current);
            Assert.AreEqual(0, Time.timeScale);
            yield return new WaitForSecondsRealtime(.29f);
            yield return TapButton(BookAction.Page, (int)BookPage.Partner);
            Assert.AreEqual(BookPage.Partner, Book.Current);
            yield return new WaitForSecondsRealtime(.27f);
            yield return TapButton(BookAction.Order, (int)Order.Follow);
            Assert.AreEqual(Order.Follow, Session.Order);
            Assert.AreEqual(BookPage.Closed, Book.Current);
            yield return new WaitForSeconds(.16f);
            Assert.AreEqual(8, Session.Arms.Current.Loaded);
            Assert.AreEqual(1, Time.timeScale);
            yield return Tap(Key.F1);
            Assert.AreEqual(BookPage.Exercises, Book.Current);
            yield return Tap(Key.F5);
            Assert.AreEqual(1, Enemies.Alive);
            yield return new WaitForSeconds(.15f);
            yield return Tap(Key.F8);
            Assert.AreEqual(0, Enemies.Alive);
        }

        [UnityTest]
        public IEnumerator FitThroughLowCeilingAndClimbSteps()
        {
            Motor.Warp(new Vector3(13.65f, .09f, .4f));
            Devices.Keys(Key.W);
            yield return new WaitForSeconds(.62f);
            Assert.Less(Motor.Position.z, 1.4f);
            Devices.Keys(Key.W, Key.LeftCtrl);
            yield return AwaitCondition(ReachedMiddle, 5, "Did not enter low passage");
            float start = Motor.Position.z;
            yield return new WaitForSeconds(.25f);
            Assert.Greater(Motor.Position.z - start, .46f);
            Devices.Keys(Key.W);
            yield return new WaitForSeconds(.45f);
            Assert.IsTrue(Motor.IsDucked);
            yield return AwaitCondition(LeftPassage, 5, "Did not leave low passage");
            Assert.IsFalse(Motor.IsDucked);
            Assert.Greater(Motor.Position.z, 6);
            Devices.Keys();
            Motor.Warp(new Vector3(8.65f, .09f, -.61f));
            Devices.Keys(Key.W);
            yield return new WaitForSeconds(1.29f);
            Assert.Greater(Motor.Position.y, 1.56f);
            Frame.Capture("course");
        }

        private bool ReachedMiddle()
        {
            return Motor.Position.z > 3.25f;
        }

        private bool LeftPassage()
        {
            return Motor.Position.z > 6 && Motor.IsDucked == false;
        }

        private IEnumerator TapButton(BookAction action, int index)
        {
            var buttons = Object.FindObjectsByType<MenuTap>();

            foreach (MenuTap button in buttons)
            {
                if (button.Request != action || button.Index != index)
                {
                    continue;
                }

                Vector2 point = RectTransformUtility.WorldToScreenPoint(null, button.Anchor.position);
                Devices.Point(point, false);
                yield return null;
                Devices.Point(point, true);
                yield return null;
                Devices.Point(point, false);
                yield return null;
                yield return null;
                yield break;
            }

            Assert.Fail("Button not found: " + action);
        }
    }
}
