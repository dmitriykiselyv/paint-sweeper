using App.Services.Ads;
using Cysharp.Threading.Tasks;

namespace App.Gameplay.Level
{
    /// <summary>Leads the player from level to level. While one step is under way the others do nothing.</summary>
    public interface ILevelFlowService
    {
        bool IsReviveFree { get; }

        /// <summary>Starts the level from the beginning or from where it was left.</summary>
        void OpenLevel(int index);

        /// <summary>After a win: an interstitial if its time has come, then the next level.</summary>
        /// <returns>False when another step was under way.</returns>
        UniTask<bool> GoToNextLevelAsync();

        /// <summary>After a loss: an interstitial if its time has come, then the same level from the beginning.</summary>
        /// <returns>False when another step was under way.</returns>
        UniTask<bool> RestartAsync();

        /// <returns>Null when another step was under way. The level goes on only when the revive is granted.</returns>
        UniTask<RewardedResult?> ReviveAsync();
    }
}
