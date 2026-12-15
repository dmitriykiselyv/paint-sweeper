namespace App.Services.Audio
{
    /// <summary>
    /// Zenject binding ids for the two scene AudioSources. Constants rather than literals because
    /// the id is typed twice - once where the source is bound, once where it is injected - and a
    /// typo in either produces a resolve failure at runtime, far from the line that caused it.
    /// </summary>
    public static class AudioSourceId
    {
        public const string Sfx = "SFX";
        public const string Music = "Music";
    }
}
