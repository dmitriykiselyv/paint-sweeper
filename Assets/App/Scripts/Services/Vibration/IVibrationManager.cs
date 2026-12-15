namespace App.Services.Vibration
{
    public interface IVibrationManager
    {
        /// <summary>Whether haptics fire at all. Persisted - the Settings toggle writes it.</summary>
        bool IsEnabled { get; set; }

        void LightFeedback();
        void MediumFeedback();
        void HeavyFeedback();
    }
}
