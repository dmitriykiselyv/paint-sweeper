using UnityEngine;

namespace App.Services.Clock
{
    public class UnityTimeProvider : ITimeProvider
    {
        public double Now => Time.realtimeSinceStartupAsDouble;
    }
}
