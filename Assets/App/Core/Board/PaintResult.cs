namespace App.Core.Board
{
    public enum PaintResult
    {
        /// <summary>The cell is outside the shape or already painted.</summary>
        Ignored,

        /// <summary>Wrong colour: the cell stays empty and gets a cross of that colour.</summary>
        Wrong,

        Painted,

        /// <summary>Painted, and a sleeping number woke up in the cell.</summary>
        PaintedWithNumber,
    }
}
