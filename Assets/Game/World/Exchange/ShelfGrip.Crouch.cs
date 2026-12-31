using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class ShelfGrip
    {
        private readonly CrouchSleeve[] _knees =
        {
            new CrouchSleeve("LowFront", new Vector2(59, 214), new Vector2(41, 267), new Vector2(99, 290),
                0, 259, 18, 259, 29, 267, 41, 272, 60, 276, 60, 286, 96, 275, 110, 279, 125, 294, 125, 315, 108, 323,
                87, 326, 64, 323, 45, 326, 20, 320, 1, 299),
            new CrouchSleeve("LowNear", new Vector2(125, 207), new Vector2(100, 255), new Vector2(173, 296),
                46, 236, 73, 247, 95, 260, 121, 272, 115, 279, 116, 288, 136, 285, 158, 277, 177, 273, 191, 278,
                201, 288, 206, 304, 204, 322, 193, 330, 123, 336, 85, 324, 58, 310, 52, 303),
            new CrouchSleeve("LowSide", new Vector2(152, 213), new Vector2(131, 264), new Vector2(211, 296),
                112, 269, 126, 267, 145, 270, 156, 275, 146, 286, 159, 292, 179, 292, 199, 282,
                216, 272, 237, 272, 263, 286, 270, 308, 263, 323, 236, 319, 217, 313, 177, 323, 136, 331,
                105, 325, 94, 316, 98, 291),
            new CrouchSleeve("LowFar", new Vector2(179, 214), new Vector2(172, 261), new Vector2(223, 294),
                151, 268, 162, 265, 177, 265, 195, 271, 188, 284, 193, 288, 203, 281, 222, 271,
                242, 277, 258, 297, 260, 313, 238, 317, 217, 314, 179, 323, 147, 319, 138, 304),
            new CrouchSleeve("LowBack", new Vector2(168, 216), new Vector2(178, 269), new Vector2(178, 308),
                154, 276, 170, 272, 186, 267, 202, 259, 223, 254, 223, 312, 202, 326, 191, 329, 163, 303),
            new CrouchSleeve("LowFar", new Vector2(125, 221), new Vector2(132, 275), new Vector2(207, 295)),
            new CrouchSleeve("LowSide", new Vector2(166, 215), new Vector2(171, 264), new Vector2(248, 291),
                236, 283, 245, 281, 258, 290, 267, 303, 264, 314, 254, 316, 249, 304),
            new CrouchSleeve("LowNear", new Vector2(206, 223), new Vector2(219, 269), new Vector2(238, 297),
                202, 278, 221, 272, 232, 264, 259, 264, 273, 299, 264, 318, 240, 318, 218, 303, 204, 301,
                195, 284)
        };

        public CrouchSleeve Kneeling { get; private set; }
        public bool IsGathering { get; private set; }

        public void Kneel(int index)
        {
            IsFar = index > 4;
            IsGathering = true;
            Kneeling = _knees[index];
            View = Kneeling.View;
        }

        public void ReachDown(Transform stage, Vector3 contact, Vector3 observer, float phase, float radius,
            PaperActor ink, Item item)
        {
            _reach = 0;
            _support = 0;
            _lift = 0;
            Rotation = 0;
            Shoulder = Locate(stage, ink, View.Shoulder);
            Seam = Locate(stage, ink, View.Cuff);
            Vector3 palm = stage.InverseTransformPoint(contact);
            float sign = -1;
            if (View.Drawing == "LowBack" || ink.Surface.flipX)
            {
                sign = 1;
            }

            Vector3 start = Locate(stage, ink, View.Fingers);
            palm = Vector3.Lerp(start, palm, Ramp(phase, 0, .379f));
            BendDown(stage.InverseTransformPoint(observer), palm, sign, phase);
            float close = Ramp(phase, .405f, .521f);
            var grip = GripDrawing.Cradle;
            if (close >= .5f)
            {
                grip = GripDrawing.Fist;
            }

            if (phase < .102f)
            {
                grip = GripDrawing.Rest;
            }

            _wrap = .812f;
            if (IsFar || View.Drawing == "LowBack")
            {
                _wrap = 0;
            }

            float wrist = Mathf.Lerp(-89, -29, Ramp(phase, .569f, .894f));
            if (close >= .5f && (item == Item.Stew || item == Item.Tape))
            {
                grip = GripDrawing.Pinch;
            }

            var hand = new WristPose(grip, palm, wrist, radius);
            if (sign > 0)
            {
                Left = hand;
                _support = 1;
            }
            else
            {
                Right = hand;
                _reach = 1;
            }
        }

        private void BendDown(Vector3 eye, Vector3 palm, float sign, float phase)
        {
            Vector3 ray = palm - eye;
            Vector3 tip = eye - ray * (eye.z / Mathf.Max(.06f, ray.z));
            Vector3 offset = tip - Seam;
            float span = Mathf.Max(.02f, offset.magnitude);
            Vector3 axis = offset / span;
            var pole = new Vector3(-axis.y, axis.x, 0);
            float elongation = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.181f, .535f, span));
            float lift = Ramp(phase, 0, .321f) * (1 - Ramp(phase, .59f, .9f));
            float along = Mathf.Clamp(.384f * span, .097f, .22f);
            float curve = .118f - .072f * elongation;
            Vector3 low = new Vector3(.048f * sign, -.095f, 0);
            if (View.Drawing == "LowBack")
            {
                low = new Vector3(.038f, -.128f, 0);
            }

            Vector3 arc = axis * Mathf.Max(.021f, along) + pole * (sign * curve);
            Hinge = Seam + Vector3.Lerp(low, arc, Mathf.Max(lift, elongation));
            ElbowDepth = palm.z * .52f;
        }
    }
}
