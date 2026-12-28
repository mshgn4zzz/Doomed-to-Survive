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
    public class FirstPersonTests : LiveRun
    {
        private Transform _grip;
        private Camera _camera;
        private WeaponCycle _arms;
        private bool _isRecording;

        [UnityTest]
        public IEnumerator MoveAllThreeGunsFromSightsToFireToReloadToShove()
        {
            PrepareBench();
            yield return ShootAndRefill(WeaponId.Pistol, Key.Digit1);
            yield return ShootAndRefill(WeaponId.Carbine, Key.Digit2);
            yield return ShootAndRefill(WeaponId.Pump, Key.Digit3);
        }

        [UnityTest]
        public IEnumerator SwingBothWaysAndWindUpEachHeavyBlow()
        {
            PrepareBench();
            yield return CheckMelee(WeaponId.Knife, Key.Digit4);
            yield return CheckMelee(WeaponId.Hatchet, Key.Digit5);
            yield return CheckMelee(WeaponId.Pipe, Key.Digit6);
        }

        [UnityTest]
        public IEnumerator LockThePistolOpenAndWorkTheCarbineBoltOnlyWhenDry()
        {
            PrepareBench();
            yield return Draw(WeaponId.Pistol, Key.Digit1);
            yield return EmptyAndCycle("Pistol/Pistol.Slide");
            yield return Draw(WeaponId.Carbine, Key.Digit2);
            yield return EmptyAndCycle("Carbine/Carbine.Bolt");
        }

        [UnityTest]
        public IEnumerator KeepTheTubePresentedBetweenShellsAndOnlyShowTheLiveRoundAtTheGate()
        {
            PrepareBench();
            yield return Draw(WeaponId.Pump, Key.Digit3);
            Weapon gun = _arms.Current;

            for (int i = 0; i < gun.Capacity; i++)
            {
                Assert.IsTrue(gun.TryFire());
            }

            Transform shell = _grip.Find("Pump/Pump.Shell");
            Assert.IsFalse(shell.gameObject.activeInHierarchy);
            yield return Tap(Key.R);
            int seats = 0;
            int rounds = 0;
            int ticks = 0;
            bool isCarrying = false;

            while (_arms.Action == WeaponMotion.Reload && ticks < 205)
            {
                if (shell.gameObject.activeInHierarchy)
                {
                    Assert.IsTrue(_grip.Find("FeedShell").gameObject.activeInHierarchy);
                    Assert.IsTrue(_arms.GetPhase() < WeaponCycle.InsertPoint);
                    Vector3 middle = shell.TransformPoint(0, -.009f, .118f);

                    if (isCarrying == false)
                    {
                        rounds++;
                        isCarrying = true;
                    }

                    if (_arms.GetPhase() > .463f)
                    {
                        Vector3 spot = _camera.WorldToViewportPoint(middle);
                        Assert.That(spot.x, Is.InRange(.17f, .77f));
                        Assert.That(spot.y, Is.InRange(.221f, .797f));
                    }
                }
                else
                {
                    isCarrying = false;
                }

                if (_arms.IsFirstShell == false && _arms.IsLastShell == false)
                {
                    Assert.Less(Vector3.Angle(_grip.up, Vector3.down), 85);
                }

                if (gun.Loaded > seats)
                {
                    seats++;
                    Assert.IsFalse(shell.gameObject.activeInHierarchy);
                }

                ticks++;
                yield return null;
            }

            Assert.AreEqual(gun.Capacity, seats);
            Assert.AreEqual(seats, rounds);
            Assert.AreEqual(WeaponMotion.Ready, _arms.Action);
            Assert.IsFalse(shell.gameObject.activeInHierarchy);
            Assert.Less(Vector3.Angle(_grip.up, Vector3.up), 12);
            Assert.IsTrue(_grip.Find("Support").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator StartTheSpentCartridgeAtThePortForNormalAndWideFieldsOfView()
        {
            PrepareBench();
            yield return Draw(WeaponId.Carbine, Key.Digit2);
            var hands = Scope.Resolve<PaperHands>();
            Camera field = Scope.Resolve<FieldRig>().Camera;
            Transform pivot = hands.Camera.transform.Find("Grip");
            foreach (float aspect in new[] { 4f / 3, 16f / 9, 21f / 9 })
            {
                field.aspect = aspect;
                foreach (float lens in new[] { 50f, 76f, 92f })
                {
                    field.fieldOfView = lens;
                    Vector3 port = hands.Camera.WorldToViewportPoint(pivot.TransformPoint(.037f, .11f, .114f));
                    float screen = .5f + (port.x - .5f) * (16f / 9) / aspect;
                    Vector3 ejected = field.WorldToViewportPoint(hands.GetEjectionPoint());
                    Assert.AreEqual(screen, ejected.x, .001f);
                    Assert.AreEqual(port.y, ejected.y, .001f);
                    Assert.AreEqual(port.z, ejected.z, .001f);
                }
            }

            field.ResetAspect();
        }

        [UnityTest]
        public IEnumerator LetLocalLightsReflectFromHandsWhileKeepingTheWorldAndArsenalSeparate()
        {
            PrepareBench();
            yield return Draw(WeaponId.Carbine, Key.Digit2);
            PaperHands hands = Scope.Resolve<PaperHands>();
            Assert.Less(Vector3.Distance(_camera.transform.position, Sight.Eye.position), .0001f);
            Assert.AreEqual(1 << FieldRig.ModelLayer, _camera.cullingMask);
            Assert.AreEqual(0, Sight.Eye.GetComponent<Camera>().cullingMask & _camera.cullingMask);
            Assert.Greater(_camera.transform.InverseTransformPoint(hands.GetBarrel()).z, .88f);
            Vector3 breach = _camera.transform.InverseTransformPoint(hands.GetEjectionPoint());
            Assert.That(breach.z, Is.InRange(.31f, .55f));
            Assert.Greater(breach.x, .08f);
            float unlit = ReadLightBalance();
            Frame.Capture("hands-cold");
            var lamp = new GameObject("Local amber test light").AddComponent<Light>();

            try
            {
                lamp.type = LightType.Point;
                lamp.range = 2.64f;
                lamp.intensity = 5.2f;
                lamp.color = new Color(1, .32f, .03f);
                lamp.transform.position = Sight.Eye.TransformPoint(.37f, .26f, .218f);
                float reflected = ReadLightBalance();
                Frame.Capture("hands-amber");
                Assert.Greater(reflected, unlit + 7);
                lamp.enabled = false;
                Assert.AreEqual(unlit, ReadLightBalance(), .1f);
            }
            finally
            {
                Object.Destroy(lamp.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator StopTheHatchetAtTheReticleAndKickItBackFromConcrete()
        {
            PrepareBench();
            yield return Draw(WeaponId.Hatchet, Key.Digit5);
            Quaternion initial = Sight.Bore;
            var slab = new GameObject("Contact stop").AddComponent<BoxCollider>();

            try
            {
                slab.size = new Vector3(2, 2, .14f);
                slab.transform.position = Sight.Eye.position + Sight.Eye.forward * 1.32f;
                Physics.SyncTransforms();
                Devices.Aim(false, true);
                yield return AwaitCondition(() => _arms.Action == WeaponMotion.Heavy, .18f, "No heavy attack");
                Devices.Aim(false, false);
                yield return AwaitCondition(() => _arms.IsRebounding, .72f, "The axe missed the wall");
                Assert.IsTrue(_arms.IsSolidHit);
                Assert.IsTrue(_grip.Find("Fist").gameObject.activeInHierarchy);
                Assert.IsTrue(_grip.Find("Brace").gameObject.activeInHierarchy);
                Assert.AreEqual(_arms.GetPhase(), _arms.ImpactPhase);
                Vector3 edge = _grip.TransformPoint(0, .299f, .173f);
                Vector3 view = _camera.WorldToViewportPoint(edge);
                Assert.AreEqual(.5f, view.x, .004f);
                Assert.AreEqual(.5f, view.y, .004f);
                Assert.Greater(view.z, .83f);
                Frame.Capture("hatchet-at-contact");
                Vector3 stop = _grip.localPosition;
                yield return new WaitForSeconds(.033f);
                Assert.Less(Vector3.Distance(stop, _grip.localPosition), .001f);
                yield return new WaitForSeconds(.137f);
                Assert.Less(_grip.localPosition.z, stop.z - .062f);
                Assert.Greater(_grip.localPosition.y, stop.y);
                Assert.Greater(_grip.localPosition.x, 0);
                Assert.Less(Quaternion.Angle(initial, Sight.Bore), .04f);
                Frame.Capture("hatchet-wall-rebound");
            }
            finally
            {
                Object.Destroy(slab.gameObject);
            }

            yield return WaitUntilReady();
            Assert.IsFalse(_arms.IsSolidHit);
            Assert.AreEqual(0, _arms.ImpactPhase);
            Assert.IsFalse(_grip.Find("Brace").gameObject.activeInHierarchy);
        }

        private void PrepareBench()
        {
            PrepareArena();
            _camera = Scope.Resolve<PaperHands>().Camera;
            _arms = Session.Arms;
            _grip = _camera.transform.Find("Grip");
            _isRecording = System.Environment.GetEnvironmentVariable("MOTION_SHEETS") == "1";
            Assert.IsNotNull(_grip);
            Motor.Warp(new Vector3(0, .05f, -8));
            LookAt(new Vector3(0, 1.55f, 4));
        }

        private float ReadLightBalance()
        {
            var strip = new Texture2D(640, 342, TextureFormat.RGBA32, false);
            RenderTexture previous = RenderTexture.active;

            try
            {
                _camera.Render();
                RenderTexture.active = _camera.targetTexture;
                strip.ReadPixels(new Rect(780, 78, strip.width, strip.height), 0, 0);
                Color32[] pixels = strip.GetPixels32();
                int total = 0;
                int count = 0;

                foreach (Color32 pixel in pixels)
                {
                    if (pixel.a >= 224)
                    {
                        total += pixel.r - pixel.b;
                        count++;
                    }
                }

                Assert.Greater(count, 10000);
                return total / (float)count;
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(strip);
            }
        }

        private IEnumerator Draw(WeaponId id, Key key)
        {
            yield return Tap(key);
            yield return WaitUntilReady();
            Assert.AreEqual(id, _arms.Current.Id);
            Transform held = _grip.Find(id.ToString());
            Assert.IsNotNull(held);
            Assert.IsTrue(held.gameObject.activeInHierarchy);
            Assert.IsNotNull(held.GetComponentInChildren<MeshRenderer>());
            yield return new WaitForSeconds(.19f);
        }

        private IEnumerator ShootAndRefill(WeaponId id, Key key)
        {
            yield return Draw(id, key);
            Weapon gun = _arms.Current;
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.23f);
            Assert.AreEqual(1, Sight.Aim, .001f);
            Frame.Capture("aim-" + id);
            Devices.Aim(true, true);
            yield return AwaitCondition(() => _arms.Action == WeaponMotion.Fire, .1f, "Trigger did not fire");
            Devices.Aim(false, true);
            yield return Observe("fire");
            Devices.Aim(false, false);
            Assert.AreEqual(gun.Capacity - 1, gun.Loaded);
            yield return new WaitForSeconds(.24f);

            if (id == WeaponId.Pump)
            {
                Devices.Aim(true, false);
                yield return null;
                Devices.Aim(false, false);
                yield return WaitUntilReady();
                Assert.AreEqual(gun.Capacity - 2, gun.Loaded);
            }

            int missing = gun.Capacity - gun.Loaded;
            int reserve = Session.Player.Pack.Count(gun.Ammo);
            yield return Tap(Key.R);
            Assert.AreEqual(WeaponMotion.Reload, _arms.Action);
            yield return Observe("load");
            Assert.AreEqual(gun.Capacity, gun.Loaded);
            Assert.AreEqual(reserve - missing, Session.Player.Pack.Count(gun.Ammo));
            yield return Tap(Key.V);
            Assert.AreEqual(WeaponMotion.Shove, _arms.Action);
            yield return Observe("bash");
            Assert.AreEqual(gun.Capacity, gun.Loaded);
        }

        private IEnumerator CheckMelee(WeaponId id, Key key)
        {
            yield return Draw(id, key);
            Session.Player.Body.Restore();
            float energy = Session.Player.Body.Stamina;

            for (int i = 0; i < 2; i++)
            {
                Devices.Aim(true, false);
                yield return AwaitCondition(() => _arms.Action == WeaponMotion.Quick, .1f, "No quick strike");
                Devices.Aim(false, false);
                yield return Observe("cut" + i);
            }

            Assert.Less(Session.Player.Body.Stamina, energy);
            Devices.Aim(false, true);
            yield return AwaitCondition(() => _arms.Action == WeaponMotion.Heavy, .1f, "No heavy strike");
            Devices.Aim(false, false);
            yield return Observe("swing");
            Assert.Less(Session.Player.Body.Stamina, energy - _arms.Current.Cost);
        }

        private IEnumerator EmptyAndCycle(string movingPart)
        {
            Weapon gun = _arms.Current;
            Transform slide = _grip.Find(movingPart);
            Transform mag = _grip.Find(gun.Id + "/" + gun.Id + ".Mag");

            for (int i = 0; i < gun.Capacity; i++)
            {
                Assert.IsTrue(gun.TryFire());
            }

            yield return null;
            Assert.IsTrue(slide.gameObject.activeInHierarchy);

            if (gun.Id == WeaponId.Pistol)
            {
                Assert.Less(slide.localPosition.z, -.04f);
            }

            int reserve = Session.Player.Pack.Count(gun.Ammo);
            yield return Tap(Key.R);
            int frames = 0;
            int points = 0;
            float furthest = 0;
            float travel = 0;

            while (_arms.Action == WeaponMotion.Reload && frames < 155)
            {
                float phase = _arms.GetPhase();
                furthest = Mathf.Max(furthest, -slide.localPosition.z);
                travel = Mathf.Max(travel, -mag.localPosition.y);

                if (phase < WeaponCycle.ChamberPoint)
                {
                    Assert.AreEqual(0, gun.Loaded);
                }
                else
                {
                    Assert.AreEqual(gun.Capacity, gun.Loaded);
                }

                if (phase > .465f && phase < .646f)
                {
                    Assert.IsTrue(_grip.Find("MagazineGrip").gameObject.activeInHierarchy);
                }

                if (phase >= points * .05f)
                {
                    if (_isRecording || points == 16)
                    {
                        Frame.Capture("dry-" + gun.Id + "-" + points.ToString("D2"), 1120, 630);
                    }

                    points++;
                }

                frames++;
                yield return null;
            }

            Assert.AreEqual(WeaponMotion.Ready, _arms.Action);
            Assert.Greater(travel, .18f);
            Assert.Greater(furthest, .044f);
            Assert.AreEqual(Vector3.zero, slide.localPosition);
            Assert.AreEqual(Vector3.zero, mag.localPosition);
            Assert.AreEqual(Quaternion.identity, mag.localRotation);
            Assert.AreEqual(reserve - gun.Capacity, Session.Player.Pack.Count(gun.Ammo));
            Assert.AreEqual(gun.Capacity, gun.Loaded);
        }

        private IEnumerator Observe(string beat)
        {
            const int Intervals = 12;
            int frames = 0;
            int sample = 0;
            float last = -1;
            string name = beat + "-" + _arms.Current.Id + "-";
            Vector3 start = _grip.position;
            float travel = 0;

            while (_arms.Action != WeaponMotion.Ready && frames < 210)
            {
                float phase = _arms.GetPhase();

                if (phase < last)
                {
                    name = "next-" + name;
                    sample = 0;
                }

                last = phase;
                travel = Mathf.Max(travel, (_grip.position - start).magnitude);
                Assert.IsTrue(_grip.gameObject.activeInHierarchy);
                Assert.Greater(_grip.localPosition.z, _camera.nearClipPlane);
                Assert.Less(_grip.localPosition.z, 1);

                if (phase >= sample / (float)Intervals)
                {
                    if (_isRecording || sample == 6)
                    {
                        Frame.Capture(name + sample.ToString("D2"), 1120, 630);
                    }

                    sample = Mathf.Max(sample + 1, Mathf.FloorToInt(phase * Intervals) + 1);
                }

                frames++;
                yield return null;
            }

            Assert.AreEqual(WeaponMotion.Ready, _arms.Action);
            Assert.Greater(travel, .009f, name);
        }
    }
}
