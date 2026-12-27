using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial struct HandPose
    {
        private void SetReload(WeaponCycle cycle, float phase)
        {
            if (cycle.Current.Id == WeaponId.Pump)
            {
                LoadTube(cycle, phase);
                return;
            }

            float hold = .713f;

            if (cycle.IsDryReload)
            {
                hold = .852f;
            }

            if (cycle.IsDropping)
            {
                hold = .792f;
            }

            float raise = Window(phase, 0, .224f, hold, 1);
            float unlock = Window(phase, .084f, .162f, .179f, .288f);
            float remove = Ramp(phase, WeaponCycle.WithdrawPoint, .38f);
            float collect = Ramp(phase, .418f, .595f);
            float seat = Ramp(phase, .581f, WeaponCycle.InsertPoint);
            float insert = Window(phase, .625f, WeaponCycle.InsertPoint, .691f, .773f);

            if (cycle.IsDropping)
            {
                seat = 0;
                insert = 0;
            }

            float pocket = remove * (1 - collect);
            float clear = remove * (1 - seat);
            float roll = Window(phase, .193f, .335f, .443f, .603f);

            if (cycle.Current.Id == WeaponId.Pistol)
            {
                SwapPistol(phase, raise, pocket, clear, roll, cycle);
            }
            else
            {
                SwapCarbine(phase, raise, pocket, clear, roll, cycle);
            }

            Position += new Vector3(.003f, -.012f, -.013f) * unlock;
            Position += new Vector3(-.004f, .017f, .005f) * insert;
            Euler += new Vector3(3.2f, .54f, -3.2f) * unlock + new Vector3(-1.3f, 0, 3.8f) * insert;

            if (cycle.IsDropping)
            {
                MissWell(phase);
            }
        }

        private void SwapPistol(float phase, float raise, float pocket, float clear, float roll, WeaponCycle cycle)
        {
            float check = Window(phase, .23f, .362f, .383f, .597f);
            var position = new Vector3(.062f + .023f * check, .029f - .016f * check, .395f + .017f * check);
            var angle = new Vector3(-14 - 7 * check, -61 + 8 * check, -32 - 6 * check);
            MoveGrip(position, angle, raise);
            var travel = new Vector3(0, -.111f, -.024f) * clear;
            travel += new Vector3(-.066f, -.155f, .006f) * pocket;
            var tilt = new Vector3(-11, -9, 15) * roll;
            float enter = Window(phase, .401f, .516f, .559f, .657f);
            travel += Quaternion.Inverse(Quaternion.Euler(Euler)) * new Vector3(-.055f, .021f, .027f) * enter;
            var catchPoint = new Vector3(0, -.077f, -.026f);
            MoveMagazine(catchPoint, travel, Quaternion.Euler(tilt));
            float release = .737f;

            if (cycle.IsDryReload && cycle.IsDropping == false)
            {
                release = .785f;
                float unlock = Ramp(phase, .797f, WeaponCycle.ChamberPoint);
                Action.z = -.049f * (1 - unlock);
                float close = Window(phase, .817f, .841f, .847f, .921f);
                Position += new Vector3(-.004f, .002f, .019f) * close;
                Euler.x += 2.82f * close;
            }

            float handle = Window(phase, .018f, .145f, release, .956f);

            if (handle > 0)
            {
                Vector3 seat = Vector3.Lerp(Support, catchPoint + travel, handle);
                seat += new Vector3(-.047f, -.019f, .014f) * (4 * handle * (1 - handle));
                Support = seat;
                SupportSpin = Quaternion.Slerp(SupportSpin, FeedSpin * Quaternion.Euler(-9, 7, 4), handle);
                SupportScale = Mathf.Lerp(SupportScale, .88f, handle);

                if (handle > .52f)
                {
                    Left = GripShape.Magazine;
                }
            }
        }

        private void SwapCarbine(float phase, float raise, float pocket, float clear, float roll, WeaponCycle cycle)
        {
            float check = Window(phase, .21f, .345f, .411f, .61f);
            var position = new Vector3(.137f + .027f * check, .009f - .008f * check, .473f + .016f * check);
            var angle = new Vector3(-8 - 3 * check, -62 + 6 * check, -24 - 9 * check);
            MoveGrip(position, angle, raise);
            float rock = Window(phase, WeaponCycle.WithdrawPoint, .232f, .589f, WeaponCycle.InsertPoint);
            var travel = new Vector3(-.006f, -.078f, .007f) * clear;
            travel += new Vector3(-.067f, -.225f, .076f) * pocket;
            float hide = Window(phase, .273f, .381f, .431f, .558f);
            travel += Quaternion.Inverse(Quaternion.Euler(Euler)) * new Vector3(-.088f, -.196f, .018f) * hide;
            Vector3 tilt = new Vector3(-13, 9, 7) * roll + Vector3.right * (13 * rock);
            var lip = new Vector3(0, .041f, .166f);
            MoveMagazine(lip, travel, Quaternion.Euler(tilt));
            Vector3 handle = Shift + FeedSpin * new Vector3(0, -.05f, .156f);
            float grip = Window(phase, 0, .149f, .701f, .928f);
            Vector3 palm = Vector3.Lerp(Support, handle, grip);
            float arc = 4 * grip * (1 - grip);
            palm += new Vector3(-.073f, -.033f, .017f) * arc;
            Support = palm;
            SupportSpin = Quaternion.Slerp(SupportSpin, FeedSpin * Quaternion.Euler(-19, 6, 8), grip);

            if (grip > .42f)
            {
                Left = GripShape.Magazine;
            }

            if (cycle.IsDryReload && cycle.IsDropping == false && phase > .688f)
            {
                RackBolt(phase, handle);
            }
        }

        private void RackBolt(float phase, Vector3 handle)
        {
            float leave = Ramp(phase, .688f, .765f);
            float returnToGuard = Ramp(phase, .856f, .988f);
            float turn = Window(phase, .663f, .77f, .819f, .916f);
            float draw = Window(phase, .771f, .818f, .82f, WeaponCycle.ChamberPoint);
            float close = Window(phase, .817f, .843f, .849f, .923f);
            Action.z -= draw * .093f;
            Position.y -= turn * .047f;
            Position.z += .019f * close - .014f * draw;
            Euler.z += turn * 29;
            Euler.x += draw * 2.56f - close * 3.25f;
            Vector3 socket = new Vector3(-.078f, .107f, .154f) + Action;
            Vector3 hand = Vector3.Lerp(handle, socket, leave);
            hand.x -= .078f * Mathf.Sin(Mathf.PI * leave);
            hand.z -= .028f * Mathf.Sin(Mathf.PI * leave);
            Vector3 guard = new Vector3(0, .065f, .31f);
            Support = Vector3.Lerp(hand, guard, returnToGuard);
            Support.x -= .084f * Mathf.Sin(Mathf.PI * returnToGuard);
            Support.y -= .044f * Mathf.Sin(Mathf.PI * returnToGuard);
            Quaternion spin = Quaternion.Euler(-21, -6, 19 + 11 * draw);
            SupportSpin = Quaternion.Slerp(Quaternion.Slerp(Quaternion.Euler(-19, 6, 8), spin, leave),
                Quaternion.identity, returnToGuard);

            if (leave > .41f && returnToGuard < .63f)
            {
                Left = GripShape.Rack;
                SupportScale = .9f;
            }
        }

        private void MoveMagazine(Vector3 anchor, Vector3 travel, Quaternion spin)
        {
            FeedSpin = spin;
            Shift = travel + anchor - spin * anchor;
        }

        private void MissWell(float phase)
        {
            float slip = Ramp(phase, .57f, .893f);
            float twitch = Window(phase, .576f, .64f, .653f, .83f);
            Euler.z -= 12 * twitch;
            Position += new Vector3(.013f, -.025f, -.012f) * twitch;
            Shift += Quaternion.Inverse(Quaternion.Euler(Euler)) * new Vector3(-.18f, -.45f, .073f) * slip;
            FeedSpin *= Quaternion.Euler(18 * slip, 59 * slip, 35 * slip);
            Support += new Vector3(-.043f, -.041f, -.008f) * twitch;
            IsMagazineVisible = phase < .879f;
        }

        private void LoadTube(WeaponCycle cycle, float phase)
        {
            float raise = 1;
            float approach = .118f;
            float returnToGuard = 0;

            if (cycle.IsFirstShell)
            {
                raise = Ramp(phase, 0, .34f);
                approach = .22f;
            }

            if (cycle.IsLastShell)
            {
                returnToGuard = Ramp(phase, .73f, 1);
                raise *= 1 - returnToGuard;
            }

            float click = Window(phase, .583f, WeaponCycle.InsertPoint, .698f, .81f);
            float collect = Ramp(phase, approach, .438f);
            float guide = Ramp(phase, .463f, .595f);
            float feed = Ramp(phase, .559f, WeaponCycle.InsertPoint);
            float withdraw = Ramp(phase, .687f, .923f);
            var center = new Vector3(.09f, -.035f + .011f * click, .458f + .016f * click);
            var roll = new Vector3(-18 + 1.7f * click, -57, -117 - 3.3f * click);
            MoveGrip(center, roll, raise);
            Quaternion local = Quaternion.Inverse(Quaternion.Euler(Euler));
            var shell = new Vector3(0, -.009f, .118f);
            var ready = new Vector3(.001f, -.046f, .067f);
            Vector3 pocket = local * (new Vector3(-.147f, -.294f, .367f) - Position);
            Vector3 round = Vector3.Lerp(pocket, ready, collect);
            round += new Vector3(0, .066f, .037f) * guide + new Vector3(0, .015f, .103f) * feed;
            float tip = 1 - guide;
            MoveMagazine(shell, round - shell, Quaternion.Euler(11 * tip, -9 * tip, 9 * tip));
            IsMagazineVisible = phase >= approach && phase < WeaponCycle.InsertPoint;
            Vector3 readyHand = round - Vector3.forward * (.065f * feed);
            readyHand = Vector3.Lerp(readyHand, pocket, withdraw);
            float release = 1;

            if (cycle.IsFirstShell)
            {
                release = Ramp(phase, 0, approach);
            }

            float work = release * (1 - returnToGuard);
            Vector3 home = Support;
            Support = Vector3.Lerp(home, readyHand, work);
            float low = Mathf.Sin(Mathf.PI * work);
            Support += local * new Vector3(-.059f, -.045f, .017f) * low;
            Quaternion rollIn = FeedSpin * Quaternion.Euler(0, 0, 46 - 19 * feed);
            SupportSpin = Quaternion.Slerp(Quaternion.identity, rollIn, work);

            if (work > .65f)
            {
                Left = GripShape.Feed;
                SupportScale = .917f;
            }
        }
    }
}
