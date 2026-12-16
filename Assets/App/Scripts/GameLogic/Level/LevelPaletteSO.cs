using UnityEngine;

namespace App.Gameplay.Level
{
    /// <summary>
    /// The colours of a level: two bright ones, a light one and a dark one. A level with 3 colours plays the first
    /// three, and the dark one is left for the digits on light tiles.
    /// </summary>
    [CreateAssetMenu(fileName = "Palette", menuName = "Paint Sweeper/Level Palette")]
    public class LevelPaletteSO : ScriptableObject
    {
        public const int ColorCount = 4;

        public Color32[] Colors = new Color32[ColorCount];

        public Color32 Accent => Colors[1];
        public Color32 Ink => Colors[3];
    }
}
