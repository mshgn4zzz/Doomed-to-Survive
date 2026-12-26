using System.Collections;
using Landing.Combat;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class ControllerTests : LiveRun
    {
        [UnityTest]
        public IEnumerator ClimbEachRiserThenJumpFromTheLanding()
        {
            PrepareArena();
            Motor.Warp(new Vector3(8.65f, .05f, -.67f));
            Devices.Keys(Key.W, Key.LeftShift);
            yield return new WaitForSeconds(.79f);
            Devices.Keys();
            yield return new WaitForSeconds(.29f);
            Assert.IsTrue(Motor.IsGrounded);
            Assert.That(Motor.Position.z, Is.InRange(4f, 5.57f));
            Assert.Greater(Motor.Position.y, 1.65f);
            Frame.Capture("stairs");
            Devices.Keys(Key.W, Key.LeftShift, Key.Space);
            yield return null;
            Devices.Keys(Key.W, Key.LeftShift);
            yield return new WaitForSeconds(.28f);
            Assert.Greater(Motor.Position.y, 2.44f);
            yield return new WaitForSeconds(.29f);
            Devices.Keys();
            yield return new WaitForSeconds(.27f);
            Assert.Greater(Motor.Position.z, 7);
            Assert.IsTrue(Motor.IsGrounded);
        }

        [UnityTest]
        public IEnumerator AbsorbStairStepsAndSettleAtNormalEyeLevel()
        {
            PrepareArena();
            Motor.Warp(new Vector3(8.65f, .05f, -.67f));
            yield return null;
            yield return null;
            float last = Sight.Eye.position.y;
            float peak = 0;
            Devices.Keys(Key.W, Key.LeftShift);

            for (int i = 0; i < 47; i++)
            {
                yield return null;
                peak = Mathf.Max(peak, Sight.Eye.position.y - last);
                last = Sight.Eye.position.y;
            }

            Devices.Keys();
            yield return new WaitForSeconds(.46f);
            Assert.Greater(Motor.Position.y, 1.65f);
            Assert.Less(peak, .112f);
            Assert.AreEqual(1.666f, Motor.EyeHeight, .012f);
        }

        [UnityTest]
        public IEnumerator StopSpendingSprintStaminaWhenTheWallBlocksMotion()
        {
            PrepareArena();
            Motor.Warp(new Vector3(13.65f, .05f, .38f));
            Devices.Keys(Key.W, Key.LeftShift);
            yield return new WaitForSeconds(.46f);
            Assert.Less(Motor.Position.z, 1.5f);
            float stamina = Session.Player.Body.Stamina;
            yield return new WaitForSeconds(.73f);
            Assert.IsFalse(Motor.IsRunning);
            Assert.GreaterOrEqual(Session.Player.Body.Stamina, stamina - .02f);
        }

        [UnityTest]
        public IEnumerator RefuseToStandOrJumpBeforeClearingTheLowCeiling()
        {
            PrepareArena();
            Motor.Warp(new Vector3(13.65f, .05f, .38f));
            Devices.Keys(Key.W);
            yield return new WaitForSeconds(.55f);
            Assert.Less(Motor.Position.z, 1.35f);
            Devices.Keys(Key.W, Key.LeftCtrl);
            yield return new WaitForSeconds(1.17f);
            Assert.That(Motor.Position.z, Is.InRange(2.4f, 4.3f));
            Devices.Keys(Key.Space);
            yield return new WaitForSeconds(.27f);
            Assert.IsTrue(Motor.IsGrounded);
            Assert.IsTrue(Motor.IsDucked);
            Assert.Less(Sight.Eye.position.y, 1.26f);
            Frame.Capture("tunnel");
            Devices.Keys(Key.W);
            yield return new WaitForSeconds(1.74f);
            Devices.Keys();
            yield return new WaitForSeconds(.36f);
            Assert.Greater(Motor.Position.z, 6);
            Assert.IsFalse(Motor.IsDucked);
            Assert.Greater(Motor.EyeHeight, 1.53f);
        }

        [UnityTest]
        public IEnumerator BlockLeaningThroughWallsAndReleaseWhenClear()
        {
            PrepareArena();
            Motor.Warp(new Vector3(5.33f, .05f, .46f));
            Devices.Keys(Key.E);
            yield return new WaitForSeconds(.46f);
            Assert.Less(Motor.Lean, .61f);
            Assert.Less(Sight.Eye.position.x, 5.63f);
            Assert.IsFalse(Physics.CheckSphere(Sight.Eye.position, .046f, FieldRig.BuildingMask));
            Devices.Keys(Key.Q);
            yield return new WaitForSeconds(.41f);
            Assert.Less(Motor.Lean, -.96f);
            Assert.Less(Sight.Eye.position.x, 5.01f);
            Devices.Keys();
            yield return new WaitForSeconds(.46f);
            Assert.Less(Mathf.Abs(Motor.Lean), .01f);
        }

        [UnityTest]
        public IEnumerator PreserveTheRecoilPatternAcrossCameraComfortSettings()
        {
            PrepareArena();
            var options = Scope.Resolve<FieldOptions>();
            Weapon weapon = Session.Arms.Kit.Get(WeaponId.Carbine);
            options.ChangeShake(15);
            Sight.Fire(weapon.GetKick(4), 1.21f);
            Quaternion bore = Sight.Bore;
            Quaternion shaken = Sight.Eye.rotation;
            options.ChangeShake(-15);
            Sight.ResetView();
            Sight.Fire(weapon.GetKick(4), 1.21f);
            Assert.Less(Quaternion.Angle(bore, Sight.Bore), .04f);
            Assert.Less(Quaternion.Angle(Sight.Eye.rotation, Sight.Bore), .04f);
            Assert.Greater(Quaternion.Angle(shaken, Sight.Eye.rotation), .08f);
            yield return new WaitForSeconds(.93f);
            Assert.Less(Quaternion.Angle(Sight.Bore, Quaternion.Euler(Sight.Pitch, Sight.Yaw, 0)), .09f);
        }
    }
}
