using System.Collections.Generic;
using UnityEngine;

namespace App.Gameplay.Level
{
    /// <summary>The levels in the order they are played. Drag to reorder: everything a level needs moves with it.</summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Paint Sweeper/Level Catalog")]
    public class LevelCatalogSO : ScriptableObject
    {
        public List<LevelEntry> Levels = new List<LevelEntry>();
    }
}
