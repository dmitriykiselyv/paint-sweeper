using System;
using App.Services.Audio.Signals;
using UnityEngine;
using Zenject;

namespace App.Services.Audio
{
    public class AudioManager : IAudioManager, IInitializable, IDisposable
    {
        private const string SoundPrefsKey = "settings.sound";
        private const string MusicPrefsKey = "settings.music";

        private readonly AudioSource _sfxAudioSource;
        private readonly AudioSource _musicAudioSource;
        private readonly SignalBus _signalBus;

        public AudioManager(
            [Inject(Id = AudioSourceId.Sfx)] AudioSource sfxAudioSource,
            [Inject(Id = AudioSourceId.Music)] AudioSource musicAudioSource,
            SignalBus signalBus)
        {
            _sfxAudioSource = sfxAudioSource;
            _musicAudioSource = musicAudioSource;
            _signalBus = signalBus;
        }

        // The AudioSource owns the truth; the pref is how it survives a restart. Keeping a separate
        // bool field as well would give two answers to one question the first time they disagree.
        public bool IsSoundOn
        {
            get => !_sfxAudioSource.mute;
            set
            {
                _sfxAudioSource.mute = !value;
                PlayerPrefs.SetInt(SoundPrefsKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public bool IsMusicOn
        {
            get => !_musicAudioSource.mute;
            set
            {
                _musicAudioSource.mute = !value;
                PlayerPrefs.SetInt(MusicPrefsKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public void Initialize()
        {
            _sfxAudioSource.mute = PlayerPrefs.GetInt(SoundPrefsKey, 1) == 0;
            _musicAudioSource.mute = PlayerPrefs.GetInt(MusicPrefsKey, 1) == 0;

            _signalBus.Subscribe<SoundSignal>(HandleSound);
            _signalBus.Subscribe<MusicSignal>(HandleMusic);
        }

        public void Dispose()
        {
            _signalBus.TryUnsubscribe<SoundSignal>(HandleSound);
            _signalBus.TryUnsubscribe<MusicSignal>(HandleMusic);
        }

        public void PlaySound(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            _sfxAudioSource.PlayOneShot(clip, volume);
        }

        public void PlayMusic(AudioClip clip, bool loop = true, float volume = 1f)
        {
            if (clip == null)
            {
                Debug.LogWarning("[Audio] PlayMusic called with null clip");
                return;
            }

            if (_musicAudioSource.clip == clip && _musicAudioSource.isPlaying) return;

            _musicAudioSource.clip = clip;
            _musicAudioSource.loop = loop;
            _musicAudioSource.volume = volume;
            _musicAudioSource.Play();
        }

        public void StopMusic()
        {
            _musicAudioSource.Stop();
            _musicAudioSource.clip = null;
        }

        private void HandleSound(SoundSignal signal) => PlaySound(signal.Clip, signal.Volume);
        private void HandleMusic(MusicSignal signal) => PlayMusic(signal.Clip, signal.Loop, signal.Volume);
    }
}
