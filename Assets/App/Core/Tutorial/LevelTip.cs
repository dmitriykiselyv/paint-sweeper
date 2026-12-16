namespace App.Core.Tutorial
{
    /// <summary>A card on a usual level. It goes away by itself and asks for nothing.</summary>
    public sealed class LevelTip
    {
        public LevelTip(string text, string reminder, float time)
        {
            Text = text;
            Reminder = reminder;
            Time = time;
        }

        public string Text { get; }
        public string Reminder { get; }

        /// <summary>Seconds on the screen.</summary>
        public float Time { get; }
    }
}
