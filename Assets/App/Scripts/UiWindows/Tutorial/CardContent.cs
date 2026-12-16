using System;

namespace App.UI.Tutorial
{
    /// <summary>What a tutorial card says.</summary>
    public readonly struct CardContent : IEquatable<CardContent>
    {
        public readonly string Text;

        /// <summary>The line under the text. Alone on the card it takes the place of the text.</summary>
        public readonly string Reminder;

        public readonly bool HasButton;

        public CardContent(string text, string reminder, bool hasButton)
        {
            Text = text;
            Reminder = reminder;
            HasButton = hasButton;
        }

        public bool IsEmpty => string.IsNullOrEmpty(Text) && string.IsNullOrEmpty(Reminder);

        public bool Equals(CardContent other) =>
            Text == other.Text && Reminder == other.Reminder && HasButton == other.HasButton;

        public override bool Equals(object other) => other is CardContent content && Equals(content);
        public override int GetHashCode() => HashCode.Combine(Text, Reminder, HasButton);
    }
}
