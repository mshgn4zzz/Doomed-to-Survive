using UnityEngine;

namespace Landing.World
{
    public class InkPairs
    {
        private readonly InkMount _arm;
        private readonly InkMount _leg;
        private readonly InkMount _tail;

        public InkPairs(ArtLibrary art, InkPatterns patterns)
        {
            _arm = new InkMount(art, patterns, "Arm");
            _leg = new InkMount(art, patterns, "Leg");
            _tail = new InkMount(art, patterns, "Tail");
        }

        public Sprite GetBacking(MaterialPropertyBlock properties, PaperActor ink, InkPiece piece,
            InkFrame frame)
        {
            if (piece.Name == "FarArm")
            {
                if (ink.Current == "Push" || ink.Current == "LowSide" && frame.IsSeparated)
                {
                    return _arm.Attach(properties, ink.Current, false, frame.IsRelief,
                        size: Vector2.one * .98f, isPrecise: true);
                }
            }

            if (piece.Name == "FarLeg" && ink.Current == "LowSide" && frame.IsSeparated)
            {
                return _leg.Attach(properties, ink.Current, false, frame.IsRelief,
                    size: Vector2.one * .982f, isPrecise: true);
            }

            if (piece.Name == "Tail" && frame.Exchange != null)
            {
                return _tail.Attach(properties, "Front1", false, frame.IsRelief);
            }

            if (piece.Name == "Tail" && ink.Views.Column == 0 &&
                frame.IsMoving && frame.IsArmed == false && frame.IsCrouching == false)
            {
                return _tail.Attach(properties, "Front1", false, frame.IsRelief);
            }

            return null;
        }
    }
}
