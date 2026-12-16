using App.Gameplay.Level.Signals;
using Zenject;

namespace App.Tests
{
    /// <summary>Everything <c>LevelSessionService</c> fires.</summary>
    internal static class LevelSignals
    {
        public static void Declare(DiContainer container)
        {
            container.DeclareSignal<LevelStartedSignal>().OptionalSubscriber();
            container.DeclareSignal<CellPaintedSignal>().OptionalSubscriber();
            container.DeclareSignal<CellCrossedSignal>().OptionalSubscriber();
            container.DeclareSignal<MistakeMadeSignal>().OptionalSubscriber();
            container.DeclareSignal<HeartsChangedSignal>().OptionalSubscriber();
            container.DeclareSignal<ColorSelectedSignal>().OptionalSubscriber();
            container.DeclareSignal<LevelCompletedSignal>().OptionalSubscriber();
            container.DeclareSignal<LevelFailedSignal>().OptionalSubscriber();
            container.DeclareSignal<LevelRevivedSignal>().OptionalSubscriber();
        }
    }
}
