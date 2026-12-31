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
    public class OrbitTests : LiveRun
    {
        [UnityTest]
        public IEnumerator StrafeAroundTheGuardWithoutMovingHerFeet()
        {
            yield return CircleGuard(false);
        }

        [UnityTest]
        public IEnumerator SprintAroundMilaInTheOppositeDirectionWithoutTriggeringFootsteps()
        {
            yield return CircleGuard(true);
        }

        private IEnumerator CircleGuard(bool isRunning)
        {
            Vector3 spot = new Vector3(0, .046f, -8);
            const float Radius = 2.29f;
            Mila.Actor.Warp(spot);
            Motor.Warp(spot + Vector3.back * Radius);
            Orders.Direct(Order.Hold);
            yield return new WaitForSeconds(.314f);
            Vector3 point = Mila.Position;
            var options = Scope.Resolve<FieldOptions>();
            var ink = Mila.Actor.Ink;
            Vector3 forward = ink.Heading;
            int steps = Mila.Footfalls;
            float rotation = 0;
            float sign = 1;
            float offset = 0;
            float lead = 1.53f;
            string label = "orbit";
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";

            if (isRunning)
            {
                sign = -1;
                offset = -45;
                lead = 2.68f;
                label = "sprint";
                Devices.Keys(Key.A, Key.W, Key.LeftShift);
            }
            else
            {
                Devices.Keys(Key.D);
            }

            Vector3 target = Quaternion.Euler(0, offset, 0) * (point - Motor.Position);
            LookAt(Motor.Position + target + Vector3.up * .875f);
            float yaw = Sight.Yaw;

            for (int tick = 0; tick < 249 && rotation < 376; tick++)
            {
                Vector3 toMila = point - Motor.Position;
                float course = Quaternion.LookRotation(toMila).eulerAngles.y;
                float inward = Mathf.Clamp((toMila.magnitude - Radius) * 58, -16, 16);
                float horizontal = Mathf.DeltaAngle(Sight.Yaw, course + offset - sign * (inward + lead));
                Devices.Aim(false, false, horizontal / options.Sensitivity);
                yield return null;
                Assert.IsTrue(Mila.Poses.IsRaised, ink.Current);
                Assert.Less(Vector3.Distance(Mila.Position, point), .019f);
                Assert.AreEqual(Radius, Vector3.Distance(Motor.Position, point), .082f);
                Assert.Less(Vector3.Angle(ink.Heading, forward), .1f);
                Drawing.CheckPose(ink.Current);
                CollectionAssert.Contains(ink.Views.Pistol, ink.Current);
                Assert.AreEqual(Vector4.zero, ink.Stride, ink.Current);
                Assert.AreEqual(Vector3.zero, ink.Pivot.localPosition, ink.Current);
                Assert.AreEqual(steps, Mila.Footfalls);
                Assert.AreEqual(isRunning, Motor.IsRunning);
                rotation += sign * Mathf.DeltaAngle(Sight.Yaw, yaw);
                yaw = Sight.Yaw;
                if (isSeries)
                {
                    Frame.Capture($"{label}-{tick:D3}", 1280, 720);
                }
            }

            Devices.Keys();
            Devices.Aim(false, false);
            Assert.Greater(rotation, 360f);
        }
    }
}
