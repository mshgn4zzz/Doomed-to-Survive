using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaParcel
    {
        private readonly Transform _pinch;
        private readonly Transform _spoon;
        private readonly Transform _meat;
        private readonly Transform _soup;
        private bool _isEating;
        private float _phase;
        private Vector3 _chest;
        private Vector3 _lips;

        public bool IsEating => _isEating && IsVisible;

        public Transform Spoon => _spoon;
        public Transform Lid => _prop.Lid;
        public Vector3 Contact { get; private set; }
        public Vector3 Lips { get; private set; }

        public void TakeMeal(ItemUse use, Vector3 chest, Vector3 lips)
        {
            _frame.gameObject.SetActive(true);
            _isEating = true;
            _phase = use.Phase;
            _chest = chest;
            _lips = lips;
            Lips = _frame.TransformPoint(lips);
            bool isHot = use.Item == Item.Stew || use.Item == Item.Broth;
            bool isPinching = isHot || use.Item == Item.Water;
            _palm.gameObject.SetActive(isPinching == false);
            _clasp.gameObject.SetActive(true);
            _free.gameObject.SetActive(false);
            _pinch.gameObject.SetActive(isPinching);
            _spoon.gameObject.SetActive(isHot);
            _meat.gameObject.SetActive(false);
            _soup.gameObject.SetActive(false);
            float raise = Ramp(.003f, .227f);
            float lower = Ramp(.797f, .997f);
            float drop = (1 - raise) * .241f + .228f * lower;
            if (use.IsReceived)
            {
                drop = .011f * (1 - raise) + .228f * lower;
            }

            var rest = new Vector3(-.096f - drop * .159f, -.133f - drop, .301f - .414f * drop);

            if (isHot)
            {
                TakeSpoonful(use.Item, rest);
            }
            else
            {
                Drink(use.Item, rest);
            }

            Centre = Prop.position;
            Rotation = Prop.rotation;
        }

        private void PutAwayCutlery()
        {
            _isEating = false;
            _spoon.gameObject.SetActive(false);
            _meat.gameObject.SetActive(false);
            _soup.gameObject.SetActive(false);
            _pinch.gameObject.SetActive(false);
            _palm.gameObject.SetActive(true);
        }

        private void Drink(Item item, Vector3 rest)
        {
            bool isWater = item == Item.Water;
            bool isCup = item == Item.SweetDrink;
            float drink = Beat(.303f, .568f, .692f, .876f);
            float gulp = Beat(.568f, .61f, .637f, .683f);
            float angle = -37 - 8 * gulp;
            var rim = new Vector3(0, .055f, -.0365f);

            if (isWater)
            {
                angle = -86 - 8 * gulp;
                rim = Vector3.up * .136f;
                drink = Beat(.377f, .571f, .69f, .88f);
            }
            else if (isCup)
            {
                rim = new Vector3(0, .051f, -.052f);
            }

            var spin = Quaternion.Euler(Mathf.Lerp(-6, angle, drink), -8 + 19 * drink, -1 - 12 * drink);
            Vector3 at = Vector3.Lerp(_chest + rest + rim, _lips, drink);
            at.y += .037f * Mathf.Sin(Mathf.PI * drink) - .005f * gulp;
            Vector3 point = at - spin * rim;
            Contact = _frame.TransformPoint(at);
            _prop.Show(item, point, spin * Quaternion.Euler(0, 180, 0));
            Hold(point, spin, isWater, isCup, drink);

            if (isWater)
            {
                UnscrewCap(point, spin);
                return;
            }

            var wrist = new Vector3(.087f, -.057f, -.072f);
            float raise = .053f * drink;
            wrist.y -= raise;
            wrist.z += .062f * drink;
            _palm.SetLocalPositionAndRotation(point + wrist, Quaternion.Euler(-14, -42, -25 - drink * 19));
            _right.ReachFor(_chest + Vector3.right * .127f, _palm.position, -.149f);
        }

        private void UnscrewCap(Vector3 point, Quaternion spin)
        {
            float turn = Ramp(.123f, .271f) * (1 - Ramp(.923f, .995f));
            float lift = Ramp(.192f, .33f) * (1 - Ramp(.848f, .957f));
            float away = Ramp(.278f, .397f) * (1 - Ramp(.769f, .912f));
            var offset = new Vector3(.156f, -.157f, .302f);
            Vector3 above = point + spin * Vector3.up * (.1262f + .051f * lift);
            Vector3 at = Vector3.Lerp(above, _chest + offset, away);
            Quaternion angle = Quaternion.Euler(11 - 25 * away, 101 * turn, 42 * away);
            Lid.localPosition = Prop.InverseTransformPoint(_frame.TransformPoint(at));
            Lid.rotation = _frame.rotation * angle;
            var free = new Vector3(.192f, -.313f, .217f);
            Vector3 hand = Vector3.Lerp(_chest + free, at, Beat(.013f, .127f, .951f, .997f));
            var rotation = Quaternion.Euler(-11, 12 * turn - 24 * away, 15 + turn * 6);
            Pinch(hand, rotation);
        }

        private void Hold(Vector3 point, Quaternion spin, bool isWater, bool isCup, float lift)
        {
            float size = 1;
            float shift = -.0037f;
            if (isCup)
            {
                shift = -.014f;
            }
            else if (isWater)
            {
                size = .936f;
            }

            Vector3 grasp = point + spin * new Vector3(shift, -.012f, 0);
            _clasp.localScale = new Vector3(-size, size, size);
            Quaternion pitch = Quaternion.Slerp(spin, Quaternion.identity, .48f * lift);
            _clasp.SetLocalPositionAndRotation(grasp, pitch * Quaternion.Euler(2, 5, -12));
            Vector3 wrist = _clasp.TransformPoint(.055f, -.024f, -.067f);
            _left.ReachFor(_chest - Vector3.right * .127f, wrist, -.26f);
        }

        private void TakeSpoonful(Item item, Vector3 rest)
        {
            bool isSoup = item == Item.Broth;
            float dip = Beat(.216f, .372f, .416f, .517f);
            float taste = Beat(.421f, .583f, .645f, .856f);
            Vector3 point = _chest + rest + new Vector3(.035f * dip, -.073f * taste, .014f * dip);
            Quaternion spin = Quaternion.Euler(-4 + 8 * dip, 5, 6);
            _prop.Show(item, point, spin * Quaternion.Euler(0, 177, 0));
            Hold(point, spin, false, isSoup, 0);

            if (isSoup == false)
            {
                float open = Ramp(.039f, .214f);
                Quaternion tilt = Quaternion.Euler(-118 * open, 0, 0);
                Vector3 edge = new Vector3(0, .051f, -.042f);
                Lid.SetLocalPositionAndRotation(edge + tilt * Vector3.forward * .042f, tilt);
            }

            var aim = Vector3.Lerp(new Vector3(.137f, .083f, .026f), new Vector3(0, .039f, 0), dip);
            Vector3 tip = Vector3.Lerp(point + spin * aim, _lips, taste);
            tip.y += .069f * Mathf.Sin(Mathf.PI * taste);
            var toward = new Vector3(-.853f, -.05f - .653f * dip, .38f);
            var mouth = new Vector3(-.67f, .021f, -.744f);
            Quaternion rotation = Quaternion.LookRotation(Vector3.Lerp(toward, mouth, taste));
            Vector3 start = tip - rotation * Vector3.forward * .109f;
            _spoon.SetLocalPositionAndRotation(start, rotation);
            Contact = _frame.TransformPoint(tip);

            Transform food = _meat;
            if (isSoup)
            {
                food = _soup;
            }

            food.gameObject.SetActive(_phase >= .38f && _phase < .611f);
            food.SetLocalPositionAndRotation(start, rotation);
            Vector3 pinch = start - rotation * Vector3.forward * .018f;
            Pinch(pinch, Quaternion.Euler(-12 + 19 * dip, -14 - 34 * taste, 34 - 46 * taste));
        }

        private void Pinch(Vector3 position, Quaternion spin)
        {
            _pinch.SetLocalPositionAndRotation(position, spin);
            Vector3 wrist = _pinch.TransformPoint(.092f, -.032f, -.066f);
            _right.ReachFor(_chest + Vector3.right * .127f, wrist, -.133f);
        }

        private float Ramp(float start, float end)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, _phase));
        }

        private float Beat(float from, float up, float hold, float until)
        {
            return Ramp(from, up) * (1 - Ramp(hold, until));
        }
    }
}
