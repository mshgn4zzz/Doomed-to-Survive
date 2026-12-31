using Landing.Application;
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
            float shelf = Pickup.Target.y - basePoint.y;
            float lean = Ramp(phase, 0, .426f) * (1 - Ramp(phase, .569f, .941f));
            float step = Ramp(phase, 0, .407f) * (1 - Ramp(phase, .582f, .991f));
            float withdraw = Ramp(phase, .596f, .948f);
            if (isLow == false && Mathf.Abs(depth) >= .879f)
            {
                TakeFromShelf(basePoint, phase, depth < 0, lean, step);
                return;
            }

            _hands.Hide();
            Vector2 fingers;
            if (isLow)
            {
                fingers = new Vector2(273, 369);
                Draw("Scavenge", new Vector4(.047f * lean, .01f * lean, .016f * lean, 3), .69f, IsFacingLeft());
                depth *= .137f;
            }
            else
            {
                fingers = new Vector2(349, 151);
                DrawReach(shelf, lean, withdraw);
                depth *= .349f - .147f * withdraw;
            }

            float touch = Ramp(phase, .113f, .384f) * (1 - Ramp(phase, .783f, .966f));
            depth *= touch;
            Vector3 palm = _ink.GetPaintPoint(fingers.x, fingers.y, depth, isAnchored: true);
            for (int i = 0; i < 3; i++)
            {
                Vector3 reach = palm - _ink.Pivot.position;
                Vector3 advance = Vector3.ProjectOnPlane(Pickup.Target - basePoint - reach, Vector3.up);
                _ink.SetFootOffset(Vector3.ClampMagnitude(advance, MaximumStep) * step);
                palm = _ink.GetPaintPoint(fingers.x, fingers.y, depth, isAnchored: true);
            }

            _frame.position = _ink.Pivot.position;
            float lift = 0;
            if (isLow)
            {
                lift = Mathf.Clamp(Pickup.Target.y - palm.y, -.094f, .094f) * touch;
            }

            _ink.ShowReach(depth, lift);
            Pickup.PickUp(palm + Vector3.up * lift, phase, isLow);
        }

        private void DrawReach(float shelf, float lean, float withdraw)
        {
            float size = Mathf.Clamp((shelf + .037f) / 1.238f, .967f, 1.005f);
            float lift = shelf / (1.77f * size) - .699f;
            float rise = Mathf.Clamp(lift * .29f, -.039f, .033f);
            float stretch = Mathf.Clamp(lift - rise, -.198f, .218f);
            float lower = Mathf.Lerp(.039f, .132f, Mathf.InverseLerp(.83f, 1.302f, shelf));
            var stance = new Vector4(.039f * lean, rise * lean, stretch * lean - lower * withdraw, 4);
            Draw("Push", stance, size, IsFacingLeft());
            _ink.React(Mood.Listening, 0, lean);
        }

        private void TakeFromShelf(Vector3 basePoint, float phase, bool isBack, float lean, float step)
        {
            float altitude = Pickup.Target.y - basePoint.y;
            float up = Mathf.InverseLerp(.826f, 1.594f, altitude);
            float side = .129f + .116f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.236f, 1.571f, altitude));
            Vector3 reach = _frame.right * side + _frame.forward * .381f;
            Vector3 advance = Vector3.ProjectOnPlane(Pickup.Target - basePoint, Vector3.up) - reach;
            _ink.SetFootOffset(Vector3.ClampMagnitude(advance, MaximumStep) * step);
            _frame.position = _ink.Pivot.position;
            var stance = new Vector4(.037f * lean, Mathf.Lerp(-.021f, .027f, up) * lean, -.009f * lean, 2);
            if (isBack)
            {
                Draw("Back", stance);
            }
            else
            {
                Draw("Idle", stance);
            }

            _hands.Align(_grip, _observer, true);
            Vector3 target = _frame.position + reach + Vector3.up * altitude;
            float radius = Pickup.GetRadius(_hands.Stage.forward, phase);
            Vector3 palm = _grip.Take(_hands.Stage, target, phase, isBack, radius);
            _hands.Place(phase);
            if (isBack == false)
            {
                _ink.ShowGesture(_grip, 0, phase);
            }

            Pickup.PickUp(palm, phase, false);
        }
    }
}
