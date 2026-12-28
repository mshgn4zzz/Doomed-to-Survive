using System.Collections;
using Landing.Behaviour;
using Landing.Survival;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class ReachTests : LiveRun
    {
        private FieldInteraction _field;
        private PaperHands _hands;
        private Camera _world;
        private bool _isSeries;

        [UnityTest]
        public IEnumerator SeeTheItemOnTheShelfUntilTheHandClosesOverItThenFollowItToTheBag()
        {
            Orders.Direct(Order.Hold);
            _field = Scope.Resolve<FieldInteraction>();
            _hands = Scope.Resolve<PaperHands>();
            _world = Scope.Resolve<FieldRig>().Camera;
            _isSeries = System.Environment.GetEnvironmentVariable("MILA_CONTACTS") == "1";
            foreach (var rack in Scope.Resolve<LootYard>().Points)
            {
                if (rack.Station != Station.Supplies || rack.Position.x < 4 || rack.Position.z > -6.5f ||
                    rack.Position.z < -12.8f || rack.Position.x > 4.65f)
                {
                    continue;
                }

                yield return CheckRack(rack);
            }
        }

        [UnityTest]
        public IEnumerator FollowTheSwitchIfThePlayerTurnsWhilePressing()
        {
            Orders.Direct(Order.Hold);
            var rig = Scope.Resolve<FieldRig>();
            StairLight breaker = rig.Breakers[1];
            Motor.Warp(new Vector3(11.25f, .05f, -17.284f));
            yield return new WaitForSeconds(.295f);
            LookAt(breaker.Mount.position);
            yield return null;
            var hands = Scope.Resolve<PaperHands>();
            yield return Tap(Key.F);
            Assert.IsFalse(breaker.IsLit);
            LookAt(breaker.Mount.position + Vector3.up * .136f + breaker.Mount.right * .199f);
            yield return new WaitForSeconds(.102f);
            Vector3 finger = hands.Camera.WorldToViewportPoint(hands.Equipment.Contact);
            Vector3 target = rig.Camera.WorldToViewportPoint(breaker.Lever.position);
            Assert.Less(Vector2.Distance(finger, target), .018f, $"{finger} / {target}");
            Assert.Greater(Vector2.Distance(target, Vector2.one * .5f), .02f);
            Frame.Capture("balcony-finger");
            yield return new WaitForSeconds(.281f);
            Assert.IsFalse(hands.Equipment.IsActive);
        }

        private IEnumerator CheckRack(SupplyPoint rack)
        {
            Motor.Warp(new Vector3(2.694f, .056f, rack.Position.z + .083f));
            yield return new WaitForSeconds(.106f);
            var source = rack.Visual;
            Vector3 centre = source.transform.TransformPoint(source.sharedMesh.bounds.center);
            LookAt(centre);
            yield return null;
            yield return null;
            Assert.AreSame(rack, _field.Focus, rack.Item.ToString());
            int before = Session.Player.Pack.Count(rack.Item);
            yield return Tap(Key.F);
            Assert.AreEqual(before + rack.Amount, Session.Player.Pack.Count(rack.Item));
            Assert.IsFalse(rack.IsShowing);
            Transform copy = _hands.Equipment.Prop;
            Assert.IsNotNull(copy);
            Assert.IsTrue(copy.gameObject.activeInHierarchy);
            Assert.AreSame(copy.GetComponent<MeshFilter>().sharedMesh, source.sharedMesh);
            Vector3 former = Vector3.zero;
            int samples = 0;
            float peak = 0;
            for (int step = 0; step < 26; step++)
            {
                yield return null;
                if (_hands.Equipment.IsActive == false)
                {
                    break;
                }

                samples++;
                Assert.AreSame(copy, _hands.Equipment.Prop);
                var contact = _hands.Camera.WorldToViewportPoint(_hands.Equipment.Contact);
                if (step < 7)
                {
                    Vector3 target = _world.WorldToViewportPoint(centre);
                    Assert.Less(Vector2.Distance(target, contact), .006f);
                }

                if (step > 0 && step < 20)
                {
                    peak = Mathf.Max(peak, Vector2.Distance(contact, former));
                }

                former = contact;
                if (_isSeries && step % 3 == 0 || step == 11 && rack.Item == Item.Water)
                {
                    Frame.Capture($"stow-{rack.Item}-{step:D2}");
                }
            }

            Assert.Greater(samples, 20);
            Assert.Less(peak, .076f);
            yield return new WaitForSeconds(.173f);
            Assert.IsFalse(_hands.Equipment.IsActive);
            Assert.IsFalse(copy.gameObject.activeInHierarchy);
            Assert.AreEqual(before + rack.Amount, Session.Player.Pack.Count(rack.Item));
        }
    }
}
