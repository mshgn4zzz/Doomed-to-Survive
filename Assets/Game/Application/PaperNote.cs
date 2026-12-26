namespace Landing.Application
{
    public readonly struct PaperNote
    {
        public PaperNote(int east, int north, string caption)
        {
            East = east;
            North = north;
            Caption = caption;
        }

        public int East { get; }
        public int North { get; }
        public string Caption { get; }
    }
}
