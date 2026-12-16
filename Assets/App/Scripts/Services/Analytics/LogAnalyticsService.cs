using System.Linq;
using UnityEngine;

namespace App.Services.Analytics
{
    /// <summary>Stands in for an analytics SDK: events go to the log.</summary>
    public class LogAnalyticsService : IAnalyticsService
    {
        public void Track(string eventName, params (string Name, object Value)[] parameters) =>
            Debug.Log($"[Analytics] {eventName} {string.Join(", ", parameters.Select(static p => $"{p.Name}={p.Value}"))}");
    }
}
