using App.Gameplay.Config;

namespace App.Tests
{
    internal class FakeConfigProvider : IGameConfigProvider
    {
        public GameConfig Config { get; } = new GameConfig();
    }
}
