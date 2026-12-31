using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class MilaCare : InkGesture
    {
        public void OfferArm(ItemUse use, float crouch)
        {
            float phase = use.Phase;
            float lift = Ramp(phase, 0, .279f) * (1 - Ramp(phase, .749f, .995f));
            float flinch = Ramp(phase, .504f, .563f) * (1 - Ramp(phase, .611f, .738f));
            float brace = Ramp(phase, .061f, .223f) * (1 - Ramp(phase, .775f, .922f));
            float level = .061f + .017f * flinch - crouch * .264f;
            float depth = -.327f + .021f * flinch + crouch * .057f;
            var hand = new Vector3(-.046f + .018f * flinch, level, depth);
            var give = new WristPose(GripDrawing.Loose, hand, -8 + 14 * flinch, .021f, .24f);
            var hold = new WristPose(GripDrawing.Brush, new Vector3(-.019f, .105f, -.118f), 17, .026f);
            Left = GetRest(1).MoveTo(give, lift);
            var across = new WristPose(GripDrawing.Loose, new Vector3(-.012f, -.155f, -.142f), -9, .019f);
            WristPose raise = GetRest(-1).MoveTo(across, brace);
            Right = raise.MoveTo(across.MoveTo(hold, brace), brace);
            Spread = .146f + .146f * flinch;
            FollowTools(hand, phase, brace, brace + .285f * flinch);
            Feeling = Mood.Exhausted;
            IsBlinking |= flinch > .72f;
            Reaction = new Vector4(0, .36f * flinch, 0, 0);
            if (use.IsApplied)
            {
                Feeling = Mood.Relieved;
            }
        }

        public Vector3 TakeTablet(ItemUse use, float crouch, Vector3 eye, Vector3 lips)
        {
            float phase = use.Phase;
            float accept = Ramp(phase, 0, .292f);
            float raise = Ramp(phase, .398f, .608f);
            float swallow = Ramp(phase, .57f, .637f) * (1 - Ramp(phase, .668f, .75f));
            float release = Ramp(phase, .653f, .981f);
            float brace = Ramp(phase, .024f, .324f) * (1 - Ramp(phase, .73f, .98f));
            var palm = new Vector3(-.052f, .046f - .179f * crouch, -.306f + .037f * crouch);
            var grip = new WristPose(GripDrawing.Loose, palm, 11, .016f);
            var pinch = new WristPose(GripDrawing.Dose, palm, 18, .008f);
            WristPose fingers = grip.MoveTo(pinch, Ramp(phase, .332f, .434f));
            float nod = -.012f + .014f * swallow;
            Vector3 mouth = Vector3.MoveTowards(lips + Vector3.up * nod, eye, .077f);
            Vector3 point = Vector3.Lerp(palm, mouth, raise);
            point += new Vector3(.016f, 0, -.046f) * Mathf.Sin(Mathf.PI * raise);
            var lift = new WristPose(GripDrawing.Dose, point, 18 + 34 * raise, .008f, .58f);
            Left = GetRest(1).MoveTo(fingers, accept).MoveTo(lift, Ramp(phase, .367f, .398f));
            var down = new WristPose(GripDrawing.Loose, new Vector3(.006f, -.104f, -.205f), -9, .019f);
            Left = Left.MoveTo(down, release).MoveTo(GetRest(1), Ramp(phase, .766f, .996f));
            var wait = new WristPose(GripDrawing.Brush, new Vector3(-.052f, .089f, -.113f), 37, .018f);
            var across = new WristPose(GripDrawing.Loose, new Vector3(-.025f, -.142f, -.146f), -9, .019f);
            WristPose fold = GetRest(-1).MoveTo(across, brace);
            Right = fold.MoveTo(across.MoveTo(wait, brace), brace);
            Spread = .28f + .109f * raise;
            float watch = accept * (1 - raise);
            FollowTools(palm, phase, watch, watch);
            Head = new Vector3(0, nod * brace, -.013f - swallow * .04f);
            Feeling = Mood.Exhausted;
            IsBlinking = swallow > .295f;
            Reaction = new Vector4(0, 0, 0, .348f * swallow);
            if (use.IsApplied)
            {
                Feeling = Mood.Relieved;
            }

            return palm;
        }

        public void Assist(PairTreatment care, ItemUse use, Transform stage, float crouch)
        {
            float phase = use.Phase;
            float lift = Ramp(phase, .045f, .311f) * (1 - Ramp(phase, .718f, .967f));
            float hold = Ramp(phase, .173f, .335f) * (1 - Ramp(phase, .726f, .887f));
            float level = .051f + .026f * hold - crouch * .321f;
            float depth = -.321f + .082f * crouch;
            Vector3 wrist = stage.TransformPoint(.061f, level, depth);
            float draw = Ramp(phase, 0, .273f) * (1 - Ramp(phase, .756f, .989f));
            var ready = Vector3.Lerp(new Vector3(-.18f, -.265f, -.048f),
                new Vector3(-.093f, -.059f - crouch * .227f, -.262f), draw);
            care.Present(use, wrist, stage.TransformPoint(ready));
            Vector3 tool = stage.InverseTransformPoint(care.Tool.position);
            Vector3 palm = stage.InverseTransformPoint(care.Wrist);
            Vector3 help = palm + new Vector3(.046f, -.033f, -.009f);
            var under = new WristPose(GripDrawing.Cradle, help, 23, .017f);
            float pressure = Ramp(phase, .366f, .474f) * (1 - Ramp(phase, .624f, .729f));
            float support = hold;
            if (use.Item == Item.Tablets)
            {
                support *= 1 - Ramp(phase, .483f, .718f);
            }

            Left = GetRest(1).MoveTo(under, support);
            Right = GetGrip(use.Item, tool, draw, pressure);
            Spread = .234f + .137f * hold;
            FollowTools(Vector3.Lerp(tool, palm, hold * .647f), phase, draw, lift + .237f * pressure);
            Feeling = Mood.Worried;
            Reaction = Vector4.zero;
            if (use.IsApplied)
            {
                Feeling = Mood.Relieved;
                Reaction = new Vector4(0, 0, .547f, .623f * lift);
            }
        }

        private WristPose GetGrip(Item item, Vector3 contact, float lift, float pressure)
        {
            float angle = Mathf.Lerp(-77, 29, lift);
            if (item == Item.Tablets)
            {
                return new WristPose(GripDrawing.Pinch, contact + new Vector3(-.013f, -.007f, .003f),
                    angle, .018f);
            }

            if (item == Item.Medkit)
            {
                return new WristPose(GripDrawing.Pinch, contact + new Vector3(-.009f, .003f, -.004f),
                    angle + 31 * pressure, .024f);
            }

            return new WristPose(GripDrawing.Cradle, contact + new Vector3(-.009f, -.011f, -.002f),
                angle - 12 * pressure, .034f);
        }
    }
}
