using System;
using UnityEngine;
using Zenject;

namespace App.Services.Vibration
{
    /// <summary>
    /// Short vibration patterns on Android. <c>Handheld.Vibrate()</c> cannot do them: it is a single long buzz, while the
    /// game needs ticks of 12 to 34 ms. Other platforms stay silent.
    /// </summary>
    public class VibrationManager : IVibrationManager, IInitializable, IDisposable
    {
        private const string PrefsKey = "settings.vibration";

        private bool _isEnabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        private const int VibrationEffectApiLevel = 26;
        private const int NoRepeat = -1;

        private AndroidJavaObject _vibrator;
        private AndroidJavaClass _effects;
#endif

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

#if UNITY_ANDROID && !UNITY_EDITOR
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") < VibrationEffectApiLevel)
                return;

            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            _effects = new AndroidJavaClass("android.os.VibrationEffect");
#endif
        }

        public void Dispose()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _vibrator?.Dispose();
            _effects?.Dispose();
#endif
        }

        public void Vibrate(int[] pattern)
        {
            if (!_isEnabled || pattern.Length == 0)
                return;

#if UNITY_ANDROID && !UNITY_EDITOR
            if (_vibrator == null)
            {
                // Android 7.1 only. This call is also what makes Unity add the VIBRATE permission to the manifest,
                // so it has to stay even if the minimum version goes up.
                Handheld.Vibrate();
                return;
            }

            using var effect = _effects.CallStatic<AndroidJavaObject>("createWaveform",
                Array.ConvertAll(pattern, static ms => (long)ms), NoRepeat);
            _vibrator.Call("vibrate", effect);
#endif
        }
    }
}
