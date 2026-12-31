using UnityEngine;

namespace Landing.World
{
    public partial class MilaPoses
    {
        private const float MaximumStep = 1.067f;
        private readonly ShelfGrip _grip = new ShelfGrip();

        public void TakeSupply(SupplyPoint point, float phase, bool isLow)
        {
            if (_hands.Gesture == _grip && point != Pickup.Source)
            {
                _hands.Hide();
            }

            Pickup.Prepare(point);
            _ink.SetFootOffset(Vector3.zero);
            Begin(MilaMotion.Collect, Pickup.Target, Pickup);
            Vector3 basePoint = _frame.position;
            Vector3 view = Vector3.ProjectOnPlane(_observer.position - basePoint, Vector3.up).normalized;
            float depth = Vector3.Dot(view, _frame.forward);
            float lean = Ramp(phase, 0, .426f) * (1 - Ramp(phase, .569f, .941f));
            float step = Ramp(phase, 0, .466f) * (1 - Ramp(phase, .554f, .998f));
            if (isLow)
            {
                TakeFromFloor(basePoint, phase, depth, lean, step);
                return;
            }

            TakeFromShelf(basePoint, phase, depth, lean, step);
        }

        private void TakeFromFloor(Vector3 basePoint, float phase, float depth, float lean, float step)
        {
            _hands.Hide();
            var fingers = new Vector2(273, 369);
            Draw("Scavenge", new Vector4(.047f * lean, .01f * lean, .016f * lean, 3), .69f, IsFacingLeft());
            float touch = Ramp(phase, .113f, .384f) * (1 - Ramp(phase, .783f, .966f));
            depth *= .137f * touch;
            Vector3 palm = _ink.GetPaintPoint(fingers.x, fingers.y, depth, isAnchored: true);
            for (int i = 0; i < 3; i++)
            {
                Vector3 reach = palm - _ink.Pivot.position;
                Vector3 advance = Vector3.ProjectOnPlane(Pickup.Target - basePoint - reach, Vector3.up);
                _ink.SetFootOffset(Vector3.ClampMagnitude(advance, MaximumStep) * step);
                palm = _ink.GetPaintPoint(fingers.x, fingers.y, depth, isAnchored: true);
            }

            _frame.position = _ink.Pivot.position;
            float lift = Mathf.Clamp(Pickup.Target.y - palm.y, -.094f, .094f) * touch;
            _ink.ShowReach(depth, lift);
            Pickup.PickUp(palm + Vector3.up * lift, phase, true);
        }

        private void TakeFromShelf(Vector3 basePoint, float phase, float depth, float lean, float step)
        {
            bool isFlipped = IsFacingLeft();
            _grip.SetView(depth, isFlipped);
            float altitude = Pickup.Target.y - basePoint.y;
            float up = Mathf.InverseLerp(.826f, 1.594f, altitude);
            float side = .089f + .111f * up;
            Vector3 reach = _frame.right * side + _frame.forward * .381f;
            Vector3 advance = Vector3.ProjectOnPlane(Pickup.Target - basePoint, Vector3.up) - reach;
            _ink.SetFootOffset(Vector3.ClampMagnitude(advance, MaximumStep) * step);
            _frame.position = _ink.Pivot.position;
            var stance = new Vector4(.037f * lean, Mathf.Lerp(-.021f, .027f, up) * lean, -.009f * lean, 2);
            if (_grip.IsProfile)
            {
                Draw(_grip.View.Drawing, stance, 1, isFlipped);
            }
            else if (depth < 0)
            {
                Draw("Back", stance);
            }
            else
            {
                Draw("Idle", stance);
            }

            _hands.Align(_grip, _observer, true);
            float putAway = Ramp(phase, .577f, .976f);
            float room = Mathf.Sin(putAway * Mathf.PI);
            var belt = new Vector3(.129f, .926f, .298f);
            Vector3 target = Vector3.Lerp(_frame.position + reach + Vector3.up * altitude,
                _frame.TransformPoint(belt), putAway);
            target += _frame.TransformDirection(-.037f, .041f, .027f) * room;
            float radius = Pickup.GetRadius(_hands.Stage.forward, phase);
            Vector3 palm;
            if (_grip.IsProfile)
            {
                palm = _grip.ReachAcross(_hands.Stage, target, _observer.position, phase, radius, _ink);
            }
            else
            {
                palm = _grip.Take(_hands.Stage, target, phase, depth < 0, radius);
                if (depth >= 0)
                {
                    _ink.ShowGesture(_grip, 0, phase);
                }
            }

            _hands.Place(phase);
            Pickup.PickUp(palm, phase, false);
        }
    }
}
