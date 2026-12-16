using UnityEngine;

namespace App.UI.Win
{
    public class WinOpenData
    {
        public WinOpenData(Sprite art)
        {
            Art = art;
        }

        /// <summary>Null on tutorial levels: they have no picture.</summary>
        public Sprite Art { get; }
    }
}
