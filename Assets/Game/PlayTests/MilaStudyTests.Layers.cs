#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public partial class MilaStudyTests
    {
        [UnityTest]
        public IEnumerator CompareTheSameStrideAndTurnOnlyTheHeadWithoutRepeatingTheCut()
        {
            yield return OpenMap();
            yield return Press(Key.Digit2);
            _devices.Aim(true, false);
            _playback.Advance(new FieldInput { Wheel = -12 }, 0);
            yield return null;
            float time = _playback.Seconds;
            float yaw = _playback.Yaw;
            Sprite source = _sprite.Surface.sprite;
            Vector4 feet = Properties().GetVector("_LeftAnkle");
            Assert.IsFalse(_playback.IsLayered);
            yield return Press(Key.M);
            Assert.IsTrue(_playback.IsLayered);
            Assert.IsTrue(_sprite.Surface.forceRenderingOff);
            CheckCaption();
            SpriteRenderer torso = GetLayer("Torso");
            Sprite head = GetLayer("Head").sprite;
            Assert.AreNotSame(source, torso.sprite);
            Assert.AreSame(source.texture, torso.sprite.texture);
            Sprite body = torso.sprite;
            Sprite leg = GetLayer("LeftLeg").sprite;
            Assert.AreNotSame(source, leg);
            Assert.AreNotSame(leg, GetLayer("RightLeg").sprite);
            Assert.AreEqual(feet, GetFootJoint("LeftLeg"));
            yield return Press(Key.X);
            Assert.AreNotSame(body, torso.sprite);
            Assert.AreNotEqual(GetLayerVector("LeftLeg").x, GetLayerVector("RightLeg").x);
            Assert.AreEqual(feet, GetFootJoint("LeftLeg"));
            yield return Press(Key.X);
            Assert.AreSame(body, torso.sprite);
            Assert.AreSame(leg, GetLayer("LeftLeg").sprite);
            Assert.AreEqual(0, GetLayerVector("LeftLeg").x);
            Assert.AreNotSame(GetLayer("Arm").sprite, GetLayer("FarArm").sprite);
            Assert.IsTrue(head.name.StartsWith(source.name));
            yield return Press(Key.G);
            Assert.IsTrue(_playback.IsWatching);
            Assert.AreNotSame(head, GetLayer("Head").sprite);
            Assert.AreSame(body, torso.sprite);
            Assert.AreEqual(feet, Properties().GetVector("_LeftAnkle"));
            CheckCaption();
            _frame.Capture("Mila-Glance");
            yield return Press(Key.G);
            Assert.AreSame(head, GetLayer("Head").sprite);
            yield return Press(Key.C);
            Assert.IsFalse(_playback.Relief);
            Assert.AreEqual(ShadowCastingMode.ShadowsOnly, _sprite.Surface.shadowCastingMode);
            yield return Press(Key.M);
            Assert.IsFalse(_sprite.Surface.forceRenderingOff);
            Assert.AreEqual(ShadowCastingMode.On, _sprite.Surface.shadowCastingMode);
            Assert.IsFalse(torso.gameObject.activeInHierarchy);
            yield return Press(Key.C);
            yield return Press(Key.M);
            Assert.AreSame(torso, GetLayer("Torso"));
            Assert.AreSame(body, torso.sprite);
            Assert.AreSame(head, GetLayer("Head").sprite);
            Assert.AreEqual(time, _playback.Seconds);
            Assert.AreEqual(yaw, _playback.Yaw);
            Assert.AreSame(source, _sprite.Surface.sprite);
            Assert.AreEqual(feet, Properties().GetVector("_LeftAnkle"));
            yield return Press(Key.F9);
            Assert.IsFalse(_playback.IsLayered);
            Assert.IsFalse(_sprite.Surface.forceRenderingOff);
            Assert.IsFalse(torso.gameObject.activeInHierarchy);
            Assert.AreEqual("Idle", _sprite.Surface.sprite.name);
        }

        [UnityTest]
        public IEnumerator SeparateTheWeaponWristsAndMagazineAndReassembleTheSameFrame()
        {
            yield return OpenMap();
            yield return Press(Key.Digit8);
            _devices.Aim(true, false);
            _playback.Advance(new FieldInput { Wheel = -12 }, 2.391f);
            yield return null;
            Assert.AreEqual("ReloadRifleSide", _sprite.Surface.sprite.name);
            float time = _playback.Seconds;
            yield return Press(Key.M);
            Assert.AreNotSame(GetLayer("Item").sprite, GetLayer("Grip").sprite);
            Assert.AreNotSame(GetLayer("Magazine").sprite, GetLayer("Support").sprite);
            Vector4 magazine = GetLayerVector("Magazine");
            Vector4 wrist = GetLayerVector("Support");
            Assert.Less(magazine.y, -.012f);
            Assert.Less(wrist.y, -.012f);
            Assert.Greater(GetLayerVector("Item").y, magazine.y);
            yield return Press(Key.X);
            Assert.IsTrue(_playback.IsSeparated);
            Assert.Greater(GetLayerVector("Item").x, .1f);
            Assert.Less(GetLayerVector("Sleeve").x, -.1f);
            Assert.AreNotEqual(wrist, GetLayerVector("Support"));
            _frame.Capture("Mila-Parts");
            yield return Press(Key.X);
            Assert.IsFalse(_playback.IsSeparated);
            Assert.AreEqual(magazine, GetLayerVector("Magazine"));
            Assert.AreEqual(wrist, GetLayerVector("Support"));
            Assert.AreEqual(time, _playback.Seconds);
            _frame.Capture("Mila-Assembled");
            yield return Press(Key.G);
            Assert.IsFalse(_playback.IsWatching);
            Assert.AreEqual(time, _playback.Seconds);
            yield return Press(Key.Tab);
            yield return Press(Key.Digit2);
            CheckCaption();
            Assert.AreEqual("Bottle", GetLayer("Item").sprite.name);
            Assert.IsTrue(GetLayer("Grip").enabled);
            yield return Press(Key.X);
            yield return Press(Key.M);
            Assert.IsFalse(_playback.IsLayered);
            Assert.IsFalse(_playback.IsSeparated);
        }

        [UnityTest]
        public IEnumerator KeepTheSameCarbineAndBottleWhenTheHandsChangePose()
        {
            yield return OpenMap();
            yield return Press(Key.M);
            yield return Press(Key.Digit8);
            _devices.Aim(true, false);
            _playback.Advance(new FieldInput { Wheel = -6 }, .53f);
            yield return null;
            Assert.AreEqual("AimRifle", _sprite.Surface.sprite.name);
            Sprite carbine = GetLayer("Item").sprite;
            Assert.AreEqual("Carbine", carbine.name);
            Assert.AreNotSame(carbine.texture, _sprite.Surface.sprite.texture);
            Sprite magazine = GetLayer("Magazine").sprite;
            Assert.AreEqual("Carbine magazine", magazine.name);
            Sprite hand = GetLayer("Grip").sprite;
            Vector4 grip = GetLayerVector("Grip");
            _playback.Advance(default, .116f);
            yield return null;
            Assert.AreEqual("AimRifle", _sprite.Surface.sprite.name);
            Assert.AreNotEqual(grip.x, GetLayerVector("Grip").x);
            Assert.AreSame(carbine, GetLayer("Item").sprite);
            _playback.Advance(default, 1.77f);
            yield return null;
            Assert.AreEqual("ReloadRifle", _sprite.Surface.sprite.name);
            Assert.AreSame(carbine, GetLayer("Item").sprite);
            Assert.AreNotSame(hand, GetLayer("Grip").sprite);
            Assert.AreSame(magazine, GetLayer("Magazine").sprite);
            yield return Press(Key.Tab);
            yield return Press(Key.Digit2);
            Sprite bottle = GetLayer("Item").sprite;
            Assert.AreEqual("Bottle", bottle.name);
            Assert.AreNotSame(carbine, bottle);
            Assert.AreEqual("Uncap", _sprite.Surface.sprite.name);
            _playback.Advance(default, .613f);
            yield return null;
            Assert.AreEqual("Raise", _sprite.Surface.sprite.name);
            Assert.AreSame(bottle, GetLayer("Item").sprite);
            _playback.Advance(default, .525f);
            yield return null;
            Assert.AreEqual("Swallow", _sprite.Surface.sprite.name);
            Assert.AreSame(bottle, GetLayer("Item").sprite);
        }

        [UnityTest]
        public IEnumerator MoveTheLabelWithTheTinAndUseTheSameSuppliesInDifferentHands()
        {
            yield return OpenMap();
            var view = new StudyPlayback();
            var supplies = new Dictionary<string, Sprite>();
            var poses = new HashSet<string>();
            var properties = new MaterialPropertyBlock();
            foreach (int action in new[] { 3, 5, 6 })
            {
                view.Reset();
                _sprite.Reset();
                view.Advance(new FieldInput { IsMap = true, IsPack = true, Selected = action }, 0);
                for (int tick = 0; tick < 21; tick++)
                {
                    _sprite.Show(view, _sight.Eye.position);
                    string pose = _sprite.Surface.sprite.name;
                    if (poses.Add(pose))
                    {
                        SpriteRenderer item = GetLayer("Item");
                        CheckSupply(supplies, item.sprite);
                        if (action == 3)
                        {
                            CheckSupply(supplies, GetLayer("Utensil").sprite);
                            view.Advance(new FieldInput { IsRecall = true }, 0);
                            _sprite.Show(view, _sight.Eye.position);
                            item.GetPropertyBlock(properties);
                            Assert.Greater(properties.GetVector("_MilaCup").z, 0);
                            GetLayer("Jersey").GetPropertyBlock(properties);
                            Assert.AreEqual(Vector4.zero, properties.GetVector("_MilaCup"));
                            GetLayer("Torso").GetPropertyBlock(properties);
                            Assert.AreEqual(Vector4.zero, properties.GetVector("_MilaCup"));
                            view.Advance(new FieldInput { IsRecall = true }, 0);
                        }
                        else if (action == 5 && pose != "AidKit1")
                        {
                            CheckSupply(supplies, GetLayer("Utensil").sprite);
                        }
                    }

                    view.Advance(default, .115f);
                }
            }

            Assert.AreEqual(9, poses.Count);
            CollectionAssert.AreEquivalent(new[] { "Stew", "Lid", "Spoon", "Medical kit", "Open medical kit",
                "Dressing", "Pills" }, supplies.Keys);
        }

        [UnityTest]
        public IEnumerator CutEveryPatternOnceAroundUniqueJointsInsideTheAtlas()
        {
            yield return OpenMap();
            ArtLibrary art = _scope.Resolve<ArtLibrary>();
            using (var patterns = new InkPatterns())
            {
                var names = new HashSet<string>();
                foreach (string pose in patterns.Drawings)
                {
                    Sprite sprite = art.Get(pose);
                    InkPiece[] parts = patterns.GetPieces(sprite);
                    Assert.AreSame(parts, patterns.GetPieces(sprite));
                    names.Clear();
                    Assert.Greater(parts.Length, 2, pose);
                    foreach (InkPiece part in parts)
                    {
                        Sprite section = part.Drawing;
                        Assert.IsTrue(names.Add(part.Name), pose);
                        Assert.AreSame(sprite.texture, section.texture, pose);
                        Assert.AreEqual(sprite.pixelsPerUnit, section.pixelsPerUnit);
                        Assert.GreaterOrEqual(section.rect.xMin, sprite.rect.xMin);
                        Assert.GreaterOrEqual(section.rect.yMin, sprite.rect.yMin);
                        Assert.LessOrEqual(section.rect.xMax, sprite.rect.xMax);
                        Assert.LessOrEqual(section.rect.yMax, sprite.rect.yMax);
                        Assert.Greater(section.triangles.Length, 0);
                    }

                    Assert.IsTrue(names.Contains("Torso"), pose);
                    Assert.IsTrue(names.Contains("Head"), pose);
                }
            }
        }

        [UnityTest]
        public IEnumerator KeepTheArmsAndHeadOnTheMatchingStepInAllEightViews()
        {
            yield return OpenMap();
            var view = new StudyPlayback();
            foreach (int action in new[] { 2, 5, 6 })
            {
                view.Reset();
                view.Advance(new FieldInput { Selected = action, IsMap = true }, 0);
                float rate = 8;
                if (action == 5)
                {
                    rate = 10.5f;
                }
                else if (action == 6)
                {
                    rate = 5.2f;
                }

                for (int step = 0; step < 4; step++)
                {
                    view.Advance(default, .01f / rate);
                    Assert.AreEqual(step, view.Sample);
                    var drawings = new HashSet<Sprite>();

                    for (int i = 0; i < 8; i++)
                    {
                        _floor.Illustration.rotation = Quaternion.Euler(0, 180f - 45f * i, 0);
                        _sprite.Show(view, _sight.Eye.position);
                        Sprite drawing = _sprite.Surface.sprite;
                        Assert.IsTrue(drawings.Add(drawing), drawing.name);
                        foreach (string part in new[] { "Head", "Arm", "Jersey", "LeftLeg", "RightLeg" })
                        {
                            CheckPaintedLayer(drawing, part);
                        }

                        if (drawing.name == "RunNear3" || drawing.name == "RunNear4")
                        {
                            Transform hidden = _sprite.Surface.transform.Find("Mila • layers/FarArm");
                            Assert.IsFalse(hidden.GetComponent<SpriteRenderer>().enabled, drawing.name);
                        }
                        else
                        {
                            CheckPaintedLayer(drawing, "FarArm");
                            Assert.AreNotSame(GetLayer("Arm").sprite, GetLayer("FarArm").sprite);
                        }

                        Sprite head = GetLayer("Head").sprite;
                        float size = _sprite.Surface.transform.lossyScale.y * head.rect.height / drawing.rect.height;
                        Assert.That(size, Is.InRange(.382f, .517f), drawing.name);
                    }

                    view.Advance(default, .99f / rate);
                }
            }
        }

        private void CheckSupply(Dictionary<string, Sprite> supplies, Sprite drawing)
        {
            Assert.AreNotSame(_sprite.Surface.sprite.texture, drawing.texture);
            if (supplies.TryGetValue(drawing.name, out Sprite earlier))
            {
                Assert.AreSame(earlier, drawing);
                return;
            }

            supplies.Add(drawing.name, drawing);
        }

        private void CheckPaintedLayer(Sprite drawing, string part)
        {
            Sprite cut = GetLayer(part).sprite;
            Assert.AreSame(drawing.texture, cut.texture, part + " on " + drawing.name);
            StringAssert.StartsWith(drawing.name + " • ", cut.name);
            Assert.AreEqual(drawing.pixelsPerUnit, cut.pixelsPerUnit);
            Assert.GreaterOrEqual(cut.rect.xMin, drawing.rect.xMin);
            Assert.GreaterOrEqual(cut.rect.yMin, drawing.rect.yMin);
            Assert.LessOrEqual(cut.rect.xMax, drawing.rect.xMax);
            Assert.LessOrEqual(cut.rect.yMax, drawing.rect.yMax);
        }

        private SpriteRenderer GetLayer(string name)
        {
            Transform socket = _sprite.Surface.transform.Find("Mila • layers/" + name);
            Assert.IsNotNull(socket, name);
            SpriteRenderer drawing = socket.GetComponent<SpriteRenderer>();
            Assert.IsTrue(drawing.enabled && drawing.gameObject.activeInHierarchy, name);
            Assert.AreEqual(ShadowCastingMode.Off, drawing.shadowCastingMode);
            return drawing;
        }

        private Vector4 GetFootJoint(string layer)
        {
            var block = new MaterialPropertyBlock();
            GetLayer(layer).GetPropertyBlock(block);
            return block.GetVector("_LeftAnkle");
        }

        private Vector4 GetLayerVector(string name)
        {
            var block = new MaterialPropertyBlock();
            GetLayer(name).GetPropertyBlock(block);
            return block.GetVector("_MilaPiece");
        }
    }
}
#endif
