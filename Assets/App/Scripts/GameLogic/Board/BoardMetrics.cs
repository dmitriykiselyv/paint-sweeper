namespace App.Gameplay.Board
{
    /// <summary>Board geometry in world units. One unit is one CSS pixel of the prototype at scale 1.</summary>
    public static class BoardMetrics
    {
        public const float CellSize = 44f;
        public const float Gap = 3f;
        public const float Step = CellSize + Gap;

        public static float LengthOf(int cells) => cells * Step - Gap;
        public static float CenterOf(float coordinate) => coordinate * Step + CellSize * .5f;
    }
}
