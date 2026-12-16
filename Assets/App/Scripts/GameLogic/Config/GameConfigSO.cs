using UnityEngine;

namespace App.Gameplay.Config
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Paint Sweeper/Game Config")]
    public class GameConfigSO : ScriptableObject
    {
        public GameConfig Values = new GameConfig();
    }
}
