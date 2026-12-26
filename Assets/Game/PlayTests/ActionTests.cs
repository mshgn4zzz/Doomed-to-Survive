using System.Collections;
using Landing.Combat;
using Landing.Presentation;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class ActionTests : LiveRun
    {
        [UnityTest]
        public IEnumerator QueueReloadDuringRecoilAndSwitchAfterAPumpCycle()
        {
            PrepareArena();
            Devices.Aim(true, false);
            yield return null;
            yield return null;
            Devices.Aim(false, false);
            yield return Tap(Key.R);
            Assert.AreEqual(WeaponMotion.Fire, Session.Arms.Action);
            yield return new WaitForSeconds(.23f);
            Assert.AreEqual(WeaponMotion.Reload, Session.Arms.Action);
            yield return WaitUntilReady();
            Assert.AreEqual(Session.Arms.Current.Capacity, Session.Arms.Current.Loaded);
            yield return Tap(Key.Digit3);
            yield return WaitUntilReady();
            Devices.Aim(true, false);
            yield return null;
            yield return null;
            Devices.Aim(false, false);
            yield return Tap(Key.Digit2);
            Assert.AreEqual(WeaponId.Pump, Session.Arms.Current.Id);
            Assert.IsNull(GetEjectedShell());
            yield return new WaitForSeconds(.36f);
            Assert.IsNotNull(GetEjectedShell());
            yield return new WaitForSeconds(.63f);
            Assert.AreEqual(WeaponId.Carbine, Session.Arms.Current.Id);
            yield return WaitUntilReady();
            Assert.AreEqual(2, Feedback.ShotCount);
        }

        [UnityTest]
        public IEnumerator CancelQueuedFirearmActionsWhenOpeningTheBag()
        {
            PrepareArena();
            Devices.Aim(true, false);
            yield return null;
            Devices.Aim(false, false);
            yield return Tap(Key.Digit6);
            yield return Tap(Key.Tab);
            Assert.AreEqual(BookPage.Supplies, Book.Current);
            yield return Tap(Key.Tab);
            yield return new WaitForSeconds(.59f);
            Assert.AreEqual(WeaponId.Pistol, Session.Arms.Current.Id);
            Assert.AreEqual(WeaponMotion.Ready, Session.Arms.Action);
            Assert.AreEqual(7, Session.Arms.Current.Loaded);
        }

        [UnityTest]
        public IEnumerator KeepTheBulletMarkOnAMovingPlate()
        {
            PrepareArena();
            Motor.Warp(new Vector3(-11.45f, .04f, -4.64f));
            Devices.Aim(false, true);
            yield return new WaitForSeconds(.42f);
            Transform target = FindMovingTarget();
            Assert.IsNotNull(target);
            LookAt(target.position);
            Devices.Aim(true, true);
            yield return null;
            yield return null;
            Devices.Aim(false, false);
            Assert.AreEqual(1, Feedback.Targets);
            Transform hole = FindChip();
            Assert.IsNotNull(hole);
            Vector3 local = target.InverseTransformPoint(hole.position);
            Vector3 at = target.position;
            float until = Time.time + 4.5f;

            while (Vector3.Distance(at, target.position) < .73f && Time.time < until)
            {
                Assert.Less(Vector3.Distance(target.TransformPoint(local), hole.position), .008f);
                yield return null;
            }

            Assert.Greater(Vector3.Distance(at, target.position), .71f);
            Assert.Less(Vector3.Distance(target.TransformPoint(local), hole.position), .008f);
            Frame.Capture("moving-target");
        }

        [UnityTest]
        public IEnumerator PresentTheHudAndJournalOnTallAndWideMonitors()
        {
            PrepareArena();
            Frame.Capture("tall-range", 1280, 1024);
            Frame.Capture("wide-range", 2560, 1080);
            Book.Open(BookPage.Supplies);
            yield return new WaitForSecondsRealtime(.32f);
            Frame.Capture("tall-book", 1280, 1024);
            Frame.Capture("wide-book", 2560, 1080);
            Canvas[] canvases = Object.FindObjectsByType<Canvas>();

            foreach (Canvas canvas in canvases)
            {
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
                    Assert.IsNotNull(scaler);
                    Assert.AreEqual(UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
                }
            }

            Book.Open(BookPage.Closed);
            Assert.AreEqual(1, Time.timeScale);
        }

        private Transform FindMovingTarget()
        {
            foreach (BoxCollider item in Object.FindObjectsByType<BoxCollider>())
            {
                if (item.gameObject.layer == FieldRig.TargetLayer &&
                    Mathf.Abs(item.transform.position.z - 5.52f) < .02f)
                {
                    return item.transform;
                }
            }

            return null;
        }

        private Transform FindChip()
        {
            var chip = Scope.Resolve<ArtLibrary>().Get("Chip");

            foreach (SpriteRenderer item in Object.FindObjectsByType<SpriteRenderer>())
            {
                if (item.enabled && item.sprite == chip)
                {
                    return item.transform;
                }
            }

            return null;
        }

        private Transform GetEjectedShell()
        {
            foreach (MeshRenderer item in Object.FindObjectsByType<MeshRenderer>())
            {
                if (item.gameObject.name == "Pump.Shell" && item.transform.parent.name == "Ejection")
                {
                    return item.transform;
                }
            }

            return null;
        }
    }
}
