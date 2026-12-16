using System;
using System.IO;
using UnityEngine;

namespace App.Gameplay.Config
{
    /// <summary>
    /// Development only: lays <c>config.json</c> from the data folder of the app over the values of the build, to tune the
    /// game on a phone without building it again. A remote config works the same way, with the JSON from a server.
    /// </summary>
    public class LocalOverrideGameConfigProvider : IGameConfigProvider
    {
        private const string FileName = "config.json";

        public LocalOverrideGameConfigProvider(GameConfigSO asset)
        {
            Config = asset.Values;

            string path = Path.Combine(Application.persistentDataPath, FileName);
            if (!File.Exists(path))
                return;

            try
            {
                Config = asset.Values.WithOverrides(File.ReadAllText(path));
                Debug.Log($"[Config] Values are overridden by {path}");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogError($"[Config] {path} is ignored: {e.Message}");
            }
        }

        public GameConfig Config { get; }
    }
}
