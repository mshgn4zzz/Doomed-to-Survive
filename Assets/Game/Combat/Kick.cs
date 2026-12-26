namespace Landing.Combat
{
    public readonly struct Kick
    {
        public Kick(float side, float rise)
        {
            Side = side;
            Rise = rise;
        }

        public float Side { get; }
        public float Rise { get; }
    }
}
