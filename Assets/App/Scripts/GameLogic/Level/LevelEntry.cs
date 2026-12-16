using System;
using UnityEngine;

namespace App.Gameplay.Level
{
    [Serializable]
    public class LevelEntry
    {
        public TextAsset Level;
        public LevelPaletteSO Palette;

        [Tooltip("Shown on the win screen. Without it the win screen keeps the mosaic of the level.")]
        public Sprite VictoryArt;

        [Tooltip("Guided steps. Set only for tutorial levels.")]
        public TextAsset Tutorial;

        public bool IsTutorial => Tutorial != null;
    }
}
