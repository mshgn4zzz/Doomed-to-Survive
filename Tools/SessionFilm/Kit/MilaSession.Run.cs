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
        public IEnumerator RecordHoldTheYard()
        {
            yield return Record("evacuation", StayTogether());
        }

        private IEnumerator StayTogether()
        {
            Mark("Карабин со стойки");
            yield return Hold(.47f);
            yield return Press(Key.Z, .31f);
            yield return PanTo(new Vector3(-4.076f, 1.307f, -7.75f), .89f);
            yield return Walk(.481f, Key.W);
            Vector3 rifle = new Vector3(-4.076f, 1.307f, -7.75f);
            yield return PanTo(rifle, .45f);
            yield return Hold(.65f);
            Assert.IsTrue(_use.CanRequestSupply(), "No rack · " + _use.Prompt + GetLabel());
            yield return Press(Key.G, .23f);
            Assert.IsNotNull(Orders.Request);
            Assert.AreEqual(Station.Weapon, Orders.Request.Station);
            yield return PanTo(Focus(1.03f), .58f);
            yield return WatchFor(() => Session.PartnerArms.IsCarbineAvailable, 6, "No rifle", 1.08f);
            yield return FollowView(.63f, 1.08f);
            yield return Press(Key.X, .35f);
            yield return FollowView(.54f, 1.16f);
            yield return Press(Key.Digit2, .47f);
            yield return GoTo(_rig.Spawn, .84f, false, .11f);
            Vector3 post = new Vector3(-1.64f, 0, -5.81f);
            yield return PanTo(post, .94f);
            yield return Press(Key.G, .52f);
            Assert.IsTrue(Orders.IsHeading || Session.Order == Order.Hold, GetLabel());
            yield return WatchFor(() => Orders.IsHeading == false, 5, "Post inaccessible", 1.085f);
            yield return FollowView(.64f, 1.12f);
            yield return PanTo(new Vector3(-1.3f, 1.23f, 2.45f), .66f);
            Mark("Самострой · Первая волна");
            yield return Press(Key.F11, .38f);
            Assert.IsTrue(_trial.IsActive());
            int wave = _trial.Wave;
            int transition = _tick;
            int sinceContact = _tick;
            int start = _tick;
            int lastTarget = -1;
            float aimOffset = 0;
            Vector3 previous = new Vector3(-1.2f, 1.31f, 2.16f);
            while (_trial.IsActive() && _trial.Phase != TrialPhase.Return && _tick - start < Frames(85))
            {
                if (_trial.Wave != wave)
                {
                    transition = _tick;
                    wave = _trial.Wave;
                    Mark($"Самострой · Волна {wave}");
                    if (wave == 3 && Motor.Position.z > -5.57f)
                    {
                        Devices.Aim(false, false);
                        yield return Press(Key.R, .23f);
                        yield return GoTo(_rig.Spawn, 1.21f, false, .24f, -.34f);
                        yield return PanTo(Focus(1.11f), 1.01f);
                    }
                }

                Weapon gun = Session.Arms.Current;
                Devices.Keys();
                Threat target = ChooseFoe();
                bool isWarning = _trial.Phase == TrialPhase.Warning;
                if (isWarning || gun.Loaded == 0)
                {
                    if (gun.Loaded < gun.Capacity && Session.Arms.Action == WeaponMotion.Ready)
                    {
                        Devices.Keys(Key.R);
                    }
                }

                Assert.IsFalse(Session.Player.Body.IsDown, "Lost the lift · " + GetLabel());
                Assert.IsFalse(Session.Mila.Body.IsDown, "Lost Mila · " + GetLabel());

                if (target != null)
                {
                    Vector3 weak = target.GetWeakPoint();
                    aimOffset = Mathf.Min(.145f, Vector3.Distance(weak, Sight.Eye.position) * .013f);
                    previous = weak - Vector3.up * aimOffset;
                    if (lastTarget < 0)
                    {
                        lastTarget = _tick;
                    }

                    bool isJoining = _tick >= lastTarget + Frames(.47f);
                    if (wave == 1 && _tick - lastTarget < Frames(1.12f))
                    {
                        Guide(Vector3.Lerp(Mila.GetChest(), previous, .369f), 80, 5);
                    }
                    else
                    {
                        Cover(previous, isJoining);
                    }

                    sinceContact = _tick;
                }
                else
                {
                    int elapsed = _tick - transition;
                    lastTarget = -1;
                    if (isWarning && elapsed < Frames(1.16f))
                    {
                        Guide(previous, 66, 3.18f);
                        sinceContact = _tick;
                    }
                    else if (isWarning && _trial.Remaining > 1.46f)
                    {
                        Guide(Focus(1.026f), 70, 5.18f);
                        sinceContact = _tick;
                    }
                    else if (isWarning)
                    {
                        Guide(new Vector3(-.86f, 1.53f, 2.64f), 98, 5.84f);
                        sinceContact = _tick;
                    }
                    else if (Enemies.Alive > 0 && _tick - sinceContact > Frames(.61f))
                    {
                        Vector3 call = _rig.AnnouncerSpawn + Vector3.up * 1.42f;
                        Guide(call, 91, 6);
                        if (_tick - sinceContact < Frames(1.86f) && wave == 3)
                        {
                            Guide(Focus(1.16f), 91, 6);
                        }
                        else if (Motor.Position.z < -1f)
                        {
                            if (Motor.Position.x > -.723f)
                            {
                                Devices.Keys(Key.A, Key.W);
                            }
                            else
                            {
                                Devices.Keys(Key.W);
                            }
                        }
                        else if (_tick - sinceContact < Frames(4.4f))
                        {
                            Devices.Keys(Key.D);
                        }
                        else
                        {
                            Devices.Keys(Key.W);
                        }
                    }
                    else
                    {
                        Guide(new Vector3(.016f, 1.43f, 2.64f), 84, 5.3f);
                    }
                }

                yield return null;
            }

            Devices.Keys();
            Devices.Aim(false, false);
            Assert.AreEqual(TrialPhase.Return, _trial.Phase, GetLabel());
            Assert.AreEqual(6, Session.Kills);
            Assert.Greater(Feedback.Connections, 3);
            Assert.IsTrue(Session.Ammunition < 30 || Session.Mila.Pack.Count(Item.RifleRounds) < 30);
            Mark("Вдвоём к лифту");
            yield return Hold(.88f);
            yield return PanTo(Focus(1.2f), .7f);
            if (Session.Order != Order.Follow)
            {
                yield return Press(Key.X, .37f);
            }

            if (Motor.Position.z > -6.6f)
            {
                if (Motor.Position.x > 1.49f)
                {
                    yield return GoTo(new Vector3(3.21f, 0, -4.13f), .85f, false, .18f);
                    yield return GoTo(new Vector3(.06f, 0, -5.09f), .55f, false, .18f);
                }

                yield return GoTo(_rig.Spawn, .84f, false, .38f, -.186f);
            }

            yield return GoTo(_rig.Exit, .68f, true, .92f, -.372f);
            yield return Await(() => _trial.Phase == TrialPhase.Escaped, 11, "Did not make it out together");
            yield return Hold(1.28f);
            yield return PanTo(Mila.GetChest(), 1.4f);
            yield return FollowView(1.3f, 1.148f);
            Assert.AreEqual(1, _trial.Escapes);
            Assert.AreEqual(SharedMoment.Escape, Session.History.Latest);
        }

        private Threat ChooseFoe()
        {
            Threat best = null;
            float score = float.MaxValue;
            foreach (Threat enemy in Enemies.Threats)
            {
                if (enemy.Mind.IsDead ||
                    Physics.Linecast(Sight.Eye.position, enemy.GetWeakPoint(), FieldRig.BuildingMask))
                {
                    continue;
                }

                float distance = Vector3.Distance(Sight.Eye.position, enemy.GetWeakPoint());
                if (distance < score)
                {
                    score = distance;
                    best = enemy;
                }
            }

            return best;
        }

        private void Cover(Vector3 target, bool isEngaging, bool isAds = true)
        {
            Vector3 angles = Quaternion.LookRotation(target - Sight.Eye.position).eulerAngles;
            Vector3 bore = Sight.Bore.eulerAngles;
            var gap = new Vector2(Mathf.DeltaAngle(bore.y, angles.y), Mathf.DeltaAngle(angles.x, bore.x));
            float zoom = Mathf.SmoothStep(0, 1, Sight.Aim);
            float scale = _tuning.Sensitivity * (1 - .34f * zoom);
            var change = Vector2.ClampMagnitude(gap * .266f, 3.23f) / scale;
            bool isReady = Session.Arms.Current.Loaded > 0 && gap.sqrMagnitude < 2.77f;
            Devices.Aim(isEngaging && isReady, isAds, change.x, change.y);
        }

        private IEnumerator GoTo(Vector3 goal, float turn, bool isFast = false, float stop = .145f, float offset = 0)
        {
            Vector3 start = Motor.Position;
            goal.y = Sight.Eye.position.y + offset;
            yield return PanTo(goal, turn);
            if (isFast)
            {
                Devices.Keys(Key.W, Key.LeftShift);
            }
            else
            {
                Devices.Keys(Key.W);
            }

            int limit = _tick + Frames(5);
            while (_tick < limit)
            {
                Vector3 travel = Vector3.ProjectOnPlane(goal - Motor.Position, Vector3.up);
                if (travel.magnitude <= stop || Vector3.Dot(goal - start, travel) <= 0)
                {
                    break;
                }

                float slope = Mathf.Atan2(offset, Vector3.ProjectOnPlane(goal - start, Vector3.up).magnitude);
                Guide(Sight.Eye.position + travel + Vector3.up * (Mathf.Tan(slope) * travel.magnitude), 106f, 10.1f);
                yield return null;
            }

            Devices.Aim(false, false);
            Devices.Keys();
            yield return Hold(.21f);
            float remaining = Vector3.ProjectOnPlane(goal - Motor.Position, Vector3.up).magnitude;
            Assert.Less(remaining, Mathf.Max(.48f, stop + .26f), $"Blocked on the way to {goal} · {GetLabel()}");
        }
    }
}
