namespace App.Services.Clock
{
    public interface ITimeProvider
    {
        /// <summary>Real seconds since the app started. Not affected by the device clock.</summary>
        double Now { get; }
    }
}
