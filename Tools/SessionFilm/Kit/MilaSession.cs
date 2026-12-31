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
    public partial class MilaSession : LiveRun
    {
        private const int Hz = 60;
        private readonly Key[] _answers = { Key.Digit1, Key.Digit2, Key.Digit3 };
        private Conversation _lines;
        private FieldOptions _tuning;
        private FieldInteraction _use;
        private FieldRig _rig;
        private RebuildTrial _trial;
        private int _tick;
        private string _scene;
        private string _marker;
        private string _cue;

        [OneTimeSetUp]
        public void SetUpGameMixer()
        {
            if (Environment.GetEnvironmentVariable("SOUND") == "1")
            {
                var configuration = AudioSettings.GetConfiguration();
                configuration.dspBufferSize = 256;
                Assert.IsTrue(AudioSettings.Reset(configuration));
            }
        }

        private int Frames(float seconds)
        {
            return Mathf.RoundToInt(seconds * Hz);
        }

        private IEnumerator Record(string reel, IEnumerator route)
        {
            _lines = Scope.Resolve<Conversation>();
            _tuning = Scope.Resolve<FieldOptions>();
            _use = Scope.Resolve<FieldInteraction>();
            _rig = Scope.Resolve<FieldRig>();
            _trial = Scope.Resolve<RebuildTrial>();
            _scene = reel;
            _marker = reel;
            _tick = 0;
            _cue = "";
            int stride = 1;
            int width = 1920;
            if (Environment.GetEnvironmentVariable("DRAFT") == "1")
            {
                stride = 5;
                width = 896;
            }
            if (Environment.GetEnvironmentVariable("MEDIUM") == "1")
            {
                width = 1600;
            }

            Time.captureDeltaTime = 1f / Hz;
            using (var reelWriter = new FilmWriter(reel, Hz / stride, width, width * 9 / 16, stride))
            {
                var instructions = new Stack<IEnumerator>();
                instructions.Push(route);
                while (instructions.Count > 0)
                {
                    IEnumerator block = instructions.Peek();
                    if (block.MoveNext() == false)
                    {
                        instructions.Pop();
                        continue;
                    }

                    if (block.Current is IEnumerator child)
                    {
                        instructions.Push(child);
                        continue;
                    }

                    Assert.IsNull(block.Current);
                    Assert.Less(_tick, Hz * 1300);
                    reelWriter.Capture(GetLabel());
                    _cue = "";
                    _tick++;
                    yield return null;
                }
            }

            Assert.Greater(_tick, Hz);
            TestContext.WriteLine($"{reel} · {_tick} frames · {_tick * 1f / Hz:F2}s");
        }

        private string GetLabel()
        {
            Vector3 p = Motor.Position;
            Vector3 m = Mila.Position;
            string active = Mila.Actor.Ink.Current;
            string text = Feedback.Line;
            if (_lines.IsActive)
            {
                text = _lines.Line;
            }

            if (text == null)
            {
                text = "";
            }

            string flags = Book.Current.ToString();
            if (_lines.IsActive)
            {
                flags = "Talk" + _lines.Expression;
            }
            else if (Session.Gift.IsActive)
            {
                flags = "Give" + Session.Gift.Item;
            }
            else if (Session.Cooking.IsActive)
            {
                flags = "Cook";
            }
            else if (Session.MilaUse.IsActive)
            {
                flags = "Use" + Session.MilaUse.Item;
            }
            else if (Session.Craft.IsActive)
            {
                flags = "Craft";
            }

            string threat = "";
            foreach (Threat enemy in Enemies.Threats)
            {
                if (enemy.Mind.IsDead == false)
                {
                    threat += $" {enemy.Mind.Kind}@{enemy.Position.x:F2} {enemy.Position.z:F2}/{enemy.Mind.Health:F0}";
                }
            }

            Vector3 focus = _rig.Camera.WorldToViewportPoint(Mila.GetChest());
            return $"{_marker}\t{active}\t{Session.Order}\t{Session.Activity}\t{flags}\t" +
                $"{p.x:F2} {p.z:F2}\t{m.x:F2} {m.z:F2}\t{Sight.Yaw:F2} {Sight.Pitch:F2}\t" +
                $"{focus.x:F3} {focus.y:F3} {focus.z:F2}\t{Session.Player.Body.Health:F0} {Session.Mila.Body.Health:F0}\t" +
                $"{Session.PartnerArms.Current.Id} {Session.Ammunition}\t{Enemies.Alive} {Session.Kills}\t" +
                $"{Session.History.Latest}\t{_cue}\t{text.Replace('\n', ' ').Replace('\t', ' ')}\t{threat}";
        }

        private void Mark(string title)
        {
            _marker = title;
            Debug.Log($"[{_scene} {_tick / (float)Hz:F2}] {title}");
        }

        private IEnumerator Hold(float seconds)
        {
            int remaining = Frames(seconds);
            while (remaining > 0)
            {
                remaining--;
                yield return null;
            }
        }

        private IEnumerator Await(Func<bool> done, float timeout, string message)
        {
            int remaining = Frames(timeout);
            while (done() == false && remaining > 0)
            {
                remaining--;
                yield return null;
            }

            Assert.IsTrue(done(), $"{message} at {_scene}:{_tick} · {GetLabel()}");
        }

        private IEnumerator Press(Key key, float wait = .12f)
        {
            _cue = key.ToString();
            yield return Tap(key);
            yield return Hold(wait);
        }

        private void Guide(Vector3 aim, float speed = 117, float rate = 9)
        {
            if (_lines.IsActive || Time.timeScale == 0)
            {
                return;
            }

            Vector3 angles = Quaternion.LookRotation(aim - Sight.Eye.position).eulerAngles;
            var gap = new Vector2(Mathf.DeltaAngle(Sight.Yaw, angles.y), Mathf.DeltaAngle(angles.x, Sight.Pitch));
            float step = 1 - Mathf.Exp(-rate / Hz);
            float scale = _tuning.Sensitivity * (1 - .34f * Mathf.SmoothStep(0, 1, Sight.Aim));
            Vector2 change = Vector2.ClampMagnitude(gap * step, speed / Hz) / scale;
            Devices.Aim(false, false, change.x, change.y);
        }

        private IEnumerator PanTo(Vector3 aim, float seconds)
        {
            Vector3 angles = Quaternion.LookRotation(aim - Sight.Eye.position).eulerAngles;
            var current = new Vector2(Sight.Yaw, Sight.Pitch);
            var delta = new Vector2(Mathf.DeltaAngle(current.x, angles.y), Mathf.DeltaAngle(current.y, angles.x));
            int count = Frames(seconds);
            for (int i = 1; i <= count; i++)
            {
                float t = Mathf.SmoothStep(0, 1, i / (float)count);
                Vector2 next = current + delta * t;
                float scale = _tuning.Sensitivity * (1 - .34f * Mathf.SmoothStep(0, 1, Sight.Aim));
                Devices.Aim(false, false, Mathf.DeltaAngle(Sight.Yaw, next.x) / scale,
                    Mathf.DeltaAngle(next.y, Sight.Pitch) / scale);
                yield return null;
            }

            Devices.Aim(false, false);
            yield return null;
        }

        private Vector3 Focus(float height)
        {
            return Mila.Position + Vector3.up * height;
        }

        private IEnumerator FollowView(float seconds, float height = 1.18f, float speed = 109, float rate = 7)
        {
            int remaining = Frames(seconds);
            while (remaining > 0)
            {
                remaining--;
                Guide(Focus(height), speed, rate);
                yield return null;
            }

            Devices.Aim(false, false);
            yield return null;
        }

        private IEnumerator WatchFor(Func<bool> done, float seconds, string note, float height = 1.18f)
        {
            int remaining = Frames(seconds);
            while (done() == false && remaining > 0)
            {
                remaining--;
                Guide(Focus(height), 144, 9.5f);
                yield return null;
            }

            Devices.Aim(false, false);
            yield return null;
            Assert.IsTrue(done(), $"{note} at {_tick} · {GetLabel()}");
        }

        private IEnumerator Walk(float seconds, params Key[] keys)
        {
            Devices.Keys(keys);
            yield return Hold(seconds);
            Devices.Keys();
            yield return null;
        }

        private IEnumerator Ask(float pause = 2.85f)
        {
            yield return FollowView(.63f, 1.28f, 85, 8);
            yield return Press(Key.F, .12f);
            Assert.IsTrue(_lines.IsActive, $"No talk at {_tick} · {_use.Prompt} · {GetLabel()}");
            yield return Hold(pause);
        }

        private IEnumerator Answer(Topic topic, float pause = 2.55f)
        {
            Assert.IsTrue(_lines.IsActive, $"Missing conversation for {topic} · {GetLabel()}");
            string topics = "";
            for (int i = 0; i < _lines.Count; i++)
            {
                Topic match = _lines.GetReply(i).Topic;
                if (match == topic)
                {
                    _cue = topic.ToString();
                    yield return Tap(_answers[i]);
                    yield return Hold(pause);
                    yield break;
                }

                topics += match + " ";
            }

            Assert.Fail($"Missing {topic} at {_tick}: {topics} · {GetLabel()}");
        }

        private IEnumerator Select(BookAction action, int index = 0, float pause = .6f)
        {
            foreach (MenuTap button in Object.FindObjectsByType<MenuTap>())
            {
                if (button.Request == action && button.Index == index)
                {
                    var data = new PointerEventData(EventSystem.current);
                    ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerEnterHandler);
                    yield return Hold(.27f);
                    _cue = action + " " + index;
                    ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
                    if (button != null && button.gameObject.activeInHierarchy)
                    {
                        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerExitHandler);
                    }

                    yield return Hold(pause);
                    yield break;
                }
            }

            Assert.Fail($"Missing {action}/{index} at {_tick} · {GetLabel()}");
        }
    }
}
