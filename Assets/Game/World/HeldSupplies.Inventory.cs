using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class HeldSupplies
    {
        private void ShareEquipment()
        {
            bool isWide = _gift.IsWeapon || _gift.IsBundle || Item == Item.Bedroll || Item == Item.Medkit;
            float extension = Ramp(.222f, .573f) * (1 - Ramp(.644f, .859f));
            float offer = Beat(.216f, .57f, .65f, .93f);
            float swell = Mathf.Sin(offer * Mathf.PI);
            float distance = .393f;
            Vector3 position = new Vector3(-.051f, -.092f, distance);
            Quaternion spin = Quaternion.Euler(-9, 19, -6);
            if (isWide)
            {
                position = new Vector3(.009f, -.107f, .496f);
                spin = Quaternion.Euler(-11, 12, 3);
            }

            if (_gift.IsWeapon)
            {
                position = new Vector3(-.076f, -.119f, .498f);
                spin = Quaternion.Euler(12, 64, 17);
                if (_gift.Weapon.Id == WeaponId.Pistol)
                {
                    spin = Quaternion.Euler(12, -74, 11);
                    position.x = .023f;
                }
                else if (_gift.Weapon.IsMelee)
                {
                    spin = Quaternion.Euler(9, 19, -62);
                    if (_gift.Weapon.Id == WeaponId.Knife)
                    {
                        position += new Vector3(.052f, -.018f, -.009f);
                    }
                }
            }
            else if (_gift.IsBundle)
            {
                position.y -= .062f;
            }
            else if (Item == Item.Broth || Item == Item.SweetDrink)
            {
                Vector3 up = _anchor.InverseTransformDirection(Vector3.up);
                spin = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, -28, 0);
            }
            else if (Item == Item.Lamp)
            {
                spin = Quaternion.Euler(-13, -57, 8);
            }

            float size = 1;
            Vector3 target = new Vector3(0, -.127f, .521f);
            Quaternion angle = spin;
            if (_partner.IsExchanging)
            {
                Vector3 point = _projection.GetViewport(_partner.Centre);
                if (point.z > .187f && point.x > .093f && point.x < .907f && point.y > -.07f && point.y < .938f)
                {
                    float depth = _projection.GetDepth(point.z);
                    point.z = Mathf.Clamp(depth, .345f, .596f);
                    float ratio = Mathf.Clamp(point.z / depth, .173f, 1.17f);
                    size = Mathf.Lerp(1, ratio * _partner.Size, extension);
                    target = _anchor.InverseTransformPoint(_view.ViewportToWorldPoint(point));
                    angle = Quaternion.Inverse(_anchor.rotation) * _partner.Rotation;
                }
            }

            position = Vector3.Lerp(position, target, extension);
            position += new Vector3(-.018f, .043f, -.017f) * swell;
            spin = Quaternion.Slerp(spin, angle, extension);

            float release = Ramp(Handover.Contact, .853f);
            if (_gift.IsFromMila)
            {
                release = 1 - Ramp(.296f, Handover.Contact);
            }

            if (_gift.IsFromMila == _gift.IsAccepted)
            {
                Prop = _exchange.Offer(_gift, position, spin, size, swell);
            }
            else
            {
                _exchange.Hide();
                Prop = null;
                if (_phase > .917f)
                {
                    return;
                }
            }

            var pose = new Pose(position, spin);
            if (isWide)
            {
                CarryParcel(pose, size, release);
            }
            else
            {
                CupGift(pose, size, release);
            }
        }

        private void CupGift(Pose pose, float scale, float release)
        {
            float handSize = Mathf.Max(.674f, scale);
            if (Item == Item.Tablets || Item == Item.Tape || Item == Item.Scrap)
            {
                float thickness = .02f;
                if (Item == Item.Tablets)
                {
                    thickness = .009f;
                }
                else if (Item == Item.Scrap)
                {
                    thickness = .032f;
                }

                float palmSize = handSize * .884f;
                var socket = new Vector3(-.021f, -.032f, -.079f) * palmSize;
                socket.y -= thickness * scale;
                Vector3 start = pose.position + pose.rotation * socket;
                Quaternion spin = pose.rotation * Quaternion.Euler(0, 6, 179);
                OpenForExchange(start, spin, -1, palmSize, release);
                return;
            }

            Vector3 contact = new Vector3(-.022f, -.012f, 0);
            float width = .938f;
            if (Item == Item.Broth || Item == Item.SweetDrink)
            {
                contact = new Vector3(-.034f, -.015f, .006f);
                width = 1.02f;
            }

            Vector3 position = pose.position + pose.rotation * contact * scale;
            Quaternion angle = pose.rotation;
            if (Item == Item.Lamp || Item == Item.Filter || Item == Item.Cloth)
            {
                position += Vector3.down * .017f * scale;
                angle = Quaternion.Euler(-11, 17, -8);
            }

            var wrist = new Vector3(-.098f, -.038f, -.057f);
            CloseOnGift("Cradle", new Pose(position, angle), wrist, handSize * width, -1, release);
        }

        private void CloseOnGift(string hand, Pose grip, Vector3 socket, float size, int side, float release)
        {
            if (release <= .063f)
            {
                Transform grasp = Set(hand, grip.position, grip.rotation, size);
                Grasp(grasp, socket, side < 0);
                return;
            }

            Vector3 wrist = grip.position + grip.rotation * socket * size;
            Quaternion tilt = Quaternion.Euler(-11, -side * 43, -side * 121);
            OpenForExchange(wrist, tilt, side, size, release);
        }

        private void OpenForExchange(Vector3 grip, Quaternion spin, int side, float size, float release)
        {
            bool isLeft = side < 0;
            string name = "OpenPalm";
            if (isLeft == false)
            {
                name = "RescuePalm";
            }

            var rest = new Vector3(side * .194f, -.236f, .367f);
            Vector3 wrist = Vector3.Lerp(grip, rest, release);
            float lift = Mathf.Sin(release * Mathf.PI);
            wrist += new Vector3(side * .018f, -.043f, -.032f) * lift;
            Quaternion tilt = Quaternion.Euler(-7, -side * 24, -side * 107);
            Transform palm = Set(name, wrist, Quaternion.Slerp(spin, tilt, release));
            palm.localScale = new Vector3(-side, 1, 1) * Mathf.Lerp(size, .816f, release);
            Grasp(palm, Vector3.zero, isLeft);
        }

        private void CarryParcel(Pose pose, float scale, float release)
        {
            float handSize = Mathf.Max(.64f, scale);
            Vector3 first = new Vector3(-.124f, -.105f, -.002f);
            Vector3 second = new Vector3(.124f, -.105f, -.002f);
            if (_gift.IsWeapon)
            {
                if (_gift.Weapon.Id == WeaponId.Knife)
                {
                    Vector3 grip = pose.position + pose.rotation * new Vector3(0, -.024f * scale, 0);
                    var fist = new Pose(grip, pose.rotation);
                    var wrist = new Vector3(.047f, -.027f, -.058f);
                    CloseOnGift("Fist", fist, wrist, handSize * .963f, 1, release);
                    return;
                }

                first = new Vector3(0, .027f, -.171f);
                second = new Vector3(0, .037f, .317f);
                if (_gift.Weapon.IsMelee)
                {
                    first = new Vector3(0, -.046f, 0);
                    second = new Vector3(0, .146f, 0);
                    if (_gift.Weapon.Id == WeaponId.Pipe)
                    {
                        second.y = .284f;
                    }
                }
                else if (_gift.Weapon.Id == WeaponId.Pistol)
                {
                    first = new Vector3(0, .011f, .116f);
                    second = new Vector3(0, -.058f, -.026f);
                }
            }
            else if (_gift.IsBundle == false && Item == Item.Medkit)
            {
                first = new Vector3(-.051f, -.035f, -.002f);
                second = new Vector3(.051f, -.035f, -.002f);
            }

            BraceBelow(pose, first * scale, -1, handSize, release);
            BraceBelow(pose, second * scale, 1, handSize, release);
        }

        private void BraceBelow(Pose pose, Vector3 point, int side, float size, float release)
        {
            Quaternion spin = Quaternion.Euler(-17, -side * 28, -side * 146);
            Vector3 basePoint = pose.position + pose.rotation * point;
            var contact = new Vector3(-side * .017f, -.032f, .106f);
            Vector3 grip = basePoint - spin * contact * size;
            OpenForExchange(grip, spin, side, size, release);
        }
    }
}
