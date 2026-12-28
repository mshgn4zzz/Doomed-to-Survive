using System.Collections.Generic;
using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class HeldSupplies
    {
        private const float DropDistance = .54f;
        private const float ReturnSeconds = .12f;
        private readonly PropLibrary _library;
        private readonly Transform _anchor;
        private readonly Transform _leftArm;
        private readonly Transform _rightArm;
        private readonly Dictionary<string, Transform> _props = new Dictionary<string, Transform>();
        private readonly List<Transform> _visible = new List<Transform>(10);
        private readonly List<Transform> _outgoing = new List<Transform>(10);
        private float _phase;
        private float _height;
        private float _clock;
        private bool _isLeftUsed;
        private bool _isRightUsed;

        public HeldSupplies(PropLibrary library, HandProjection projection, MilaParcel partner)
        {
            _view = projection.Lens;
            _projection = projection;
            _partner = partner;
            _library = library;
            _anchor = new GameObject("Equipment").transform;
            _anchor.SetParent(_view.transform, false);
            _parcel = new ParcelModel(library, _anchor, true);
            _leftArm = library.Add("Sleeve", _anchor, FieldRig.ModelLayer, true);
            _rightArm = library.Add("Sleeve", _anchor, FieldRig.ModelLayer, true);
            _anchor.gameObject.SetActive(false);
        }

        public bool IsActive { get; private set; }
        public Item Item { get; private set; }
        public float Lowering { get; private set; }
        public Transform Prop { get; private set; }

        public void Advance(Expedition session, FieldInteraction use, float dt, PlayerSight sight, float gait)
        {
            _clock += dt;
            if (session.Gift.IsActive == false && _parcel.Current != null)
            {
                _parcel.Hide();
            }

            ItemUse action = session.PlayerUse;

            if (use != null && use.IsHoldingMila())
            {
                _anchor.gameObject.SetActive(false);
                _height = 0;
                Prop = null;
                Lowering = 1;
                IsActive = true;
                return;
            }

            if (session.Cooking.IsActive)
            {
                _anchor.gameObject.SetActive(false);
                _height = 0;
                IsActive = true;
                Prop = null;
                Item = session.Cooking.Plan.Result;
                _phase = session.Cooking.Phase;
                Lowering = Ramp(0, .075f) * (1 - Ramp(.92f, 1));
                return;
            }

            if (action.IsActive && action.IsHelping || session.IsBeingTreated())
            {
                if (session.IsBeingTreated())
                {
                    action = session.MilaUse;
                }

                _anchor.gameObject.SetActive(false);
                _height = 0;
                IsActive = true;
                Prop = null;
                Item = action.Item;
                _phase = action.Phase;
                Lowering = Ramp(0, .098f) * (1 - Ramp(.916f, 1));
                return;
            }

            bool isAtStation = use != null && use.Focus != null && use.Fraction > 0;
            bool isTreating = action.IsActive || isAtStation;
            bool isReaching = UpdateReach(use, session, sight, dt, isTreating);
            IsActive = isTreating || isReaching;

            if (IsActive == false || session.Player.Body.IsDown)
            {
                Stow(dt);
                return;
            }

            if (action.IsActive)
            {
                _phase = action.Phase;
                Item = action.Item;
            }

            if (isAtStation)
            {
                _phase = use.Fraction;
                Item = Item.Bedroll;

                if (use.Focus.Station == Station.Clinic)
                {
                    Item = Item.Medkit;
                }
            }

            if (_anchor.gameObject.activeSelf == false)
            {
                _anchor.gameObject.SetActive(true);
            }

            Lowering = Ramp(0, .104f) * (1 - Ramp(.904f, 1));
            _height = Ramp(.077f, .236f) * (1 - Ramp(.792f, .977f));
            Vector2 sway = sight.Sway;
            float drift = Mathf.Sin(2.93f * _clock) * .0031f + gait * .008f;
            _anchor.localPosition = new Vector3(-sway.x * .000051f, drift + sway.y * .00004f, 0);
            _anchor.localPosition += Vector3.down * ((1 - _height) * DropDistance);
            _anchor.localRotation = Quaternion.Euler(9 * (1 - _height), 0, -.009f * sway.x - gait * 2.7f);
            _outgoing.AddRange(_visible);
            _visible.Clear();
            _isLeftUsed = false;
            _isRightUsed = false;

            if (isReaching)
            {
                Reach();
            }
            else
            {
                Show(session.IsLampOn);
            }

            _rightArm.gameObject.SetActive(_isRightUsed);
            _leftArm.gameObject.SetActive(_isLeftUsed);

            foreach (Transform outgoing in _outgoing)
            {
                if (_visible.Contains(outgoing) == false)
                {
                    outgoing.gameObject.SetActive(false);
                }
            }

            _outgoing.Clear();
        }

        private void Show(bool isLit)
        {
            switch (Item)
            {
                case Item.Water:
                    DrinkWater();
                    break;

                case Item.Rattle:
                    ThrowCan();
                    break;

                case Item.Broth:
                    EatBroth();
                    break;

                case Item.SweetDrink:
                    LiftCup();
                    break;

                case Item.Stew:
                    EatStew();
                    break;

                case Item.Milk:
                    SipMilk();
                    break;

                case Item.Tablets:
                    TakeTablet();
                    break;

                case Item.Dressing:
                case Item.Bandage:
                    DressArm();
                    break;

                case Item.Medkit:
                    OpenKit();
                    break;

                case Item.Bedroll:
                    SpreadRoll();
                    break;

                case Item.Lamp:
                    SwitchLamp(isLit);
                    break;
            }
        }

        private void Stow(float dt)
        {
            IsActive = false;
            Prop = null;

            if (Lowering <= 0 && _anchor.gameObject.activeSelf == false)
            {
                return;
            }

            Lowering = Mathf.MoveTowards(Lowering, 0, dt / ReturnSeconds);
            _height = Mathf.MoveTowards(_height, 0, dt * 1.7f / ReturnSeconds);
            Vector3 position = _anchor.localPosition;
            position.y = (_height - 1) * DropDistance;
            _anchor.localPosition = position;

            if (_height <= 0)
            {
                _anchor.gameObject.SetActive(false);
            }
        }

        private Transform Set(string key, Vector3 position, Quaternion rotation, float size = 1)
        {
            if (_props.TryGetValue(key, out Transform part) == false)
            {
                string piece = key;

                if (key == "RescuePalm")
                {
                    piece = "OpenPalm";
                }

                part = _library.Add(piece, _anchor, FieldRig.ModelLayer, true);
                part.name = key;
                _props.Add(key, part);
            }

            if (part.gameObject.activeSelf == false)
            {
                part.gameObject.SetActive(true);
            }

            part.SetLocalPositionAndRotation(position, rotation);
            part.localScale = Vector3.one * size;
            _visible.Add(part);
            return part;
        }

        private void Grasp(Transform hand, Vector3 socket, bool isLeft)
        {
            var elbow = new Vector3(.35f, -.316f, -.052f);

            if (isLeft)
            {
                elbow.x = -.35f;
            }

            Grasp(hand, socket, isLeft, elbow);
        }

        private void Grasp(Transform hand, Vector3 socket, bool isLeft, Vector3 elbow)
        {
            Transform arm = _rightArm;

            if (isLeft)
            {
                arm = _leftArm;
            }

            _isLeftUsed |= isLeft;
            _isRightUsed |= isLeft == false;
            Vector3 wrist = Local(hand, socket);
            Vector3 reach = wrist - elbow;
            arm.SetLocalPositionAndRotation(wrist, Quaternion.LookRotation(reach));
            arm.localScale = new Vector3(.87f, .87f, reach.magnitude / .48f);
        }

        private void Cradle(Transform container, float size = 1)
        {
            Vector3 position = Local(container, new Vector3(0, -.01f, 0));
            Transform hand = Set("Cradle", position, container.localRotation, size);
            Grasp(hand, new Vector3(-.097f, -.037f, -.059f), true);
        }

        private void Pinch(Vector3 position, Quaternion rotation)
        {
            Transform hand = Set("Pinch", position, rotation);
            Grasp(hand, new Vector3(.119f, -.046f, -.067f), false);
        }

        private void Hold(Vector3 position, Quaternion rotation)
        {
            Transform hand = Set("ThreadGrip", position, rotation);
            Grasp(hand, new Vector3(.096f, -.031f, -.075f), false);
        }

        private Vector3 Local(Transform part, Vector3 socket)
        {
            Vector3 scaled = Vector3.Scale(socket, part.localScale);
            return part.localPosition + part.localRotation * scaled;
        }

        private float Ramp(float from, float to)
        {
            float t = Mathf.InverseLerp(from, to, _phase);
            return Mathf.SmoothStep(0, 1, t);
        }

        private float Beat(float begin, float top, float leave, float end)
        {
            return Ramp(begin, top) * (1 - Ramp(leave, end));
        }
    }
}
