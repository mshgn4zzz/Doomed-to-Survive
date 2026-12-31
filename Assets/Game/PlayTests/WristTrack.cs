using Landing.Application;
using Landing.Survival;
using NUnit.Framework;
using UnityEngine;

namespace Landing.PlayTests
{
    public class WristTrack
    {
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private int _revision = -1;
        private int _frame;
        private float _time;
        private Quaternion _angle;
        private Vector2 _elbow;

        public void Follow(Handover gift, Quaternion angle, Vector2 elbow, string arm, ItemUse use = null)
        {
            float elapsed = gift.Elapsed;
            float progress = gift.Reaction;
            if (use != null)
            {
                elapsed += use.Elapsed;
                progress = use.Phase;
            }

            bool isAtPocket = gift.IsInventory && gift.IsFromMila == false && gift.IsWeapon == false &&
                gift.IsBundle == false && gift.Item != Item.Bedroll && progress >= .75f;
            if (IsJumping(gift.Revision, elapsed, angle, elbow, isAtPocket))
            {
                string model = gift.Item.ToString();
                if (gift.IsWeapon)
                {
                    model = gift.Weapon.Id.ToString();
                }
                else if (gift.IsBundle)
                {
                    model = "Bag";
                }

                Assert.Fail($"{arm} on {model} at {gift.Phase:F3} + {progress:F3} changed " +
                    $"{Quaternion.Angle(_angle, angle):F1} degrees and {Vector2.Distance(_elbow, elbow):F1} " +
                    $"pixels in {elapsed - _time:F3} s");
            }

            Remember(gift.Revision, elapsed, angle, elbow);
        }

        public void Follow(Transform arm, Handover gift = null, ItemUse use = null)
        {
            if (gift != null && arm.gameObject.activeInHierarchy == false)
            {
                return;
            }

            var forearm = arm.Find("Forearm").GetComponent<SpriteRenderer>();
            forearm.GetPropertyBlock(_properties);
            Vector4 curve = _properties.GetVector("_InkHinge");
            Quaternion angle = arm.Find("Fingers").localRotation;
            var elbow = new Vector2(curve.x, curve.y);
            if (gift != null)
            {
                Follow(gift, angle, elbow, arm.name, use);
                return;
            }

            float elapsed = Time.time;
            if (IsJumping(0, elapsed, angle, elbow, false))
            {
                Assert.Fail($"{arm.name} jumped {Quaternion.Angle(_angle, angle):F1} degrees, " +
                    $"{Vector2.Distance(_elbow, elbow):F1} pixels at {elapsed:F3}");
            }

            Remember(0, elapsed, angle, elbow);
        }

        private bool IsJumping(int revision, float elapsed, Quaternion angle, Vector2 elbow, bool isAtPocket)
        {
            float seconds = elapsed - _time;
            if (revision != _revision || Time.frameCount != _frame + 1 || seconds <= 0 || seconds >= .049f)
            {
                return false;
            }

            float spin = Quaternion.Angle(_angle, angle);
            if (isAtPocket && spin > 4 + seconds * 717)
            {
                return true;
            }

            float slide = Vector2.Distance(_elbow, elbow);
            return spin > 12 + seconds * 1020 || slide > 4 + seconds * 343;
        }

        private void Remember(int revision, float elapsed, Quaternion angle, Vector2 elbow)
        {
            _time = elapsed;
            _angle = angle;
            _elbow = elbow;
            _frame = Time.frameCount;
            _revision = revision;
        }
    }
}
