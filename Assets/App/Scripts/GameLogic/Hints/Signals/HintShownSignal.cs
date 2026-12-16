namespace App.Gameplay.Hints.Signals
{
    public struct HintShownSignal
    {
        /// <summary>The same hint is asked for again while it is still on the board.</summary>
        public bool IsRepeated;
    }
}
