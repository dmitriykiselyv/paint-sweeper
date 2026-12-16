using App.Gateways.User;

namespace App.Gameplay.Level
{
    /// <summary>Which level the player is on and how often they have tried it. Survives a restart of the app.</summary>
    public interface ILevelProgressService
    {
        int CurrentLevelIndex { get; }

        /// <summary>How many times the level was started from the beginning. Coming back to it does not count.</summary>
        int AttemptsOf(string levelId);

        /// <summary>Where the player was looking when they left the level in the middle.</summary>
        CameraSnapshot SavedView { get; }

        /// <returns>Null when this level was not left in the middle.</returns>
        LevelSnapshot FindSnapshot(string levelId);

        /// <summary>The level starts from the beginning: whatever was left in the middle is forgotten.</summary>
        void BeginAttempt(int levelIndex, string levelId);
    }
}
