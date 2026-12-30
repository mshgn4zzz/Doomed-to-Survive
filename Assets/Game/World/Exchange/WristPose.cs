using UnityEngine;

namespace Landing.World
{
    public readonly struct WristPose
    {
        public WristPose(GripDrawing drawing, Vector3 contact, float angle, float radius = .034f,
            float alignment = 0)
        {
            Drawing = drawing;
            Contact = contact;
            Angle = angle;
            Radius = radius;
            Alignment = alignment;
            Pointing = 0;
            if (drawing == GripDrawing.Trace)
            {
                Pointing = 1;
            }
        }

        private WristPose(GripDrawing drawing, Vector3 contact, float angle, float radius, float alignment,
            float pointing) : this(drawing, contact, angle, radius, alignment)
        {
            Pointing = pointing;
        }

        public GripDrawing Drawing { get; }
        public Vector3 Contact { get; }
        public float Angle { get; }
        public float Radius { get; }
        public float Alignment { get; }
        public float Pointing { get; }

        public WristPose MoveTo(WristPose next, float amount)
        {
            if (amount <= 0)
            {
                return this;
            }

            if (amount >= 1)
            {
                return next;
            }

            GripDrawing drawing = Drawing;
            if (amount > .47f)
            {
                drawing = next.Drawing;
            }

            return new WristPose(drawing, Vector3.Lerp(Contact, next.Contact, amount),
                Mathf.LerpAngle(Angle, next.Angle, amount), Mathf.Lerp(Radius, next.Radius, amount),
                Mathf.Lerp(Alignment, next.Alignment, amount), Mathf.Lerp(Pointing, next.Pointing, amount));
        }
    }
}
