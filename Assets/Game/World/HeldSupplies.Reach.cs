using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class HeldSupplies
    {
        private const float PickupDuration = .472f;
        private const float PressDuration = .317f;
        private const float TurnDuration = .461f;
        private readonly Camera _view;
        private readonly Camera _scene;
        private readonly MilaParcel _partner;
        private readonly ParcelModel _parcel;
        private MeshFilter _pickup;
        private Handover _gift;
        private Vector3 _target;
        private Vector3 _stockSize;
        private Quaternion _stockTurn;
        private float _remaining;
        private float _pressTime;
        private bool _isReceiver;
        private bool _isClockwise;
        private bool _isCollecting;
        private bool _isReviving;
        private bool _isOffering;

        public Vector3 Contact { get; private set; }

        private bool UpdateReach(FieldInteraction use, Expedition session, PlayerSight sight, float dt, bool isTreating)
        {
            _isReviving = use != null && use.IsMila && use.Fraction > 0;
            bool isBlocked = isTreating || session.Player.Body.IsDown || session.Arms.IsAttacking() || sight.Aim > .1f;

            if (use == null || isBlocked)
            {
                _remaining = 0;
                return false;
            }

            if (_isReviving)
            {
                _remaining = 0;
                _phase = use.Fraction;
                return true;
            }

            _gift = session.Gift;
            _isOffering = _gift.IsActive;

            if (_isOffering)
            {
                _remaining = 0;
                Item = _gift.Item;
                _phase = _gift.Phase;
                return true;
            }

            _remaining -= dt;

            if (use.Handled != null)
            {
                _isCollecting = use.Handled.Station == Station.Supplies;
                _pressTime = PressDuration;
                _isReceiver = false;
                _target = use.Handled.Position;
                StairLight switchboard = use.Handled.Breaker;
                if (switchboard != null)
                {
                    _target = switchboard.Lever.position;
                    _isClockwise = switchboard.IsLit;
                    _isReceiver = switchboard.IsReceiver;
                    if (_isReceiver)
                    {
                        _pressTime = TurnDuration;
                    }
                }

                _remaining = _pressTime;

                if (_isCollecting)
                {
                    _remaining = PickupDuration;
                    Item = use.Handled.Item;
                    PreparePickup(use.Handled);
                }
            }

            if (_remaining <= 0)
            {
                return false;
            }

            _phase = 1 - _remaining / _pressTime;

            if (_isCollecting)
            {
                _phase = 1 - _remaining / PickupDuration;
            }

            return true;
        }

        private void PreparePickup(SupplyPoint point)
        {
            MeshFilter filter = point.Visual;

            if (filter == null)
            {
                throw new MissingComponentException("The selected supply needs a three-dimensional mesh.");
            }

            if (_pickup == null)
            {
                Transform part = _library.Add(filter.sharedMesh, _anchor, FieldRig.ModelLayer, true);
                part.name = "Acquired";
                part.gameObject.SetActive(false);
                _pickup = part.GetComponent<MeshFilter>();
            }

            _pickup.sharedMesh = filter.sharedMesh;
            _stockSize = filter.transform.lossyScale;
            _stockTurn = filter.transform.rotation;
            _target = filter.transform.TransformPoint(filter.sharedMesh.bounds.center);
        }

        private void Reach()
        {
            Prop = null;

            if (_isReviving)
            {
                RaisePartner();
            }
            else if (_isOffering)
            {
                OfferSupply();
            }
            else if (_isCollecting)
            {
                PocketSupply();
            }
            else
            {
                PushButton();
            }
        }

        private void RaisePartner()
        {
            float lift = Ramp(.587f, .907f);
            float brace = Beat(.166f, .41f, .733f, .905f);
            float pulse = Mathf.Sin(_phase * 9 * Mathf.PI);
            var position = new Vector3(-.136f, -.127f + lift * .097f + .013f * pulse, .525f - .173f * lift);
            Quaternion spin = Quaternion.Euler(12 - lift * 19, 17 - brace * 19, 29 + brace * 31);
            Transform left = Set("OpenPalm", position, spin, .98f);
            Grasp(left, Vector3.zero, true);
            position = new Vector3(.149f - brace * .041f, -.14f + .058f * lift, .359f + brace * .188f);
            position.y -= pulse * .014f;
            spin = Quaternion.Euler(3 - 10 * lift, -14 + 11 * brace, -28 + .04f * pulse);
            Transform right = Set("RescuePalm", position, spin);
            right.localScale = new Vector3(-1, 1, 1);
            Grasp(right, Vector3.zero, false);
        }

        private void OfferSupply()
        {
            bool isHeld = _gift.IsFromMila == _gift.IsAccepted;
            float stretch = Ramp(.156f, .542f) * (1 - Ramp(.625f, .88f));
            var position = new Vector3(-.059f, -.102f, .339f);
            var grip = Quaternion.Euler(5, -12, 4);
            var target = new Vector3(-.032f, -.079f, .613f);
            var spin = Quaternion.Euler(-7, 8, -4);
            float scale = 1;

            if (_partner.IsVisible)
            {
                Vector3 point = _scene.WorldToViewportPoint(_partner.Centre);
                if (point.z > .23f && point.x > .18f && point.x < .82f && point.y > .067f && point.y < .81f)
                {
                    float distance = point.z * Mathf.Tan(_scene.fieldOfView * Mathf.Deg2Rad * .5f) /
                        Mathf.Tan(_view.fieldOfView * Mathf.Deg2Rad * .5f);
                    point.z = Mathf.Clamp(distance, .389f, 1.19f);
                    scale = Mathf.Lerp(1, Mathf.Clamp(point.z / distance, .55f, 1.12f), stretch);
                    target = _anchor.InverseTransformPoint(_view.ViewportToWorldPoint(point));
                    spin = Quaternion.Inverse(_anchor.rotation) * _partner.Rotation;
                }
            }

            position = Vector3.Lerp(position, target, stretch);
            position.y += .038f * Mathf.Sin(stretch * Mathf.PI);
            spin = Quaternion.Slerp(grip, spin, stretch);

            if (isHeld == false)
            {
                _parcel.Hide();
                Prop = null;
                position += new Vector3(-.121f, _parcel.GetBottom(Item) - .045f, -.092f) * scale;
                position += new Vector3(-.078f, -.061f, -.025f) * (1 - stretch);
                Transform open = Set("OpenPalm", position, Quaternion.Euler(-18, 38, 55 - 14 * stretch), scale);
                Grasp(open, Vector3.zero, true);
                return;
            }

            Prop = _parcel.Show(Item, position, spin, scale);

            if (_gift.IsAmmunition)
            {
                var socket = new Vector3(-.022f, -.011f, .002f);
                Transform palm = Set("Cradle", Local(Prop, socket), spin, scale);
                Grasp(palm, new Vector3(-.097f, -.037f, -.059f), true);
            }
            else if (Item == Item.Broth || Item == Item.SweetDrink)
            {
                SupportCup(scale);
            }
            else
            {
                if (Item == Item.Water)
                {
                    scale *= .91f;
                }

                Cradle(Prop, scale);
            }
        }
        private void PocketSupply()
        {
            float close = Ramp(.133f, .378f);
            float pull = Ramp(.389f, .801f);
            float fit = Ramp(.341f, .619f);
            float bend = Mathf.Sin(pull * Mathf.PI);
            Vector3 at = Project(.615f, out float scale);
            var held = new Vector3(-.09f, -.111f, .365f);
            Vector3 point = Vector3.Lerp(at, held, pull);
            point.y += .041f * bend;

            Mesh mesh = _pickup.sharedMesh;
            Vector3 extents = mesh.bounds.extents;
            float radius = Mathf.Max(extents.x, extents.z);
            float size = Mathf.Min(.052f / Mathf.Max(.001f, radius), .107f / Mathf.Max(.001f, extents.y));
            Quaternion spin = Quaternion.Inverse(_anchor.rotation) * _stockTurn;
            spin = Quaternion.Slerp(spin, Quaternion.Euler(-22, 38, 21), fit);
            Vector3 source = _stockSize * Mathf.Clamp(scale, .106f, 1.31f);
            Vector3 stretch = Vector3.Lerp(source, Vector3.one * size, fit);
            Prop = _pickup.transform;
            Prop.gameObject.SetActive(true);
            Prop.localScale = stretch;
            Prop.SetLocalPositionAndRotation(point - spin * Vector3.Scale(mesh.bounds.center, stretch), spin);
            _visible.Add(Prop);
            Contact = _anchor.TransformPoint(point);

            if (_phase < .363f)
            {
                var ready = new Vector3(-.251f, -.196f, .241f);
                var index = new Vector3(.051f, -.011f, .163f);
                Quaternion rotation = Quaternion.Euler(-19 + 21 * close, 38 - 9 * close, 27 + 23 * close);
                Vector3 place = Vector3.Lerp(ready, point - rotation * index, close);
                Transform open = Set("OpenPalm", place, rotation, .846f);
                Grasp(open, Vector3.zero, true);
                return;
            }

            Quaternion turn = Quaternion.Slerp(Quaternion.Euler(1, 23, 14), spin, fit);
            Transform hand = Set("Cradle", point - turn * Vector3.up * .016f, turn, .82f + .15f * fit);
            Grasp(hand, new Vector3(-.097f, -.037f, -.059f), true);
        }

        private void PushButton()
        {
            float push = Beat(.103f, .387f, .493f, .919f);
            float touch = Ramp(.142f, .388f);
            float release = Ramp(.507f, .873f);
            Vector3 at = Project(.638f, out float ratio);
            float scale = Mathf.Lerp(.952f, Mathf.Clamp(.718f + ratio * .225f, .746f, .952f), push);
            if (_isReceiver)
            {
                TurnDial(at, scale);
                return;
            }

            Vector3 target = Vector3.Lerp(new Vector3(-.124f, -.113f, .415f), at, push);
            target.y += .021f * Mathf.Sin(touch * Mathf.PI) - .069f * release;
            Quaternion spin = Quaternion.Euler(-23 + 9 * push, 27 - 6 * push, 32 + 11 * push - 7 * release);
            var fingertip = new Vector3(.043f, -.002f, .19f);
            Transform hand = Set("Touch", target - spin * fingertip * scale, spin, scale);
            Contact = hand.TransformPoint(fingertip);
            Grasp(hand, Vector3.zero, true);
        }

        private void TurnDial(Vector3 at, float scale)
        {
            float push = Beat(.086f, .332f, .652f, .939f);
            float turn = Ramp(.35f, .609f) - .5f;
            if (_isClockwise)
            {
                turn *= -1;
            }

            Vector3 target = Vector3.Lerp(new Vector3(.114f, -.157f, .397f), at, push);
            Quaternion spin = Quaternion.Euler(-7 + 7 * push, 7 - 12 * push, -23 + turn * 67);
            Transform hand = Set("Pinch", target, spin, scale);
            Grasp(hand, new Vector3(.119f, -.046f, -.067f), false);
            Contact = hand.position;
        }

        private Vector3 Project(float depth, out float scale)
        {
            Vector3 view = _scene.WorldToViewportPoint(_target);
            scale = depth * Mathf.Tan(_view.fieldOfView * Mathf.Deg2Rad * .5f) /
                (Mathf.Max(.18f, view.z) * Mathf.Tan(_scene.fieldOfView * Mathf.Deg2Rad * .5f));
            view.x = Mathf.Clamp(view.x, .137f, .863f);
            view.y = Mathf.Clamp(view.y, .109f, .871f);
            view.z = depth;
            return _anchor.InverseTransformPoint(_view.ViewportToWorldPoint(view));
        }
    }
}
