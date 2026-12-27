namespace Landing.Application
{
    public readonly struct Reply
    {
        public Reply(Topic topic, string text)
        {
            Topic = topic;
            Text = text;
        }

        public Topic Topic { get; }
        public string Text { get; }
    }
}
