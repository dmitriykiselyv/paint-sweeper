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

        [Tooltip("Only for a palette the tutorial talks about.")]
        public string[] ColorNames = System.Array.Empty<string>();

        public Color32 Accent => Colors[1];
        public Color32 Ink => Colors[3];

        public string NameOf(int color) => color < ColorNames.Length ? ColorNames[color] : "this colour";

        /// <summary>Digits and crosses on a tile: dark on a light one, white on the others.</summary>
        public Color32 TextColorOn(int color)
        {
            const float lightTile = 150f;

            Color32 tile = Colors[color];
            float luminance = .299f * tile.r + .587f * tile.g + .114f * tile.b;
            return luminance > lightTile ? Ink : new Color32(255, 255, 255, 255);
        }
    }
}
