using System.Collections;
using Landing.Application;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public partial class BookTests
    {
        [UnityTest]
        public IEnumerator SeeTheCatchAndTheReactionAtBothEndsOfTheFieldOfViewRange()
        {
            yield return MeetCompanion();
            var camera = Scope.Resolve<FieldRig>().Camera;
            var options = Scope.Resolve<FieldOptions>();
            float previous = options.Fov;
            try
            {
                options.ChangeFov(-40);
                camera.aspect = 4f / 3;
                yield return WatchTransferWithLens(camera, 54);
                options.ChangeFov(40);
                camera.aspect = 32f / 9;
                yield return WatchTransferWithLens(camera, 96);
            }
            finally
            {
                camera.ResetAspect();
                options.ChangeFov((previous - options.Fov) / 3);
            }
        }

        [UnityTest]
        public IEnumerator TurnAroundToGiveAHotCupBeforeLettingGo()
        {
            yield return MeetCompanion();
            LookAt(Sight.Eye.position + Vector3.back * 2.152f);
            yield return null;
            Vector3 offset = Mila.GetChest() - Sight.Eye.position;
            Vector3 toward = Vector3.ProjectOnPlane(offset, Vector3.up).normalized;
            Assert.Less(Vector3.Dot(toward, Sight.Eye.forward), -.98f);
            yield return OfferFromInventory(Item.Broth);
            yield return TrackContact("BrothCup");
            toward = (Mila.GetChest() - Sight.Eye.position).normalized;
            Assert.Greater(Vector3.Dot(toward, Sight.Eye.forward), .91f);
            yield return CheckGesture(Item.Broth);
            yield return WatchStow();
        }

        private IEnumerator WatchTransferWithLens(Camera camera, float lens)
        {
            LookAt(Mila.GetChest());
            yield return new WaitForSeconds(.317f);
            Assert.AreEqual(lens, camera.fieldOfView, .5f);
            Session.Player.Pack.Add(Item.Milk, 1);
            Session.Player.Pack.Add(Item.Water, 1);
            yield return Tap(Key.Tab);
            Click(BookAction.Select, (int)Item.Milk);
            Click(BookAction.Pack, 1);
            Click(BookAction.Select, (int)Item.Water);
            Click(BookAction.Pack, 1);
            Click(BookAction.Trade);
            Handover gift = Session.Gift;
            Assert.IsTrue(gift.IsActive);
            yield return TrackContact("StringBag");
            yield return AwaitTransfer(() => gift.Reaction > .207f, 1, "The weight never settled");
            MilaParcel scene = Mila.Poses.Parcel;
            Transform stage = scene.Prop.parent;
            Vector3 left = camera.WorldToViewportPoint(stage.Find("Left • ink/Fingers").position);
            Vector3 right = camera.WorldToViewportPoint(stage.Find("Right • ink/Fingers").position);
            Vector3 face = camera.WorldToViewportPoint(Mila.Position + Vector3.up * 1.503f);
            Assert.Greater(Mathf.Min(left.y, right.y), .174f, lens + " hands");
            Assert.That(face.y, Is.InRange(.47f, .875f), lens + " face");
            yield return WatchStow();
        }
    }
}
