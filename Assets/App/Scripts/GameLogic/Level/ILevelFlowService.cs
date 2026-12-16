namespace App.Gameplay.Level
{
    /// <summary>Decides which level is played next.</summary>
    public interface ILevelFlowService
    {
        int LevelCount { get; }
        void GoToLevel(int index);
    }
}
