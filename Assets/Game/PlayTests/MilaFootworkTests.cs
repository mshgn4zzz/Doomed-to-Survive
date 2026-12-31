using Landing.World;
using NUnit.Framework;
using UnityEngine;

namespace Landing.PlayTests
{
    public class MilaFootworkTests
    {
        private const float Height = 1.77f;
        private readonly MilaFootwork _rig = new MilaFootwork();

        [Test]
        public void HoldTheSoleStillOnTheGroundAsTheBodyTravelsOverIt()
        {
            foreach (float speed in new[] { 1.96f, 2.64f, 3.56f, 4.6f, 7.3f })
            {
                CheckGround(speed, false);
            }

            CheckGround(2.53f, true);
        }

        [Test]
        public void AlternateFeetAndBendBothKneesWithoutStretchingEvenAtFullSprint()
        {
            foreach (float speed in new[] { 1.96f, 2.53f, 3.25f, 4.6f, 7.3f })
            {
                CheckCycle(speed, false);
            }

            CheckCycle(2.53f, true);
        }

        [Test]
        public void KeepTheKneesAndBootsOnTheirOwnSideWhileBackingAwayAndSidestepping()
        {
            ValidateLateralSteps(1.96f, false);
            ValidateLateralSteps(4.26f, false);
            ValidateLateralSteps(7.3f, false);
            ValidateLateralSteps(2.53f, true);
        }

        [Test]
        public void AdvanceFromDistanceAndEaseTheLastPlantedLegWithoutAnExtraFootfall()
        {
            var gait = new MilaGait(null);
            const float Speed = 4.6f;
            gait.Advance(0, Speed * Speed, false, 0);
            Assert.AreEqual(0, gait.Contacts);
            float cycle = gait.Pace.Length;
            for (int i = 0; i < 24; i++)
            {
                gait.Advance(cycle / 8, Speed * Speed, false, cycle / (8 * Speed));
            }

            Assert.AreEqual(6, gait.Contacts);
            Assert.AreEqual(1, gait.Phase, .0001f);
            Assert.AreEqual(1, gait.Pace.Drive);
            gait.Settle(.08f);
            Assert.Greater(gait.Pace.Drive, 0);
            Assert.Less(gait.Pace.Drive, 1);
            gait.Settle(.08f);
            Assert.AreEqual(0, gait.Pace.Drive);
            Assert.AreEqual(6, gait.Contacts);
            Assert.IsFalse(gait.IsFast);
        }

        [Test]
        public void SettleBothShoesInTheStandingAndCrouchingFootprintsWithoutFoldingKneesIntoTheFloor()
        {
            foreach (bool isArmed in new[] { false, true })
            {
                float width = MilaFootwork.StandingSpan;
                if (isArmed)
                {
                    width = MilaFootwork.GuardSpan;
                }

                CheckStoppedFeet(1, width, MilaFootwork.RestDepth, isArmed);
                CheckStoppedFeet(2, width, MilaFootwork.RestDepth, isArmed);
                CheckStoppedFeet(3, MilaFootwork.KneelingSpan * .646f, MilaFootwork.RestDepth * .646f, isArmed);
            }
        }

        private void CheckStoppedFeet(int type, float width, float depth, bool isArmed)
        {
            var stop = new MilaPace(1.67f, 0, 0);
            for (int tick = 0; tick < 16; tick++)
            {
                _rig.Sample(new Vector4(tick * .25f, type, 0, .14f * tick), Height, stop, isArmed);
                Assert.AreEqual(width, _rig.LeftAnkle.x, .0001f);
                Assert.AreEqual(-width, _rig.RightAnkle.x, .0001f);
                Assert.AreEqual(depth, _rig.LeftAnkle.z, .0001f);
                Assert.AreEqual(depth, _rig.RightAnkle.z, .0001f);
                Assert.Greater(_rig.LeftKnee.y, .24f);
                Assert.Greater(_rig.RightKnee.y, .24f);
            }
        }

