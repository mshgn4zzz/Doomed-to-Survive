namespace Landing.World
{
    public readonly struct InkFrame
    {
        public InkFrame(PaperActor actor, MilaPoses poses, float seconds, bool isRelief,
            bool isSeparated = false, bool isWatching = false)
            : this(actor, seconds, isRelief, isSeparated, isWatching)
        {
            IsArmed = poses.IsRaised;
            IsBracing = poses.Motion == MilaMotion.Push;
            IsChangingMagazine = poses.IsRaised && actor.Current.StartsWith("Reload", System.StringComparison.Ordinal);
            if (poses.Gesture != null && (poses.Gesture is ShelfGrip || actor.Current == "Idle" ||
                actor.Current == "Back"))
            {
                Gesture = poses.Gesture;
            }

            ShotAge = poses.TimeAfterShot;
            ReloadPhase = poses.ReloadPhase;
        }

        public InkFrame(PaperActor actor, float seconds, bool isRelief, bool isSeparated = false,
            bool isWatching = false)
        {
            Gesture = null;
            Seconds = seconds;
            IsRelief = isRelief;
            IsSeparated = isSeparated;
            IsWatching = isWatching;
            IsArmed = false;
            IsChangingMagazine = false;
            IsBracing = false;
            IsMoving = actor.Stride.y > 0;
            IsRunning = actor.Stride.y == 2;
            IsCrouching = actor.Stride.y == 3;
            ShotAge = 1;
            ReloadPhase = 0;
        }

        public InkGesture Gesture { get; }
        public float Seconds { get; }
        public bool IsRelief { get; }
        public bool IsSeparated { get; }
        public bool IsWatching { get; }
        public bool IsArmed { get; }
        public bool IsChangingMagazine { get; }
        public bool IsBracing { get; }
        public bool IsMoving { get; }
        public bool IsRunning { get; }
        public bool IsCrouching { get; }
        public float ShotAge { get; }
        public float ReloadPhase { get; }
    }
}
