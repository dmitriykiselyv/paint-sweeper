using System;
using UnityEngine;

namespace App.Gameplay.Config
{
    /// <summary>
    /// Balance and monetization in one serializable class, so the whole of it can later come from a remote config.
    /// </summary>
    [Serializable]
    public class GameConfig
    {
        [Min(1)] public int MaxHearts = 3;

        [Tooltip("Up to this level a mistake also blinks the numbers it contradicts: it teaches how the two are connected.")]
        [Min(0)] public int ShowBrokenCluesUpToLevel = 15;
    }
}
