#if UNITY_EDITOR
using System.Collections;
using Landing.Application;
using Landing.Entry;
using Landing.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class MilaStudyTests
    {
        private const string ScenePath = "Assets/Scenes/MilaComparison.unity";
        private const float Step = 1f / 60;
        private const int TimeoutSeconds = 60;
        private readonly GameFrame _frame = new GameFrame();
        private IObjectResolver _scope;
        private VirtualInput _devices;
        private StudyFloor _floor;
        private StudyPlayback _playback;
        private MilaIllustration _sprite;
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

        [Test]
        public void VisitEachHeadingInBothDirectionsAndHoldAtTheBoundary()
        {
            var views = new DirectionalFrames();
            Assert.AreEqual(64, DirectionalFrames.Count);

            for (int i = 0; i < DirectionalFrames.Count; i++)
            {
                Assert.AreEqual(i, views.Select(GetBearing(i)));
                Assert.AreEqual(i, views.Select(GetBearing(i + .6f)));
            }

            Assert.AreEqual(0, views.Select(GetBearing(63.65f)));
            Assert.AreEqual(0, views.Select(GetBearing(-.6f)));

            for (int i = DirectionalFrames.Count - 1; i >= 0; i--)
            {
                Assert.AreEqual(i, views.Select(GetBearing(i)));
                Assert.AreEqual(i, views.Select(GetBearing(i - .6f)));
            }

            Assert.AreEqual(1, views.Select(GetBearing(.64f)));
            Assert.AreEqual(1, views.Select(GetBearing(.42f)));
            Assert.AreEqual(1, views.Select(Vector3.up));
            Assert.AreEqual(0, views.Select(GetBearing(.36f)));
            views.Reset();
            Assert.AreEqual(1, views.Select(GetBearing(.55f)));
        }

        [UnityTest]
        public IEnumerator KeepTheSpriteStillWhenLookingAroundAndChangeViewsWhenWalking()
        {
            yield return OpenMap();
            Transform sprite = _floor.Illustration;
            Transform model = _floor.Model;
            Vector3 position = sprite.position;
            Quaternion rotation = sprite.rotation;
            float yaw = _sight.Yaw;
            int first = _sprite.ViewIndex;
            Assert.IsTrue(sprite.gameObject.activeSelf && model.gameObject.activeSelf);
            Assert.AreEqual(sprite.position.y, model.position.y, .005f);
            Assert.Less(sprite.position.x, _floor.Centre.x);
            Assert.Greater(model.position.x, _floor.Centre.x);
            Assert.AreEqual(rotation, model.rotation);
            Assert.IsNull(sprite.GetComponentInChildren<SkinnedMeshRenderer>());
            Assert.IsNull(sprite.GetComponentInParent<Canvas>());
            Assert.IsFalse(_scope.TryResolve<MilaPawn>(out _));
            Mesh sheet = sprite.GetComponent<MeshFilter>().sharedMesh;
            Assert.IsTrue(sheet.bounds.Contains(Vector3.up));
            _frame.Capture("Mila-Comparison");

            _devices.Aim(false, false, 105, -54);
            yield return null;
            _devices.Aim(false, false);
            yield return null;
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(_sight.Yaw, yaw)), 4);
            Assert.AreEqual(first, _sprite.ViewIndex);

            _devices.Keys(Key.D);
            yield return new WaitForSeconds(.23f);
            _devices.Keys();
            yield return null;
            Assert.AreNotEqual(first, _sprite.ViewIndex);
            Assert.AreEqual(position, sprite.position);
            Assert.AreEqual(rotation, sprite.rotation);
            Assert.AreEqual(rotation, model.rotation);

            yield return Press(Key.F9);
            yield return Press(Key.C);
            Assert.IsTrue(sprite.gameObject.activeSelf);
            Assert.IsFalse(model.gameObject.activeSelf);
            Assert.AreEqual(_floor.Centre, sprite.position);
            Assert.AreEqual(0, _sprite.ViewIndex);
            _devices.Scroll(-1);
            yield return null;
            _devices.Scroll(0);
            yield return null;
            Assert.AreEqual(1, _sprite.ViewIndex);
            rotation = sprite.rotation;

            yield return Press(Key.C);
            Assert.IsFalse(sprite.gameObject.activeSelf);
            Assert.IsTrue(model.gameObject.activeSelf);
            Assert.AreEqual(_floor.Centre, model.position);
            Assert.AreEqual(rotation, model.rotation);

            yield return Press(Key.C);
            Assert.AreEqual(StudyLayout.Pair, _playback.Layout);
            Assert.AreEqual(position, sprite.position);
            yield return Press(Key.F9);
        }

        [UnityTest]
        public IEnumerator MoveTheObserverThroughEverySectorWithBothSubjectsFixed()
        {
            yield return OpenMap();
            yield return Press(Key.C);
            var orbit = _scope.Resolve<StudyOrbit>();
            var motor = _scope.Resolve<PlayerMotor>();
            Vector3 position = _floor.Illustration.position;
            Quaternion rotation = _floor.Illustration.rotation;
            Vector3 player = motor.Position;
            Vector3 eye = _sight.Eye.position;
            var seen = new bool[DirectionalFrames.Count];
            int previous = _sprite.ViewIndex;
            Time.captureDeltaTime = 1f / 24;
            yield return Press(Key.V);
            Assert.IsTrue(orbit.IsActive);
            const int RevolutionFrames = 12 * 24;

            for (int i = 0; i < RevolutionFrames; i++)
            {
                int index = _sprite.ViewIndex;
                Assert.IsTrue(index == previous || index == (previous + 1) % DirectionalFrames.Count);
                Assert.AreEqual(position, _floor.Illustration.position);
                Assert.AreEqual(rotation, _floor.Illustration.rotation);
                Assert.AreEqual(rotation, _floor.Model.rotation);
                Assert.Less(Vector3.Distance(player, motor.Position), .005f);
                Assert.IsFalse(Physics.Linecast(_sight.Eye.position, _floor.FocusPoint, FieldRig.BuildingMask,
                    QueryTriggerInteraction.Ignore));
                seen[index] = true;
                previous = index;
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
            Assert.AreEqual(StudyLayout.Pair, _playback.Layout);
        }

        [UnityTest]
        public IEnumerator HoldOneStepAtTheSameAngleAndToggleOnlyTheRepresentation()
        {
            yield return OpenMap();
            yield return Press(Key.Digit2);
            yield return Press(Key.V);
            yield return Press(Key.F);
            yield return new WaitForSeconds(.45f);
            _devices.Aim(true, false);
            yield return null;
            yield return Press(Key.C);
            Assert.AreEqual(StudyLayout.Sprite, _playback.Layout);
            Vector3 eye = _sight.Eye.position;
            int index = _sprite.ViewIndex;
            int sample = _playback.Sample;
            var lamp = _scope.Resolve<StudyLamp>();
            Vector3 lightPosition = lamp.Position;
            Assert.IsTrue(lamp.IsMoving);
            Assert.Greater(sample, 1);
            Assert.AreEqual(_floor.Centre, _floor.Illustration.position);
            yield return new WaitForSeconds(.29f);
            yield return Press(Key.C);
            Assert.AreEqual(StudyLayout.Model, _playback.Layout);
            Assert.AreEqual(_floor.Centre, _floor.Model.position);
            yield return new WaitForSeconds(.21f);
            yield return Press(Key.C);
            Assert.AreEqual(StudyLayout.Sprite, _playback.Layout);
            Assert.AreEqual(index, _sprite.ViewIndex);
            Assert.AreEqual(sample, _playback.Sample);
            Assert.AreEqual(eye, _sight.Eye.position);
            Assert.AreEqual(lightPosition, lamp.Position);
            _devices.Aim(false, false);
            yield return new WaitForSeconds(.27f);
            Assert.AreNotEqual(sample, _playback.Sample);
            Assert.AreNotEqual(index, _sprite.ViewIndex);
            Assert.AreNotEqual(eye, _sight.Eye.position);
            Assert.AreNotEqual(lightPosition, lamp.Position);
            yield return Press(Key.C);
            yield return Press(Key.C);
            Assert.AreEqual(StudyLayout.Pair, _playback.Layout);

            yield return Press(Key.R);
            _devices.Aim(true, false);
            yield return null;
            float rotation = _playback.Yaw;
            yield return new WaitForSeconds(.31f);
            Assert.AreEqual(rotation, _playback.Yaw);
            _devices.Aim(false, false);
            yield return null;
            Assert.Greater(_playback.Yaw, rotation);
            yield return Press(Key.F9);
        }

        [UnityTest]
        public IEnumerator PlayMatchingPosesWithMovingAndHandheldLights()
        {
            yield return OpenMap();
            var assets = _scope.Resolve<StudyAssets>();
            var lamp = _scope.Resolve<StudyLamp>();
            var session = _scope.Resolve<Expedition>();
            Material material = _floor.Illustration.GetComponent<MeshRenderer>().sharedMaterial;
            MeshFilter filter = _floor.Illustration.GetComponent<MeshFilter>();
            Mesh standing = filter.sharedMesh;
            SkinnedMeshRenderer tail = FindPart("CH_Mila_Tail");
            SkinnedMeshRenderer face = FindPart("CH_Mila_Face");
            Assert.AreEqual(100, tail.GetBlendShapeWeight(0), .1f);
            Assert.AreSame(assets.GetInk(0), material.GetTexture("_Paint"));
            Assert.AreEqual(Vector4.zero, material.GetVector("_ArmCentres"));

            yield return Press(Key.Digit2);
            var samples = new bool[StudyPlayback.SampleCount];
            int frames = Mathf.CeilToInt(1.05f / Step);

            for (int i = 0; i < frames; i++)
            {
                int sample = _playback.Sample;
                samples[sample] = true;
                Assert.AreSame(assets.GetInk(sample), material.GetTexture("_Paint"));
                Assert.AreSame(assets.GetSurface(sample), material.GetTexture("_Surface"));
                Assert.AreEqual(assets.GetLegCentres(sample), material.GetVector("_LegCentres"));
                Assert.AreEqual(0, tail.GetBlendShapeWeight(0), .1f);
                yield return null;
            }

            for (int sample = 1; sample <= 8; sample++)
            {
                Assert.IsTrue(samples[sample]);
            }

            yield return Press(Key.Digit3);
            frames = Mathf.CeilToInt(4.05f / Step);

            for (int i = 0; i < frames; i++)
            {
                samples[_playback.Sample] = true;

                if (_playback.Sample == 10)
                {
                    Assert.AreEqual(100, face.GetBlendShapeWeight(0), .1f);
                }

                yield return null;
            }

            for (int sample = 9; sample <= 13; sample++)
            {
                Assert.IsTrue(samples[sample]);
            }

            yield return Press(Key.Digit4);
            Assert.AreEqual(14, _playback.Sample);
            Assert.AreEqual(89, face.GetBlendShapeWeight(1), .1f);
            Assert.AreSame(assets.GetSurface(14), material.GetTexture("_Surface"));
            Assert.AreEqual(assets.CrouchArmCentres, material.GetVector("_ArmCentres"));
            Assert.AreNotSame(standing, filter.sharedMesh);
            Assert.AreEqual(1, filter.sharedMesh.subMeshCount);
            Assert.AreEqual(standing.GetIndexCount(0), filter.sharedMesh.GetIndexCount(0));
            Assert.Greater(filter.sharedMesh.vertexCount, standing.vertexCount);

            yield return Press(Key.R);
            yield return Press(Key.F);
            yield return Press(Key.T);
            yield return new WaitForSeconds(.8f);
            Assert.IsTrue(lamp.IsMoving);
            Assert.IsTrue(session.IsLampOn);
            Assert.Greater(_playback.Yaw, 15);
            Assert.AreEqual(_floor.Illustration.rotation, _floor.Model.rotation);
            yield return Press(Key.F);
            Assert.IsFalse(lamp.IsEnabled);

            yield return Press(Key.F9);
            Assert.AreEqual(0, _playback.Sample);
            Assert.AreSame(standing, filter.sharedMesh);
            Assert.AreEqual(Vector4.zero, material.GetVector("_ArmCentres"));
            Assert.AreEqual(0, _playback.Yaw);
            Assert.IsFalse(_playback.IsRotating);
            Assert.IsFalse(session.IsLampOn);
            Assert.IsFalse(lamp.IsMoving);
            Assert.IsTrue(lamp.IsEnabled);
            Assert.AreEqual(100, tail.GetBlendShapeWeight(0), .1f);
        }

        private IEnumerator OpenMap()
        {
            Time.captureDeltaTime = Step;
            Time.timeScale = 1;
            var parameters = new LoadSceneParameters(LoadSceneMode.Single);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, parameters);
            float timeout = Time.realtimeSinceStartup + TimeoutSeconds;

            while (SceneManager.GetSceneByName("Playground").isLoaded == false &&
                Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            yield return null;
            yield return null;
            var range = Object.FindAnyObjectByType<RangeScope>();
            Assert.IsNotNull(range);
            Assert.IsInstanceOf<MilaComparisonScope>(range.Parent);
            _scope = range.Container;
            _devices = new VirtualInput();
            _floor = _scope.Resolve<StudyFloor>();
            _playback = _scope.Resolve<StudyPlayback>();
            _sprite = _scope.Resolve<MilaIllustration>();
            _sight = _scope.Resolve<PlayerSight>();
            yield return null;
        }

        private IEnumerator Press(Key key)
        {
            _devices.Keys(key);
            yield return null;
            _devices.Keys();
            yield return null;
        }

        private Vector3 GetBearing(float sector)
        {
            float angle = sector * DirectionalFrames.Angle * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Sin(angle), 1.65f, Mathf.Cos(angle));
        }

        private SkinnedMeshRenderer FindPart(string name)
        {
            foreach (SkinnedMeshRenderer part in _floor.Model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (part.name == name)
                {
                    return part;
                }
            }

            throw new MissingReferenceException(name);
        }
    }
}
#endif
