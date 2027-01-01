#if UNITY_EDITOR
using System.Collections;
using Landing.Application;
using Landing.Entry;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public partial class MilaStudyTests
    {
        private const float Step = 1f / 60;
        private readonly GameFrame _frame = new GameFrame();
        private readonly DirectionalFrames _rows = new DirectionalFrames();
        private IObjectResolver _scope;
        private VirtualInput _devices;
        private StudyFloor _floor;
        private StudyPlayback _playback;
        private MilaIllustration _sprite;
        private MilaInkCheck _drawing;
        private PlayerSight _sight;
        private float _previousStep;
        private float _previousTimeScale;

        [SetUp]
        public void RememberTime()
        {
            _previousStep = Time.captureDeltaTime;
            _previousTimeScale = Time.timeScale;
        }

        [TearDown]
        public void ReleaseInput()
        {
            _devices?.Dispose();
            _devices = null;
            Time.captureDeltaTime = _previousStep;
            Time.timeScale = _previousTimeScale;
        }

        [UnityTest]
        public IEnumerator OpenPreviewFromTheInspectorAndLeaveTheNextPlaygroundPlayable()
        {
            const float LoadTimeout = 30f;

            Time.timeScale = 1;
            Time.captureDeltaTime = Step;
            yield return SceneManager.LoadSceneAsync("Playground");
            yield return null;
            var game = Object.FindAnyObjectByType<RangeScope>();
            Assert.IsNotNull(game);
            Assert.IsTrue(game.Container.TryResolve<RangePresenter>(out _));
            Assert.IsFalse(game.Container.TryResolve<StudyFloor>(out _));

            _devices = new VirtualInput();
            _devices.Keys(Key.Tab);
            yield return null;
            _devices.Keys();
            yield return null;
            Assert.AreEqual(0, Time.timeScale);
            game.OpenMilaPreview();
            float limit = Time.realtimeSinceStartup + LoadTimeout;
            while (game != null && Time.realtimeSinceStartup < limit)
            {
                yield return null;
            }

            Assert.IsTrue(game == null, "The original playground was not unloaded.");
            yield return null;
            yield return null;
            var preview = Object.FindAnyObjectByType<RangeScope>();
            Assert.IsNotNull(preview);
            Assert.AreEqual(1, SceneManager.sceneCount);
            Assert.AreEqual(1, Time.timeScale);
            Assert.IsTrue(preview.Container.TryResolve<MilaStudyPresenter>(out _));
            Assert.IsFalse(preview.Container.TryResolve<RangePresenter>(out _));

            yield return SceneManager.LoadSceneAsync("Playground");
            yield return null;
            var next = Object.FindAnyObjectByType<RangeScope>();
            Assert.IsNotNull(next);
            Assert.IsTrue(next.Container.TryResolve<RangePresenter>(out _));
            Assert.IsTrue(next.Container.TryResolve<PlayerAssist>(out _));
            Assert.IsFalse(next.Container.TryResolve<StudyFloor>(out _));
            Assert.AreEqual(1, SceneManager.sceneCount);
        }

        [Test]
        public void VisitEachHeadingInBothDirectionsAndHoldAtTheBoundary()
        {
            var views = new DirectionalFrames();
            foreach (var row in new[] { _rows.Standing, _rows.Walking[0],
                _rows.Crouch, _rows.Pistol, _rows.Rifle })
            {
                views.Reset();
                int count = 2 * (row.Length - 1);
                float step = 360f / count;
                for (int i = 0; i < count; i++)
                {
                    views.Select(row, Vector3.forward, GetBearing(i * step));
                    Assert.AreEqual(i, views.Index);
                    Assert.AreEqual(Mathf.Min(i, count - i), views.Column);
                    Assert.AreEqual(i > count / 2, views.IsMirrored);
                    views.Select(row, Vector3.forward, GetBearing((i + .5f) * step + 1));
                    Assert.AreEqual(i, views.Index);
                }

                for (int i = count - 1; i >= 0; i--)
                {
                    views.Select(row, Vector3.forward, GetBearing(i * step));
                    views.Select(row, Vector3.forward, GetBearing((i - .5f) * step - 1));
                    Assert.AreEqual(i, views.Index);
                }
            }

            views.Select(_rows.Standing, Vector3.forward, GetBearing(18));
            Assert.AreEqual(1, views.Index);
            views.Select(_rows.Standing, Vector3.forward, Vector3.up);
            Assert.AreEqual(1, views.Index);
        }

        [UnityTest]
        public IEnumerator MatchDrawingsAndDepthWhenCrossingTheCentreInOneFrame()
        {
            yield return OpenMap();
            var art = _scope.Resolve<ArtLibrary>();
            var ink = new PaperActor(art, _floor.Illustration, 1.77f, "Idle", true);
            var block = new MaterialPropertyBlock();
            var volume = ink.Pivot.GetComponentInChildren<MeshFilter>();
            var caster = volume.GetComponent<MeshRenderer>();
            Assert.AreEqual(ShadowCastingMode.ShadowsOnly, caster.shadowCastingMode);
            Assert.IsTrue(caster.sharedMaterial.shader.isSupported);
            Assert.AreEqual(409, art.Relief.FormCount);
            var rows = new[] { _rows.Standing, _rows.Crouch, _rows.Pistol,
                _rows.Rifle, _rows.Sight, _rows.SightRifle, _rows.Reload, _rows.ReloadRifle,
                _rows.Brace, _rows.BraceRifle, _rows.Walking[0], _rows.Walking[1],
                _rows.Walking[2], _rows.Walking[3],
                _rows.Running[0], _rows.Running[1], _rows.Running[2], _rows.Running[3],
                _rows.Creeping[0], _rows.Creeping[1], _rows.Creeping[2], _rows.Creeping[3],
                _rows.Landing[0], _rows.Landing[1],
                _rows.Scout[0], _rows.Scout[1], _rows.Scout[2], _rows.Scout[3],
                _rows.Patrol[0], _rows.Patrol[1], _rows.Patrol[2], _rows.Patrol[3] };
            foreach (string[] row in rows)
            {
                float step = 180f / (row.Length - 1);
                for (int i = 0; i < row.Length; i++)
                {
                    for (int sign = 1; sign >= -1; sign -= 2)
                    {
                        Vector3 ray = GetBearing(i * step * sign);
                        ink.ShowDirection(row, Vector3.forward, ink.Pivot.position + ray);
                        ink.Surface.GetPropertyBlock(block);
                        Assert.AreSame(art.Get(row[i]), ink.Surface.sprite);
                        Assert.IsNull(block.GetTexture("_MilaBend"));
                        Assert.IsNull(block.GetTexture("_Steps"));
                        Assert.IsNotNull(block.GetTexture("_Relief"));
                        Assert.IsTrue(caster.enabled);
                        Assert.AreSame(art.Shadows.Get(row[0]), volume.sharedMesh);
                        Assert.AreEqual(ShadowCastingMode.Off, ink.Surface.shadowCastingMode);
                        Assert.Less(Vector3.Angle(Vector3.back, volume.transform.forward), .01f);
                        Assert.Greater(volume.sharedMesh.bounds.size.z, .16f);
                        Assert.Greater(volume.sharedMesh.bounds.size.x, .15f);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator ReuseTheRoundedSurfaceWhenComparingTheSamePortrait()
        {
            yield return OpenMap();
            var surface = Properties().GetTexture("_Relief") as RenderTexture;
            Assert.IsNotNull(surface);
            Assert.IsTrue(surface.IsCreated());
            Assert.IsTrue(surface.useMipMap);
            Assert.IsTrue(Shader.Find("Hidden/Landing/Mila Surface").isSupported);

            var strip = new Texture2D(surface.width, 1, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = surface;
                strip.ReadPixels(new Rect(0, (int)(surface.height * .85f), surface.width, 1), 0, 0);
                Color left = strip.GetPixel((int)(strip.width * .28f), 0);
                Color centre = strip.GetPixel((int)(strip.width * .53f), 0);
                Color right = strip.GetPixel((int)(strip.width * .78f), 0);
                Assert.Less(left.r, .49f, "Left normal must face outwards.");
                Assert.Greater(right.r, .51f, "Right normal must face outwards.");
                Assert.Greater(centre.b, Mathf.Max(left.b, right.b) + .04f, "The face must sit above the sides.");
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(strip);
            }

            _scope.Resolve<PlayerMotor>().Warp(_floor.Centre + Vector3.back * 1.12f);
            yield return null;
            _sight.Face(_floor.Centre + Vector3.up * 1.37f, 1);
            yield return Press(Key.Z);
            _frame.Capture("Mila-Portrait", 860, 920);
            yield return Press(Key.C);
            yield return Press(Key.Z);
            _frame.Capture("Mila-Portrait-Flat", 860, 920);
            yield return Press(Key.C);
            Assert.AreSame(surface, Properties().GetTexture("_Relief"));
        }

        [UnityTest]
        public IEnumerator KeepTheDrawingStillWhenLookingAroundAndChangeViewsWhenWalking()
        {
            yield return OpenMap();
            Transform sprite = _floor.Illustration;
            Vector3 position = sprite.position;
            Quaternion rotation = sprite.rotation;
            float yaw = _sight.Yaw;
            Assert.IsNull(sprite.GetComponentInChildren<SkinnedMeshRenderer>());
            Assert.IsNull(sprite.GetComponentInParent<Canvas>());
            Assert.IsFalse(_scope.TryResolve<MilaPawn>(out _));
            Assert.AreEqual(_floor.Centre, position);
            Assert.AreEqual(0, _sprite.ViewIndex);
            Assert.AreSame(_scope.Resolve<ArtLibrary>().Get("Idle"), _sprite.Surface.sprite);
            Assert.AreEqual("Mila", _sprite.Surface.sprite.texture.name);
            Assert.Greater(_sprite.Surface.sprite.vertices.Length, 1000);
            Assert.AreEqual(1, Properties().GetVector("_MilaBody").w);
            Assert.IsTrue(_sprite.Surface.sharedMaterial.shader.isSupported);
            _frame.Capture("Mila-Comparison");
            yield return Press(Key.Z);
            yield return Press(Key.F);
            yield return new WaitForSeconds(1.71f);
            _devices.Aim(true, false);
            yield return new WaitForSeconds(.116f);
            _frame.Capture("Mila-Light");
            yield return Press(Key.C);
            yield return Press(Key.Z);
            _frame.Capture("Mila-Flat");
            _devices.Aim(false, false);
            yield return Press(Key.F9);

            _devices.Aim(false, false, 105, -54);
            yield return null;
            _devices.Aim(false, false);
            yield return null;
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(_sight.Yaw, yaw)), 4);
            Assert.AreEqual(0, _sprite.ViewIndex);
            _devices.Keys(Key.D);
            yield return new WaitForSeconds(.49f);
            _devices.Keys();
            yield return null;
            Assert.AreNotEqual(0, _sprite.ViewIndex);
            Assert.AreEqual(position, sprite.position);
            Assert.AreEqual(rotation, sprite.rotation);
            yield return Press(Key.F9);
            Assert.AreEqual(0, _sprite.ViewIndex);
        }

        [UnityTest]
        public IEnumerator OrbitEveryDrawingWithoutMovingTheActorOrPlayer()
        {
            yield return OpenMap();
            var orbit = _scope.Resolve<StudyOrbit>();
            var motor = _scope.Resolve<PlayerMotor>();
            Vector3 player = motor.Position;
            Vector3 eye = _sight.Eye.position;
            Quaternion rotation = _floor.Illustration.rotation;
            Time.captureDeltaTime = 1f / 24;
            yield return Press(Key.Z);
            yield return Press(Key.V);
            Assert.IsTrue(orbit.IsActive);
            var seen = new bool[12];
            var art = _scope.Resolve<ArtLibrary>();
            var volume = _sprite.Surface.GetComponentInChildren<MeshFilter>();
            Matrix4x4 initialCast = volume.transform.localToWorldMatrix;
            for (int i = 0; i < 12 * 24; i++)
            {
                int index = _sprite.ViewIndex;
                Assert.AreEqual(_floor.Centre, _floor.Illustration.position);
                Assert.AreEqual(rotation, _floor.Illustration.rotation);
                Assert.Less(Vector3.Distance(player, motor.Position), .005f);
                Assert.IsFalse(Physics.Linecast(_sight.Eye.position, _floor.FocusPoint, FieldRig.BuildingMask,
                    QueryTriggerInteraction.Ignore));
                Assert.AreEqual(index > 6, _sprite.Surface.flipX);
                string name = _rows.Standing[Mathf.Min(index, 12 - index)];
                Assert.AreSame(art.Get(name), _sprite.Surface.sprite);
                Assert.AreSame(art.Shadows.Get("Idle"), volume.sharedMesh);
                Assert.AreEqual(initialCast, volume.transform.localToWorldMatrix);
                if (i % 24 == 0)
                    _frame.Capture("Mila-Turn-" + index, 1280, 720);
                seen[index] = true;
                yield return null;
            }

            CollectionAssert.DoesNotContain(seen, false);
            yield return Press(Key.V);
            Assert.IsFalse(orbit.IsActive);
            Assert.Less(Vector3.Distance(eye, _sight.Eye.position), .02f);
            yield return Press(Key.V);
            yield return Press(Key.R);
            Assert.IsFalse(orbit.IsActive);
            Assert.IsTrue(_playback.IsRotating);
            yield return Press(Key.V);
            Assert.IsTrue(orbit.IsActive);
            Assert.IsFalse(_playback.IsRotating);
            yield return Press(Key.F9);
            Assert.IsFalse(orbit.IsActive);
        }

        [UnityTest]
        public IEnumerator CrossEachTurnFromTheSameTripod()
        {
            yield return OpenMap();
            yield return Press(Key.Z);
            var drawings = _scope.Resolve<ArtLibrary>();
            Vector3 eye = _sight.Eye.position;
            bool isStudy = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";

            for (int step = 0; step < 12; step++)
            {
                int next = (step + 1) % 12;

                foreach (int angle in new[] { 0, 9, 17, 18, 22 })
                {
                    int bearing = 30 * step + angle;
                    _floor.Illustration.rotation = Quaternion.Euler(0, 180.1f - bearing, 0);
                    _sprite.Show(_playback, eye);
                    int index = step;
                    if (angle >= 18)
                    {
                        index = next;
                    }

                    Assert.AreEqual(index, _sprite.ViewIndex);
                    Assert.AreEqual(eye, _sight.Eye.position);
                    Assert.AreSame(drawings.Get(_rows.Standing[Mathf.Min(index, 12 - index)]),
                        _sprite.Surface.sprite);

                    if (isStudy || step == 0 && (angle == 17 || angle == 18))
                    {
                        _frame.Capture("arc-" + bearing.ToString("D3"), 448, 976);
                    }
                }
            }

            _floor.Illustration.rotation = Quaternion.Euler(0, 180, 0);
            _sprite.Show(_playback, eye);
            Assert.AreEqual(0, _sprite.ViewIndex);
        }

        [UnityTest]
        public IEnumerator FreezeWalkAndLightAndSwitchReliefOnTheSameDrawing()
        {
            yield return OpenMap();
            yield return Press(Key.Digit2);
            yield return Press(Key.V);
            yield return Press(Key.F);
            yield return new WaitForSeconds(1.34f);
            _devices.Aim(true, false);
            yield return null;
            var lamp = _scope.Resolve<StudyLamp>();
            Vector3 lightPosition = lamp.Position;
            Vector3 eye = _sight.Eye.position;
            int index = _sprite.ViewIndex;
            Sprite drawing = _sprite.Surface.sprite;
            Assert.IsTrue(lamp.IsMoving);
            int sample = _playback.Sample;
            if (index > 4)
            {
                sample = (sample + 2) % 4;
            }

            Assert.AreSame(_scope.Resolve<ArtLibrary>().Get(_rows.Walking[sample][1]), drawing);
            Assert.AreEqual(3, Properties().GetVector("_MilaBody").w);
            _frame.Capture("Mila-Step");
            yield return Press(Key.C);
            Assert.IsFalse(_playback.Relief);
            Assert.AreEqual(Vector4.zero, Properties().GetVector("_MilaBody"));
            Assert.AreEqual(Vector4.zero, Properties().GetVector("_MilaGrid"));
            Assert.IsFalse(_sprite.Surface.GetComponentInChildren<MeshRenderer>().enabled);
            Assert.AreEqual(ShadowCastingMode.On, _sprite.Surface.shadowCastingMode);
            yield return new WaitForSeconds(.29f);
            Assert.AreSame(drawing, _sprite.Surface.sprite);
            Assert.AreEqual(index, _sprite.ViewIndex);
            Assert.AreEqual(eye, _sight.Eye.position);
            Assert.AreEqual(lightPosition, lamp.Position);
            yield return Press(Key.C);
            Assert.IsTrue(_playback.Relief);
            Assert.AreSame(drawing, _sprite.Surface.sprite);
            _devices.Aim(false, false);
            yield return new WaitForSeconds(1.13f);
            Assert.AreNotEqual(index, _sprite.ViewIndex);
            Assert.AreNotEqual(eye, _sight.Eye.position);
            Assert.AreNotEqual(lightPosition, lamp.Position);
            yield return Press(Key.R);
            _devices.Aim(true, false);
            yield return null;
            float yaw = _playback.Yaw;
            yield return new WaitForSeconds(.31f);
            Assert.AreEqual(yaw, _playback.Yaw);
            _devices.Aim(false, false);
            yield return null;
            Assert.Greater(_playback.Yaw, yaw);
            yield return Press(Key.F9);
        }

        [UnityTest]
        public IEnumerator SeeTheSameFieldGesturesAndCraftingUnderAnOrbitingLightWithoutSpendingRealSupplies()
        {
            yield return OpenMap();
            var session = _scope.Resolve<Expedition>();
            int initial = session.Mila.Pack.Revision;
            yield return Press(Key.Tab);
            Assert.AreEqual(StudyMotion.Talk, _playback.Motion);
            Assert.IsTrue(_sprite.Poses.Motion == MilaMotion.Listen);
            yield return new WaitForSeconds(.76f);
            _frame.Capture("Mila-Field-Talk");
            CheckCaption();
            yield return Press(Key.F);
            yield return Press(Key.V);

            Key[] controls =
            {
                Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6,
                Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0
            };

            for (int i = 0; i < controls.Length; i++)
            {
                StudyMotion motion = StudyMotion.Drink + i;
                yield return Press(controls[i]);
                Assert.AreEqual(motion, _playback.Motion);
                float delay = .65f;
                if (motion == StudyMotion.Decant)
                {
                    delay = 1.372f;
                }
                else if (motion == StudyMotion.Defend)
                {
                    delay = .493f;
                }

                yield return new WaitForSeconds(delay);
                Assert.IsFalse(_sprite.Poses.Motion == MilaMotion.Listen);
                Assert.AreEqual(motion == StudyMotion.Defend, _sprite.Poses.IsRaised);
                Assert.AreEqual(motion == StudyMotion.Lunch || motion == StudyMotion.Drink,
                    _sprite.Poses.Motion == MilaMotion.Meal);
                Assert.AreEqual(motion >= StudyMotion.Bandage && motion <= StudyMotion.Tablets,
                    _sprite.Poses.Motion == MilaMotion.Treat);
                Assert.AreEqual(motion >= StudyMotion.Roll && motion <= StudyMotion.Decant,
                    _sprite.Poses.Craft.IsVisible);
                _drawing.CheckBody();
                if (motion == StudyMotion.Decant)
                {
                    Assert.IsTrue(_sprite.Poses.Craft.IsPouring);
                }

                _devices.Aim(true, false);
                yield return new WaitForSeconds(.115f);
                Sprite pose = _sprite.Surface.sprite;
                float second = _playback.Seconds;
                _frame.Capture("Mila-Field-" + motion);
                yield return Press(Key.C);
                Assert.AreEqual(second, _playback.Seconds);
                Assert.AreSame(pose, _sprite.Surface.sprite);
                Assert.IsFalse(_playback.Relief);
                yield return Press(Key.C);
                _devices.Aim(false, false);
                yield return null;
                Assert.AreEqual(initial, session.Mila.Pack.Revision);
                Assert.IsFalse(session.MilaUse.IsActive);
                Assert.IsFalse(session.Craft.IsActive);
            }

            yield return Press(Key.Tab);
            Assert.IsFalse(_playback.IsFieldPage);
            Assert.AreEqual(StudyMotion.Pose, _playback.Motion);
            Assert.IsFalse(_sprite.Poses.IsRaised);
            Assert.IsFalse(_sprite.Poses.Craft.IsVisible);
            CheckCaption();
        }

        [UnityTest]
        public IEnumerator ReplayMultipleFilterCyclesAndResetThePageWithTheScene()
        {
            yield return OpenMap();
            yield return Press(Key.Tab);
            yield return Press(Key.Digit9);
            yield return Press(Key.V);
            Vector3 start = _sight.Eye.position;
            int flows = 0;
            bool isWet = false;
            for (int frame = 0; frame < 442; frame++)
            {
                yield return null;
                if (_sprite.Poses.Craft.IsPouring && isWet == false)
                {
                    flows++;
                }

                isWet = _sprite.Poses.Craft.IsPouring;
                if (isWet)
                {
                    MilaCraft model = _sprite.Poses.Craft;
                    _drawing.CheckPose("PourWatch");
                    Assert.Less(Vector3.Distance(model.Outlet, model.Mouth), .001f);
                    Assert.Less(Vector3.Distance(model.End, model.Funnel), .001f);
                    Assert.Greater(model.Outlet.y, model.End.y);
                    Assert.Greater(Vector3.Distance(model.Grip, model.Funnel), .2f);
                    Assert.Less(Vector3.Distance(model.Grip, model.Funnel), .35f);
                }
            }

            Assert.GreaterOrEqual(flows, 3);
            Assert.Greater(Vector3.Distance(start, _sight.Eye.position), .4f);
            yield return Press(Key.F9);
            Assert.AreEqual(StudyMotion.Pose, _playback.Motion);
            Assert.IsFalse(_sprite.Poses.Craft.IsVisible);
            Assert.IsFalse(_playback.IsFieldPage);
        }

        private void CheckCaption()
        {
            GameObject band = GameObject.Find("Mila • comparison/Controls");
            Assert.IsNotNull(band);
            Canvas.ForceUpdateCanvases();
            var prompts = band.GetComponentsInChildren<UnityEngine.UI.Text>();
            Assert.AreEqual(2, prompts.Length);
            foreach (var label in prompts)
            {
                Assert.AreEqual(1, label.cachedTextGenerator.lineCount, label.text);
                Assert.LessOrEqual(label.preferredWidth, label.rectTransform.rect.width, label.text);
            }
        }

        [UnityTest]
        public IEnumerator PlayDrawnActionsWithMovingAndHandheldLights()
        {
            yield return OpenMap();
            var lamp = _scope.Resolve<StudyLamp>();
            var session = _scope.Resolve<Expedition>();
            yield return Press(Key.Digit2);
            var samples = new bool[4];
            var arms = new[] { "Front1", "Front2", "Front3", "Front4" };
            for (int i = 0; i < 42; i++)
            {
                int phase = _playback.Sample;
                samples[phase] = true;
                Assert.AreEqual(arms[phase], _sprite.Surface.sprite.name);
                yield return null;
            }
            CollectionAssert.DoesNotContain(samples, false);
            yield return Press(Key.Digit3);
            var poses = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 246; i++)
            {
                poses.Add(_sprite.Surface.sprite.name);
                yield return null;
            }

            CollectionAssert.IsSubsetOf(new[] { "Blink", "Idle", "Turn60", "Alarm" }, poses);
            yield return Press(Key.Digit4);
            Assert.AreEqual("LowFront", _sprite.Surface.sprite.name);
            Assert.AreEqual(2, Properties().GetVector("_MilaBody").w);
            yield return Press(Key.R);
            yield return Press(Key.F);
            yield return Press(Key.T);
            yield return new WaitForSeconds(1.42f);
            Assert.AreEqual("LowNear", _sprite.Surface.sprite.name);
            Assert.IsTrue(lamp.IsMoving);
            Assert.IsTrue(session.IsLampOn);
            Assert.Greater(_playback.Yaw, 15);
            _frame.Capture("Mila-Crouch");
            yield return Press(Key.F);
            Assert.IsFalse(lamp.IsEnabled);
            yield return Press(Key.F9);
            Assert.IsTrue(_playback.Relief);
            Assert.AreEqual("Idle", _sprite.Surface.sprite.name);
            Assert.AreEqual(0, _playback.Yaw);
            Assert.IsFalse(_playback.IsRotating);
            Assert.IsFalse(session.IsLampOn);
            Assert.IsFalse(lamp.IsMoving);
            Assert.IsTrue(lamp.IsEnabled);
        }

        [UnityTest]
        public IEnumerator RehearseBothWeaponsAndFreezeTheIllustratedMagazineExchange()
        {
            yield return OpenMap();
            yield return Press(Key.Digit7);
            Assert.AreEqual(StudyMotion.Pistol, _playback.Motion);
            Assert.IsTrue(_sprite.Poses.IsRaised);
            Assert.IsFalse(_sprite.Poses.Weapon.IsCarbine);
            _drawing.CheckBody();
            yield return new WaitForSeconds(.65f);
            _frame.Capture("Mila-Pistol");
            yield return Press(Key.V);
            yield return Press(Key.Digit8);
            Assert.IsTrue(_sprite.Poses.Weapon.IsCarbine);
            Assert.AreEqual(StudyMotion.Carbine, _playback.Motion);
            yield return new WaitForSeconds(.884f);
            _frame.Capture("Mila-Burst");
            yield return new WaitForSeconds(1.48f);
            _drawing.CheckPose("ReloadRifleSide");
            Transform mag = _sprite.Poses.Weapon.Frame;
            _devices.Aim(true, false);
            yield return null;
            Vector3 position = mag.position;
            Vector3 camera = _sight.Eye.position;
            yield return new WaitForSeconds(.26f);
            Assert.Less(Vector3.Distance(position, mag.position), .00001f);
            Assert.Less(Vector3.Distance(camera, _sight.Eye.position), .00001f);
            _frame.Capture("Mila-Magazine");
            yield return Press(Key.C);
            Assert.IsFalse(_playback.Relief);
            Assert.Less(Vector3.Distance(position, mag.position), .00001f);
            Assert.IsTrue(_sprite.Poses.IsRaised);
            Assert.AreEqual(Vector4.zero, Properties().GetVector("_MilaBody"));
            _devices.Aim(false, false);
            yield return new WaitForSeconds(.98f);
            Assert.IsFalse(_sprite.Surface.sprite.name.StartsWith("ReloadRifle", System.StringComparison.Ordinal));
            yield return Press(Key.F9);
            Assert.IsTrue(_playback.Relief);
            Assert.IsFalse(_sprite.Poses.IsRaised);
            Assert.AreEqual(StudyMotion.Pose, _playback.Motion);
            _drawing.CheckBody();
        }

        [UnityTest]
        public IEnumerator SwitchBetweenDrawnWeaponsOncePerChangeFromSixAngles()
        {
            yield return OpenMap();
            yield return Press(Key.Digit0);
            Assert.AreEqual(StudyMotion.Switch, _playback.Motion);
            MilaPoses hands = _sprite.Poses;
            Assert.IsTrue(hands.IsRaised);
            Assert.IsTrue(hands.Weapon.IsCarbine);
            _drawing.CheckBody();
            _devices.Aim(true, false);
            yield return null;
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            Vector3 position = _floor.Illustration.position;
            for (int i = 0; i < 6; i++)
            {
                var view = new StudyPlayback();
                view.Advance(new FieldInput { Selected = 10 }, 0);
                Vector3 look = _floor.Illustration.TransformDirection(Quaternion.AngleAxis(i * 60, Vector3.up)
                    * Vector3.forward);
                _sight.Eye.position = position + look * 2.084f + Vector3.up * 1.347f;
                _sight.Eye.LookAt(position + Vector3.up * 1.131f);
                view.Advance(default, .605f);
                int switches = 0;
                bool isRifle = true;
                for (int step = 0; step <= 36; step++)
                {
                    _sprite.Show(view, _sight.Eye.position);
                    Assert.AreEqual(MilaMotion.Switch, hands.Motion);
                    if (isRifle != hands.Weapon.IsCarbine)
                    {
                        switches++;
                        isRifle = hands.Weapon.IsCarbine;
                    }

                    Assert.AreEqual(step < 16, isRifle);
                    Assert.AreEqual(isRifle, _sprite.Surface.sprite.name.Contains("Rifle"));
                    _drawing.CheckBody();
                    if (isSeries && step % 3 == 0 || i == 1 && (step == 6 || step == 21 || step == 33))
                    {
                        _frame.Capture($"Mila-Swap-{i}-{step:D2}");
                    }

                    view.Advance(default, .594f / 36);
                }

                Assert.AreEqual(1, switches);
            }

            Assert.IsFalse(hands.Weapon.IsCarbine);
            yield return Press(Key.Digit7);
            Assert.IsFalse(hands.Weapon.IsCarbine);
            _drawing.CheckBody();
        }

        [UnityTest]
        public IEnumerator MarchUnderTheCarbineAtEachBearingWithoutSpinningTheGunTowardTheCamera()
        {
            yield return OpenMap();
            var view = new StudyPlayback();
            view.Advance(new FieldInput { Selected = 9 }, 0);
            bool isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";

            for (int step = 0; step < 4; step++)
            {
                Vector3 aim = Vector3.zero;
                for (int bearing = 0; bearing < 8; bearing++)
                {
                    _floor.Illustration.rotation = Quaternion.Euler(0, 180f + 45f * bearing, 0);
                    _sprite.Show(view, _sight.Eye.position);
                    int column = Mathf.Min(bearing, 8 - bearing);
                    int phase = step;
                    if (bearing > 0 && bearing < 4)
                    {
                        phase = (step + 2) % 4;
                    }

                    string expected = _rows.Patrol[phase][column];
                    _drawing.CheckPose(expected);
                    _drawing.CheckBody();
                    Assert.IsNull(Properties().GetTexture("_Steps"));
                    Vector3 grip = _sprite.Poses.Weapon.Frame.forward;
                    Vector3 local = _floor.Illustration.InverseTransformDirection(grip);

                    if (bearing == 0)
                    {
                        aim = local;
                    }
                    else
                    {
                        Assert.Less(Vector3.Distance(aim, local), .005f);
                    }


                    if (isSeries || bearing == 2 && step == 0)
                    {
                        _frame.Capture("Mila-Carry-" + step + "-" + bearing, 545, 937);
                    }
                }

                view.Advance(default, 1.0002f / 5.2f);
            }

            yield return Press(Key.Digit9);
            Assert.AreEqual(StudyMotion.Escort, _playback.Motion);
            Assert.IsTrue(_sprite.Poses.IsRaised);
            Assert.IsTrue(_sprite.Poses.Weapon.IsCarbine);
            yield return Press(Key.C);
            Assert.AreEqual(Vector4.zero, Properties().GetVector("_MilaBody"));
            yield return Press(Key.Digit2);
            Assert.AreEqual(Vector4.zero, Properties().GetVector("_StepCut"));
            Assert.IsFalse(_sprite.Poses.IsRaised);
            _drawing.CheckBody();
        }

        [UnityTest]
        public IEnumerator MoveTheLegsInProfileFromTheFrontAndFromBehind()
        {
            yield return OpenMap();
            bool isStudy = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            var volume = _sprite.Surface.GetComponentInChildren<MeshFilter>();
            var art = _scope.Resolve<ArtLibrary>();

            foreach (Key key in new[] { Key.Digit5, Key.Digit6 })
            {
                yield return Press(key);
                bool isRunning = key == Key.Digit5;
                StudyMotion motion = StudyMotion.Sneak;
                string[][] rows = _rows.Creeping;

                if (isRunning)
                {
                    motion = StudyMotion.Run;
                    rows = _rows.Running;
                }

                Assert.AreEqual(motion, _playback.Motion);
                _frame.Capture("Mila-" + motion);
                yield return Press(Key.Z);
                _devices.Aim(true, false);
                yield return null;
                float phase = _playback.Phase;
                Sprite frozen = _sprite.Surface.sprite;
                yield return new WaitForSeconds(.19f);
                Assert.AreSame(frozen, _sprite.Surface.sprite);
                Assert.AreEqual(phase, _playback.Phase);

                for (int step = 0; step < 8; step++)
                {
                    int column = Mathf.Min(step, 8 - step);
                    _floor.Illustration.rotation = Quaternion.Euler(0, 180f - 45f * step, 0);
                    _sprite.Show(_playback, _sight.Eye.position);
                    string[] row = rows[_playback.Sample];
                    int arm = _playback.Sample;
                    if (step > 4)
                    {
                        arm = (arm + 2) % 4;
                    }

                    Assert.AreEqual(rows[arm][column], _sprite.Surface.sprite.name);
                    Assert.AreSame(art.Shadows.Get(row[0]), volume.sharedMesh);
                    bool isFlipped = step > 4;
                    if (_sprite.Surface.sprite.name == "Front4" || _sprite.Surface.sprite.name == "Away4")
                    {
                        isFlipped = isFlipped == false;
                    }

                    Assert.AreEqual(isFlipped, _sprite.Surface.flipX);

                    if (isStudy || step == 2 || step == 4)
                    {
                        _frame.Capture("Mila-" + motion + "-" + step, 520, 960);
                    }
                }

                CheckStride(rows, motion, isRunning, isStudy);

                _devices.Aim(false, false);
                yield return new WaitForSeconds(.26f);
                Assert.AreNotEqual(phase, _playback.Phase);
                yield return Press(Key.Digit1);
                Assert.AreEqual(Vector4.zero, Properties().GetVector("_MilaStride"));
            }
        }

        [UnityTest]
        public IEnumerator CastFromOverheadAndKeepTheShadowStillWhileTheViewerMoves()
        {
            yield return OpenMap();
            yield return Press(Key.Z);
            Camera camera = Camera.main;
            var volume = _sprite.Surface.GetComponentInChildren<MeshRenderer>();
            Vector3 centre = _floor.Centre;
            var active = new System.Collections.Generic.List<Light>();
            Light lamp = LightTheFloor(active);
            try
            {
                camera.transform.position = centre + new Vector3(.35f, 2.6f, -1.65f);
                camera.transform.LookAt(centre + Vector3.up * .32f);
                _sprite.Show(_playback, camera.transform.position);
                _frame.Capture("Mila-Ceiling", 960, 960);
                _sprite.Surface.enabled = false;
                Color32[] first = _frame.ReadScene(camera);
                _frame.Capture("Mila-Cast", 800, 800);
                _sprite.Show(_playback, centre + Vector3.forward * 2.5f);
                Assert.AreEqual(6, _sprite.ViewIndex);
                Color32[] after = _frame.ReadScene(camera);
                volume.enabled = false;
                Color32[] bare = _frame.ReadScene(camera);
                int covered = 0;
                int changed = 0;

                for (int i = 0; i < first.Length; i++)
                {
                    if (bare[i].g - first[i].g > 12)
                    {
                        covered++;

                        if (Mathf.Abs(after[i].g - first[i].g) > 10)
                        {
                            changed++;
                        }
                    }
                }

                Assert.Greater(covered, 820, "The shadow disappeared under a ceiling light.");
                Assert.Less(changed, covered * .12f, "The viewing angle changed the actual floor shadow.");
                CheckArmedShadow(camera, lamp, volume);
            }
            finally
            {
                _sprite.Surface.enabled = true;
                volume.enabled = true;

                RestoreLights(active, lamp);
            }
        }

        [UnityTest]
        public IEnumerator MoveSmallEyeReflectionsWithTheLampAndHideThemUnderClosedLids()
        {
            yield return OpenMap();
            yield return Press(Key.Z);
            Camera camera = Camera.main;
            Vector3 face = _floor.Centre + Vector3.up * 1.468f;
            camera.transform.position = face + Vector3.back * 1.12f;
            camera.transform.LookAt(face);
            camera.fieldOfView = 28;
            _sprite.Show(_playback, camera.transform.position);
            Light lamp = GameObject.Find("Mila • test light").GetComponent<Light>();
            var props = Properties();
            Vector4 irises = props.GetVector("_MilaPupils");
            Assert.Greater(irises.x, 100);
            Assert.Greater(irises.z, irises.x + 35);

            lamp.intensity = 5.57f;
            lamp.transform.position = face + new Vector3(-1.26f, .52f, -1.32f);
            lamp.transform.LookAt(face);
            _frame.Capture("Mila-Eyes-Left", 720, 720);
            float left = GetReflectionCentre(camera, irises);
            lamp.transform.position = face + new Vector3(1.26f, .52f, -1.32f);
            lamp.transform.LookAt(face);
            _frame.Capture("Mila-Eyes-Right", 720, 720);
            float right = GetReflectionCentre(camera, irises);
            Assert.Greater(right - left, 1.2f);

            var holder = new GameObject("Blink");
            holder.transform.position = _floor.Centre;
            var actor = new PaperActor(_scope.Resolve<ArtLibrary>(), holder.transform, 1.77f, "Idle", true);
            _sprite.Surface.enabled = false;
            actor.ShowExpression("Idle", Mood.Listening, 0, true, .6f, true);
            _frame.Capture("Mila-Eyes-Shut", 720, 720);
            actor.Surface.GetPropertyBlock(props);
            Color32[] before = _frame.ReadScene(camera);
            props.SetVector("_MilaPupils", Vector4.zero);
            actor.Surface.SetPropertyBlock(props);
            Color32[] after = _frame.ReadScene(camera);
            int variation = 0;
            for (int i = 0; i < before.Length; i++)
            {
                if (Mathf.Abs(before[i].r - after[i].r) > 5)
                {
                    variation++;
                }
            }

            Assert.Less(variation, 5);
            Object.Destroy(holder);
        }

        private float GetReflectionCentre(Camera camera, Vector4 irises)
        {
            const int Size = 384;
            var props = Properties();
            props.SetVector("_MilaPupils", irises);
            _sprite.Surface.SetPropertyBlock(props);
            Color32[] lit = _frame.ReadScene(camera);
            props.SetVector("_MilaPupils", Vector4.zero);
            _sprite.Surface.SetPropertyBlock(props);
            Color32[] matte = _frame.ReadScene(camera);
            props.SetVector("_MilaPupils", irises);
            _sprite.Surface.SetPropertyBlock(props);
            int highlights = 0;
            int x = 0;

            for (int i = 0; i < lit.Length; i++)
            {
                int column = i % Size;
                if (column < Size / 2 && lit[i].r - matte[i].r > 15)
                {
                    x += column;
                    highlights++;
                }
            }

            Assert.That(highlights, Is.InRange(4, 120));
            return (float)x / highlights;
        }

        private void CheckStride(string[][] rows, StudyMotion motion, bool isRunning, bool isStudy)
        {
            float interval = 1f / 10.4f;

            if (isRunning)
            {
                interval = 1f / 21f;
            }

            var playback = new StudyPlayback();
            playback.Advance(new FieldInput { Selected = (int)motion + 1 }, 0);
            var volume = _sprite.Surface.GetComponentInChildren<MeshRenderer>();
            Transform model = _floor.Illustration;

            for (int tick = 0; tick < 8; tick++)
            {
                foreach (int side in new[] { 0, 1, 2, 4 })
                {
                    model.rotation = Quaternion.Euler(0, 180f - 45f * side, 0);
                    _sprite.Show(playback, _sight.Eye.position);
                    Assert.AreEqual(rows[playback.Sample][side], _sprite.Surface.sprite.name);
                    var projected = new MaterialPropertyBlock();
                    volume.GetPropertyBlock(projected);
                    var art = _scope.Resolve<ArtLibrary>();
                    Assert.AreSame(art.Shadows.Get(rows[playback.Sample][0]),
                        volume.GetComponent<MeshFilter>().sharedMesh);
                    Assert.AreEqual(Vector4.zero, projected.GetVector("_MilaStride"));
                    Assert.AreEqual(Vector4.zero, Properties().GetVector("_StepCut"));

                    if (isStudy == false)
                    {
                        continue;
                    }

                    string name = "step-" + motion + "-" + side + "-" + tick;
                    _frame.Capture(name, 508, 952);

                    if (side == 0 && tick == 0)
                    {
                        volume.enabled = false;
                        _frame.Capture(name + "-nocast", 508, 952);
                        volume.enabled = true;
                    }
                }

                playback.Advance(default, interval);
            }
        }

        private MaterialPropertyBlock Properties()
        {
            var block = new MaterialPropertyBlock();
            _sprite.Surface.GetPropertyBlock(block);
            return block;
        }

        private IEnumerator OpenMap()
        {
            Time.captureDeltaTime = Step;
            Time.timeScale = 1;
            var preview = new MilaPreview();
            yield return preview.Open();
            yield return null;
            yield return null;
            Assert.AreEqual("Playground", SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, SceneManager.sceneCount);
            var range = Object.FindAnyObjectByType<RangeScope>();
            Assert.IsNotNull(range);
            _scope = range.Container;
            Assert.IsFalse(_scope.TryResolve<RangePresenter>(out _));
            _devices = new VirtualInput();
            _floor = _scope.Resolve<StudyFloor>();
            _playback = _scope.Resolve<StudyPlayback>();
            _sprite = _scope.Resolve<MilaIllustration>();
            _drawing = new MilaInkCheck(_scope.Resolve<ArtLibrary>(), _sprite.Surface);
            _drawing.CheckBody();
            Assert.IsFalse(_scope.TryResolve<PlayerAssist>(out _));
            Assert.IsNull(_scope.Resolve<FieldRig>().Camera.transform.Find("Player • assist"));
            _sight = _scope.Resolve<PlayerSight>();
            yield return new WaitForSeconds(.113f);
        }

        private IEnumerator Press(Key key)
        {
            _devices.Keys(key);
            yield return null;
            _devices.Keys();
            yield return new WaitForSeconds(.115f);
        }

        private Vector3 GetBearing(float degrees)
        {
            return Quaternion.AngleAxis(degrees, Vector3.up) * Vector3.forward + Vector3.up * 1.65f;
        }
    }
}
#endif
