using UnityEngine;
using Zenject;

namespace App.Starter
{
    /// <summary>App-wide startup: applies the display settings.</summary>
    public class AppStarter : IInitializable
    {
        private const int TargetFrameRate = 60;

        public void Initialize()
        {
            Application.targetFrameRate = TargetFrameRate;

            // vSync off so targetFrameRate is what actually governs; with vSync on, Unity ignores it.
            QualitySettings.vSyncCount = 0;
        }
    }
}
