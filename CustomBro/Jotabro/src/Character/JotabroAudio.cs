using UnityEngine;

namespace JotabroMod
{
    internal static class JotabroAudio
    {
        internal static AudioSource Create(GameObject owner, bool bypassEffects)
        {
            AudioSource source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.bypassEffects = bypassEffects;
            return source;
        }

        internal static void SetPaused(AudioSource source, bool paused)
        {
            if (paused) source.Pause();
            else source.UnPause();
        }

        internal static void FadeOut(AudioSource source, float seconds)
        {
            source.volume = Mathf.MoveTowards(source.volume, 0f, seconds / 0.08f);
            if (source.volume <= 0f) source.Stop();
        }
    }
}
