namespace App.Gameplay.Level.Signals
{
    public struct CellPaintedSignal
    {
        public int Cell;

        /// <summary>A sleeping number woke up in the cell.</summary>
        public bool IsNumberRevealed;
    }
}
