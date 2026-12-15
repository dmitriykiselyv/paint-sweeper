using System;
using App.Services.Vibration.Signals;
using UnityEngine;
using Zenject;

namespace App.Services.Vibration
{
    /// <summary>
    /// Placeholder haptics. <c>Handheld.Vibrate()</c> is a single fixed buzz with no control over
    /// strength or length, and it exists on Android only - so all three levels below currently feel
    /// identical on Android and do nothing at all on iOS.
    /// </summary>
    /// <remarks>
    /// The three methods are kept apart anyway, because call sites should say which feedback they
    /// mean while the implementation is still a stub: swapping in a real haptics plugin then touches
    /// this file and nothing else.
    /// </remarks>
    public class VibrationManager : IVibrationManager, IInitializable, IDisposable
    {
        private const string PrefsKey = "settings.vibration";

        private readonly SignalBus _signalBus;

        private bool _isEnabled = true;

        public VibrationManager(SignalBus signalBus)
        {
            _signalBus = signalBus;
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                _isEnabled = value;
                PlayerPrefs.SetInt(PrefsKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public void Initialize()
        {
            _isEnabled = PlayerPrefs.GetInt(PrefsKey, 1) == 1;

            _signalBus.Subscribe<LightFeedbackSignal>(LightFeedback);
            _signalBus.Subscribe<MediumFeedbackSignal>(MediumFeedback);
            _signalBus.Subscribe<HeavyFeedbackSignal>(HeavyFeedback);
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<LightFeedbackSignal>(LightFeedback);
            _signalBus.TryUnsubscribe<MediumFeedbackSignal>(MediumFeedback);
            _signalBus.TryUnsubscribe<HeavyFeedbackSignal>(HeavyFeedback);
        }

        public void LightFeedback() => Vibrate();
        public void MediumFeedback() => Vibrate();
        public void HeavyFeedback() => Vibrate();

        private void Vibrate()
        {
            if (!_isEnabled) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
