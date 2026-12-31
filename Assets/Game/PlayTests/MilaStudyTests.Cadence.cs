#if UNITY_EDITOR
using System.Collections;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Landing.PlayTests
{
    public partial class MilaStudyTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(75)]
        [TestCase(120)]
        [TestCase(144)]
        public void HoldEveryDrawingForOneTenthOfASecondOrLonger(int refresh)
        {
            var film = new MilaExposure();
            string visible = "Idle";
            bool isFlipped = false;
            double prior = -1;
            int count = 0;
            for (int i = 0; i < refresh * 2; i++)
            {
                double time = (double)i / refresh;
                bool isOpen = film.CanChange(visible, isFlipped, time);
                Assert.AreEqual(isOpen, film.CanChange(visible, isFlipped, time));
                if (isOpen == false)
                {
                    continue;
                }

                Assert.GreaterOrEqual(time - prior + .00001, .1);
                prior = time;
                if (count % 2 == 0)
                {
                    visible = "Pose" + i;
                }
                else
                {
                    isFlipped = isFlipped == false;
                }

                count++;
            }

            Assert.That(count, Is.InRange(18, 20));
        }

        [UnityTest]
        public IEnumerator WaitForOpenPalmsBeforeShowingTheCupOrWaterFilter()
        {
            yield return OpenMap();
            yield return Press(Key.Tab);
            foreach (Key tool in new[] { Key.Digit3, Key.Digit8, Key.Digit9 })
            {
                _devices.Keys(Key.Digit2);
                yield return null;
                _devices.Keys();
                Assert.AreEqual(StudyMotion.Drink, _playback.Motion);
                int request = Time.frameCount;
                while (_sprite.Surface.sprite.name != "Uncap" && Time.frameCount - request < 6)
                {
                    yield return null;
                }

                _drawing.CheckPose("Uncap");
                _devices.Keys(tool);
                yield return null;
                _devices.Keys();
                _drawing.CheckPose("Uncap");
                Assert.IsFalse(_sprite.Poses.Craft.IsVisible);
                Assert.IsFalse(_sprite.Poses.Parcel.IsVisible);
                Assert.IsNull(_sprite.Poses.Parcel.Prop);

                yield return new WaitForSeconds(.125f);
                Assert.AreEqual(tool != Key.Digit3, _sprite.Poses.Craft.IsVisible);
                Assert.AreEqual(tool == Key.Digit3, _sprite.Poses.Parcel.Prop != null);
                if (tool == Key.Digit3)
                {
                    _drawing.CheckPose("WeighSmall");
                }
                else if (tool == Key.Digit8)
                {
                    _drawing.CheckPose("AcceptSmall");
                }
                else
                {
                    _drawing.CheckPose("PourReady");
                }
            }
        }

        [UnityTest]
        public IEnumerator SeeOnlyHeldWholeDrawingsAtSixtyHertzFromWalkingToFirstAid()
        {
            yield return OpenMap();
            SpriteRenderer ink = _sprite.Surface;
            int first = Time.frameCount;
            int changed = first;
            int walked = 0;
            int armed = 0;
            int seen = 0;
            int uses = 0;
            Sprite previous = ink.sprite;
            bool isFlipped = ink.flipX;
            Vector3 scale = ink.transform.localScale;
            Vector3 local = ink.transform.localPosition;
            for (int frame = 0; frame < 360; frame++)
            {
                switch (frame)
                {
                    case 0:
                        _devices.Keys(Key.Digit2);
                        break;

                    case 64:
                        _devices.Keys(Key.Digit5);
                        break;

                    case 116:
                        _devices.Keys(Key.Digit9);
                        break;

                    case 198:
                        _devices.Keys(Key.Tab);
                        break;

                    case 213:
                        _devices.Keys(Key.Digit2);
                        break;

                    case 276:
                        _devices.Keys(Key.Digit4);
                        break;

                    default:
                        _devices.Keys();
                        break;
                }

                yield return null;
                if (previous != ink.sprite || isFlipped != ink.flipX)
                {
                    if (seen > 0)
                    {
                        Assert.GreaterOrEqual(Time.frameCount - changed, 6, $"{previous.name} to {ink.sprite.name}");
                    }

                    changed = Time.frameCount;
                    _drawing.CheckBody();
                    previous = ink.sprite;
                    isFlipped = ink.flipX;
                    scale = ink.transform.localScale;
                    local = ink.transform.localPosition;
                    seen++;
                    if (_playback.Motion == StudyMotion.Walk)
                    {
                        walked++;
                    }
                    else if (_playback.Motion == StudyMotion.Escort)
                    {
                        StringAssert.StartsWith("Patrol", previous.name);
                        armed++;
                    }
                    else if (_playback.Motion == StudyMotion.Drink || _playback.Motion == StudyMotion.Bandage)
                    {
                        uses++;
                    }
                }
                else
                {
                    Assert.AreEqual(scale, ink.transform.localScale, previous.name);
                    Assert.AreEqual(local, ink.transform.localPosition, previous.name);
                }
            }

            Assert.GreaterOrEqual(walked, 7);
            Assert.GreaterOrEqual(armed, 6);
            Assert.GreaterOrEqual(uses, 4);
            Assert.GreaterOrEqual(Time.frameCount - first, 360);
            Assert.LessOrEqual(seen, 60);
        }
    }
}
#endif
