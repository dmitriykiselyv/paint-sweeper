using UnityEngine;

namespace App.Services.Audio
{
    public interface IAudioManager
    {
        /// <summary>Whether sound effects are heard. Persisted - the Settings toggle writes it.</summary>
        bool IsSoundOn { get; set; }

        /// <summary>Whether music is heard. Persisted - the Settings toggle writes it.</summary>
        bool IsMusicOn { get; set; }

        void PlaySound(AudioClip clip, float volume = 1f);
        void PlayMusic(AudioClip clip, bool loop = true, float volume = 1f);
        void StopMusic();
    }
}
