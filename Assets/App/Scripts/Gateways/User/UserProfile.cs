using System;
using System.Collections.Generic;
using App.Core.Board;

namespace App.Gateways.User
{
    /// <summary>Everything that outlives a session. New fields get their initial value in older saves.</summary>
    [Serializable]
    public class UserProfile
    {
        public const int HintsUntouched = -1;

        /// <summary>The level to open next, from 0.</summary>
        public int LevelIndex;

        /// <summary>
        /// <see cref="HintsUntouched"/> until the first hint is spent or earned: the starting number belongs to the config
        /// and may still change.
        /// </summary>
        public int HintsLeft = HintsUntouched;

        public int WinStreak;

        public List<LevelAttempts> Attempts = new List<LevelAttempts>();
        public LevelSnapshot Snapshot = new LevelSnapshot();
    }

    [Serializable]
    public class LevelAttempts
    {
        public string LevelId;
        public int Count;
    }

    /// <summary>A level left in the middle.</summary>
    [Serializable]
    public class LevelSnapshot
    {
        /// <summary>Empty when there is nothing to come back to.</summary>
        public string LevelId = string.Empty;

        /// <summary>0 means the player left on the lose screen and comes back to it.</summary>
        public int Hearts;

        public BoardSnapshot Board = new BoardSnapshot();
        public CameraSnapshot Camera = new CameraSnapshot();
    }

    /// <summary>The cell in the middle of the screen, may be between cells, and the zoom.</summary>
    [Serializable]
    public class CameraSnapshot
    {
        public float X;
        public float Y;

        /// <summary>0 in saves made before the view was kept.</summary>
        public float Scale;

        public bool IsSet => Scale > 0f;
    }
}
