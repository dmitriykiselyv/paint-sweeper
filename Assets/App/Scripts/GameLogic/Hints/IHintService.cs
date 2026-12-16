using App.Core.Hints;
using Cysharp.Threading.Tasks;

namespace App.Gameplay.Hints
{
    /// <summary>Hints the player has and the one on the board. It stays until the player makes the move it shows.</summary>
    public interface IHintService
    {
        int HintsLeft { get; }

        /// <summary>Null when no hint is on the board.</summary>
        Hint Current { get; }

        /// <summary>
        /// Shows the next move, for a rewarded video when there are no hints left. While a hint is on the board it is only
        /// shown again, for nothing.
        /// </summary>
        UniTask<HintRequestResult> RequestAsync();
    }
}
