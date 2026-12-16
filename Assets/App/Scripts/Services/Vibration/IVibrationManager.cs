namespace App.Services.Vibration
{
    public interface IVibrationManager
    {
        /// <summary>Whether haptics fire at all. Persisted.</summary>
        bool IsEnabled { get; set; }

        /// <param name="pattern">Milliseconds: off, on, off, on… A new pattern cuts off the one still playing.</param>
        void Vibrate(int[] pattern);
    }
}
