namespace App.Gameplay.Config
{
    /// <summary>The values shipped with the build. A remote config becomes another provider on top of this one.</summary>
    public class AssetGameConfigProvider : IGameConfigProvider
    {
        private readonly GameConfigSO _asset;

        public AssetGameConfigProvider(GameConfigSO asset)
        {
            _asset = asset;
        }

        public GameConfig Config => _asset.Values;
    }
}
