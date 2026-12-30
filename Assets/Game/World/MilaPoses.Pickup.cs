using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPoses
    {
        public void TakeSupply(SupplyPoint point, float phase, bool isLow)
        {
            const float MaximumStep = 1.067f;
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
            Vector2 fingers;
            if (isLow)
            {
                fingers = new Vector2(273, 369);
                Draw("Scavenge", new Vector4(.047f * lean, .01f * lean, .016f * lean, 3), .69f, IsFacingLeft());
                depth *= .137f;
            }
            else if (Mathf.Abs(depth) < .879f)
            {
                fingers = new Vector2(349, 151);
                DrawReach(shelf, lean, withdraw);
                depth *= .349f - .147f * withdraw;
            }
            else
            {
                fingers = DrawFront(shelf, lean);
                depth *= .351f - .163f * withdraw;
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
            float size = Mathf.Clamp((shelf + .037f) / 1.238f, .917f, 1.015f);
            float lift = shelf / (1.77f * size) - .699f;
            float rise = Mathf.Clamp(lift * .47f, -.062f, .058f);
            float stretch = Mathf.Clamp(lift - rise, -.144f, .194f);
            float lower = Mathf.Lerp(.039f, .132f, Mathf.InverseLerp(.83f, 1.302f, shelf));
            var stance = new Vector4(.064f * lean, rise * lean, stretch * lean - lower * withdraw, 4);
            Draw("Push", stance, size, IsFacingLeft());
            _ink.React(Mood.Listening, 0, lean);
        }

        private Vector2 DrawFront(float shelf, float lean)
        {
            if (shelf > 1.456f)
            {
                float rise = Mathf.Clamp(shelf - 1.354f, -.146f, .296f) * lean;
                var above = new Vector4(.038f * lean, rise / 1.77f, -.018f * lean, 2);
                Draw("Hi", above, 1, IsFacingLeft() == false);
                return new Vector2(42, 215);
            }

            float lift = Mathf.Clamp(shelf - 1.093f, -.19f, .288f) * lean;
            var stance = new Vector4(.061f * lean, lift / 1.237f, -.014f * lean, 2);
            Draw("Give", stance, 1, IsFacingLeft() == false);
            return new Vector2(74, 194);
        }
    }
}