        private void CheckGround(float speed, bool isLow)
        {
            var gait = new MilaGait(null);
            gait.Advance(0, speed * speed, isLow, 0);
            for (int angle = -180; angle < 180; angle += 15)
            {
                Vector3 travel = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                var motion = gait.GetStride(travel, Vector3.forward, isLow);
                Vector3 planted = Vector3.zero;
                int steady = 0;
                for (int sample = 0; sample <= 36; sample++)
                {
                    float phase = sample / 24f;
                    motion.x = phase;
                    _rig.Sample(motion, Height, gait.Pace);
                    Vector4 ankle = _rig.LeftAnkle;
                    var point = new Vector3(-ankle.x, ankle.y, ankle.z) * Height;
                    point += travel * (phase * gait.Pace.Length * .25f);
                    if (Mathf.Abs(ankle.w) > .00001f)
                    {
                        continue;
                    }

                    if (steady++ == 0)
                    {
                        planted = point;
                    }

                    Assert.Less(Vector3.Distance(planted, point), .001f,
                        $"speed {speed}, direction {angle}, step {phase}, low {isLow}");
                    Assert.AreEqual(.086f, ankle.y, .0001f);
                }

                Assert.GreaterOrEqual(steady, 7);
            }
        }

        private void CheckCycle(float speed, bool isLow)
        {
            var gait = new MilaGait(null);
            gait.Advance(0, speed * speed, isLow, 0);
            Vector4 motion = gait.GetStride(Vector3.forward, Vector3.forward, isLow);
            for (int i = 0; i < 64; i++)
            {
                motion.x = i / 16f;
                _rig.Sample(motion, Height, gait.Pace);
                Vector4 ankle = _rig.LeftAnkle;
                Vector4 knee = _rig.LeftKnee;
                ValidateLimb(_rig.Hips, knee, ankle, 1);
                ValidateLimb(_rig.Hips, _rig.RightKnee, _rig.RightAnkle, -1);
                Assert.Greater(_rig.LeftAnkle.x - _rig.RightAnkle.x, .071f);
                Assert.Greater(_rig.LeftKnee.x - _rig.RightKnee.x, .066f);
                motion.x = Mathf.Repeat(motion.x + 2, 4);
                _rig.Sample(motion, Height, gait.Pace);
                Assert.AreEqual(ankle.z, _rig.RightAnkle.z, .0001f);
                Assert.AreEqual(ankle.y, _rig.RightAnkle.y, .0001f);
                Assert.AreEqual(-ankle.x, _rig.RightAnkle.x, .0001f);
                Assert.AreEqual(-knee.x, _rig.RightKnee.x, .0001f);
                Assert.AreEqual(knee.y, _rig.RightKnee.y, .0001f);
            }
        }

        private void ValidateLateralSteps(float speed, bool isLow)
        {
            var gait = new MilaGait(null);
            gait.Advance(0, speed * speed, isLow, 0);
            for (int angle = -180; angle < 180; angle += 15)
            {
                Vector3 travel = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                var motion = gait.GetStride(travel, Vector3.forward, isLow);
                for (int step = 0; step < 48; step++)
                {
                    motion.x = step / 12f;
                    _rig.Sample(motion, Height, gait.Pace);
                    Assert.Greater(_rig.LeftAnkle.x - _rig.RightAnkle.x, .063f);
                    Assert.Greater(_rig.LeftKnee.x - _rig.RightKnee.x, .064f);
                    ValidateLimb(_rig.Hips, _rig.LeftKnee, _rig.LeftAnkle, 1);
                    ValidateLimb(_rig.Hips, _rig.RightKnee, _rig.RightAnkle, -1);
                }
            }
        }

        private void ValidateLimb(Vector3 hips, Vector3 knee, Vector3 ankle, int side)
        {
            Vector3 socket = hips + Vector3.right * (.054f * side);
            Assert.AreEqual(.219f, Vector3.Distance(socket, knee), .0033f);
            Assert.AreEqual(.215f, Vector3.Distance(knee, ankle), .0033f);
            Assert.Greater(ankle.y, .08f);
            Assert.Greater(knee.y, .058f);
            Assert.Greater(knee.z, (socket.z + ankle.z) * .5f);
        }
    }
}
