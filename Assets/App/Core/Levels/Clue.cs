namespace App.Core.Levels
{
    /// <summary>A number on the board: how many of the 8 neighbours share its cell's colour.</summary>
    public readonly struct Clue
    {
        public readonly int Color;
        public readonly int Number;

        /// <summary>A sleeping number: the cell looks empty, the number shows up once it is painted right.</summary>
        public readonly bool IsLatent;

        public Clue(int color, int number, bool isLatent)
        {
            Color = color;
            Number = number;
            IsLatent = isLatent;
        }
    }
}
