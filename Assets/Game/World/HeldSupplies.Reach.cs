using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class HeldSupplies
    {
        private const float PickupDuration = .472f;
        private const float PressDuration = .317f;
        private MeshFilter _pickup;
        private Vector3 _target;
        private float _remaining;
        private bool _isCollecting;
        private bool _isReviving;
        private bool _isOffering;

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

            ItemUse gift = session.MilaUse;
            _isOffering = gift.IsActive && gift.IsReceived && gift.Phase < .352f && sight.Aim < .05f;

            if (_isOffering)
            {
                _remaining = 0;
                Item = gift.Item;
                _phase = Mathf.Clamp01(gift.Phase / .352f);
                return true;
            }

            _remaining -= dt;

            if (use.Handled != null)
            {
                _isCollecting = use.Handled.Station == Station.Supplies;
                _remaining = PressDuration;
                Vector3 point = sight.Eye.InverseTransformPoint(use.Handled.Position);
                _target = point / Mathf.Max(.2f, point.z);
                _target.x = Mathf.Clamp(_target.x, -.38f, .38f);
                _target.y = Mathf.Clamp(_target.y, -.31f, .31f);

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

            _phase = 1 - _remaining / PressDuration;

            if (_isCollecting)
            {
                _phase = 1 - _remaining / PickupDuration;
            }

            return true;
        }

        private void PreparePickup(SupplyPoint point)
        {
            MeshFilter filter = point.Target.GetComponentInChildren<MeshFilter>(true);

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
            float reach = Ramp(.18f, .622f);
            float drop = Ramp(.635f, .878f);
            var position = new Vector3(-.052f + reach * .048f, -.105f + reach * .032f, .355f + reach * .235f);
            var spin = Quaternion.Euler(6 - 13 * reach, -10 + 16 * reach, 4 - 9 * reach);

            if (_phase > .64f)
            {
                position += new Vector3(-.111f, -.053f - drop * .067f, -.087f - drop * .11f);
                Transform open = Set("OpenPalm", position, Quaternion.Euler(7, 24, 43 - 15 * drop));
                Grasp(open, Vector3.zero, true);
                return;
            }

            switch (Item)
            {
                case Item.Water:
                    Prop = Set("WaterBottle", position, spin);
                    Set("BottleCap", Local(Prop, Vector3.up * .1262f), spin);
                    Cradle(Prop, .9f);
                    break;

                case Item.Broth:
                    Prop = Set("BrothCup", position, spin);
                    SupportCup();
                    break;

                case Item.SweetDrink:
                    Prop = Set("SweetCup", position, spin);
                    SupportCup();
                    break;

                case Item.Milk:
                    Prop = Set("MilkTin", position, spin);
                    Set("MilkTop", Local(Prop, Vector3.up * .051f), spin);
                    Cradle(Prop);
                    break;

                case Item.Stew:
                    Prop = Set("StewTin", position, spin);
                    Set("PullTop", Local(Prop, Vector3.up * .051f), spin);
                    Cradle(Prop);
                    break;
            }
        }

        private void PocketSupply()
        {
            float close = Ramp(.168f, .418f);
            float pull = Ramp(.432f, .845f);
            var point = new Vector3(.516f * _target.x, .516f * _target.y, .516f);
            point += Vector3.Lerp(new Vector3(-.121f, -.091f, -.181f), Vector3.zero, close);
            point += new Vector3(-.073f, -.111f, -.149f) * pull;

            if (_phase < .363f)
            {
                var socket = new Vector3(-.102f, -.063f, -.066f);
                Transform open = Set("OpenPalm", point + socket, Quaternion.Euler(5, 28, 29 + close * 21), .96f);
                Grasp(open, Vector3.zero, true);
                return;
            }

            Mesh mesh = _pickup.sharedMesh;
            Vector3 extents = mesh.bounds.extents;
            float radius = Mathf.Max(extents.x, extents.z);
            float size = Mathf.Min(.052f / Mathf.Max(.001f, radius), .107f / Mathf.Max(.001f, extents.y));
            Quaternion spin = Quaternion.Euler(-13 - 12 * pull, 12 + 19 * pull, 8 + 14 * pull);
            Prop = _pickup.transform;
            Prop.gameObject.SetActive(true);
            Prop.localScale = Vector3.one * size;
            Prop.SetLocalPositionAndRotation(point - spin * (mesh.bounds.center * size), spin);
            _visible.Add(Prop);
            Transform hand = Set("Cradle", point - spin * Vector3.up * .016f, spin, .97f);
            Grasp(hand, new Vector3(-.097f, -.037f, -.059f), true);
        }

        private void PushButton()
        {
            float push = Beat(.111f, .403f, .489f, .882f);
            var point = new Vector3(.42f * _target.x, .42f * _target.y, .447f);
            point += Vector3.Lerp(new Vector3(-.233f, -.164f, -.171f), new Vector3(-.125f, -.021f, -.137f), push);
            Quaternion spin = Quaternion.Euler(-9 + 12 * push, 27 + 6 * push, 20 + 23 * push);
            Transform hand = Set("OpenPalm", point, spin, .97f);
            Grasp(hand, Vector3.zero, true);
        }
    }
}
