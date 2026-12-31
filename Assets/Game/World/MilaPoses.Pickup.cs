using Landing.Survival;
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

            _ink.SetFootOffset(Vector3.zero);
            Pickup.Prepare(point, isLow, _ink.Pivot.position);
            Begin(MilaMotion.Collect, Pickup.Aim, Pickup);
            Vector3 basePoint = _frame.position;
            if (isLow)
            {
                _frame.rotation *= Quaternion.Euler(0, -63, 0);
            }

            float lean = Ramp(phase, 0, .426f) * (1 - Ramp(phase, .569f, .941f));
            float step = Ramp(phase, 0, .466f) * (1 - Ramp(phase, .554f, .998f));
            if (isLow)
            {
                TakeFromFloor(basePoint, phase, lean, step);
                return;
            }

            TakeFromShelf(basePoint, phase, lean, step);
        }

        private void TakeFromFloor(Vector3 basePoint, float phase, float lean, float step)
        {
            Vector3 ground = Vector3.ProjectOnPlane(Pickup.Target - basePoint, Vector3.up);
            float reach = .26f;
            if (Pickup.Source.Item == Item.Tape)
            {
                reach = .209f;
            }

            Vector3 rest = _frame.InverseTransformDirection(ground);
            var gripPoint = new Vector3(.221f, 0, .089f);
            Vector3 offset = gripPoint + Vector3.ClampMagnitude(rest - gripPoint, .057f);
            offset = Vector3.ClampMagnitude(offset, reach);
            Vector3 advance = ground - _frame.TransformDirection(offset);
            _ink.SetFootOffset(Vector3.ClampMagnitude(advance, MaximumStep) * step);
            _frame.position = _ink.Pivot.position;
            var stance = new Vector4(.05f * lean, -.036f * lean, .008f * lean, 3);
            var views = _ink.Views;
            _ink.ShowDirection(views.Crouch, _frame.forward, _observer.position, .646f, isRelief: IsRelief,
                stance: stance);
            _grip.Kneel(views.Index);
            _hands.Align(_grip, _observer, true);

            float take = Ramp(phase, .015f, .436f);
            float store = Ramp(phase, .575f, .963f);
            var start = new Vector3(.135f, .458f, .169f);
            var end = new Vector3(.252f, .464f, .268f);
            offset.y = Pickup.Target.y - basePoint.y + .012f;
            Vector3 grip = Vector3.Lerp(Vector3.Lerp(start, offset, take), end, store);
            grip.x += Mathf.Sin(take * Mathf.PI) * .026f + Mathf.Sin(store * Mathf.PI) * .031f;
            grip.z += Mathf.Sin(store * Mathf.PI) * .024f;
            Vector3 palm = _frame.position + _frame.TransformDirection(grip);
            float radius = Pickup.GetRadius(_hands.Stage.forward, phase);
            _grip.ReachDown(_hands.Stage, palm, _observer.position, phase, radius, _ink, Pickup.Source.Item);
            _hands.Place(phase);
            Pickup.PickUp(palm, phase);
        }

        private void TakeFromShelf(Vector3 basePoint, float phase, float lean, float step)
        {
            float altitude = Pickup.Target.y - basePoint.y;
            float up = Mathf.InverseLerp(.826f, 1.594f, altitude);
            float side = .089f + .111f * up;
            Vector3 reach = _frame.right * side + _frame.forward * .381f;
            Vector3 advance = Vector3.ProjectOnPlane(Pickup.Target - basePoint, Vector3.up) - reach;
            _ink.SetFootOffset(Vector3.ClampMagnitude(advance, MaximumStep) * step);
            _frame.position = _ink.Pivot.position;
            var stance = new Vector4(.037f * lean, Mathf.Lerp(-.021f, .027f, up) * lean, -.009f * lean, 2);
            var views = _ink.Views;
            _ink.ShowDirection(views.Standing, _frame.forward, _observer.position, isRelief: IsRelief, stance: stance);
            _grip.SetView(views.Column, views.IsMirrored);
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
                bool isBack = views.Column > 0;
                palm = _grip.Take(_hands.Stage, target, phase, isBack, radius);
                if (isBack == false)
                {
                    _ink.ShowGesture(_grip, 0, phase);
                }
            }

            _hands.Place(phase);
            Pickup.PickUp(palm, phase);
        }
    }
}
