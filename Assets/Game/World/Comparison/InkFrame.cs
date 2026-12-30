namespace Landing.World
{
    public readonly struct InkFrame
    {
        public InkFrame(PaperActor actor, MilaPoses poses, float seconds, bool isRelief,
            bool isSeparated = false, bool isWatching = false)
            : this(actor, seconds, isRelief, isSeparated, isWatching)
        {
            IsArmed = poses.IsRaised;
            if (poses.Parcel.IsExchanging && actor.Current == "Idle")
            {
                Exchange = poses.Parcel.Act;
            }

            ShotAge = poses.TimeAfterShot;
            ReloadPhase = poses.ReloadPhase;
        }

        public InkFrame(PaperActor actor, float seconds, bool isRelief, bool isSeparated = false,
            bool isWatching = false)
        {
            Exchange = null;
            Seconds = seconds;
            IsRelief = isRelief;
            IsSeparated = isSeparated;
            IsWatching = isWatching;
            IsArmed = false;
            IsMoving = actor.Stride.y > 0;
            IsRunning = actor.Stride.y == 2;
            IsCrouching = actor.Stride.y == 3;
            IsLooking = isWatching || IsMoving && IsCrouching == false &&
                actor.Current != "Aim" && actor.Current != "AimRifle";
            ShotAge = 1;
            ReloadPhase = 0;
        }

        public ParcelAct Exchange { get; }
        public float Seconds { get; }
        public bool IsRelief { get; }
        public bool IsSeparated { get; }
        public bool IsWatching { get; }
        public bool IsArmed { get; }
        public bool IsMoving { get; }
        public bool IsRunning { get; }
        public bool IsCrouching { get; }
        public bool IsLooking { get; }
        public float ShotAge { get; }
        public float ReloadPhase { get; }
    }
}
