using System.Collections.Generic;
using UnityEngine;

namespace App.Gameplay.Level
{
    /// <summary>The levels in the order they are played. Drag to reorder: everything a level needs moves with it.</summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Paint Sweeper/Level Catalog")]
    public class LevelCatalogSO : ScriptableObject
    {
        [Tooltip("Cards on the first levels after the tutorial, one for each.")]
        public TextAsset Tips;

        public List<LevelEntry> Levels = new List<LevelEntry>();
    }
}
