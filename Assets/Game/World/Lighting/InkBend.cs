using UnityEngine;

namespace Landing.World
{
    public struct InkBend
    {
        public InkBend(Vector4 pulse)
        {
            Pulse = pulse;
        }

        public Vector4 Pulse { get; }

        public Vector2 GetOffset(float y)
        {
            float spine = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.19f, .727f, y));
            float head = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.66f, .911f, y));
            float chest = spine * (1 - .5f * head);
            Vector2 shift = new Vector2(Pulse.x, Pulse.y) * (spine + head * .56f);
            shift.y += Pulse.z * chest;
            shift.x -= Pulse.w * (head - chest * .36f);
            return shift;
        }

        public Vector2 GetDrawingPoint(Vector2 projected)
        {
            if (Pulse == Vector4.zero)
            {
                return projected;
            }

            float y = projected.y;
            for (int i = 0; i < 4; i++)
            {
                y = projected.y - GetOffset(y).y;
            }

            Vector2 source = projected - GetOffset(y);
            return source;
        }
    }
}
