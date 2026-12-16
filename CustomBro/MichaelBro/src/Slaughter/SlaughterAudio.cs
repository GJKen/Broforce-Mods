using System.IO;
using BroMakerLib;
using UnityEngine;

namespace MichaelBroMod
{
    internal sealed class SlaughterAudio : MonoBehaviour
    {
        private const float FadeSeconds = 0.08f;
        private MichaelBro owner;
        private SlaughterState state;
        private AudioSource spawn, intro, middle, outro;
        private bool active, ending, paused;
        private float loopDelay, lastElapsed;

        internal static SlaughterAudio Create(MichaelBro character, SlaughterState clock, string path)
        {
            var root = new GameObject("MichaelBro Audio");
            // Native pause can disable the hero; this object must still pause its sources.
            root.tag = "Unpausable";
            var audio = root.AddComponent<SlaughterAudio>();
            audio.owner = character;
            audio.state = clock;
            string sounds = Path.Combine(path, "sounds");
            audio.spawn = audio.Source(sounds, "spawn.wav", false);
            audio.intro = audio.Source(sounds, "slaughter-intro.wav", false);
            audio.middle = audio.Source(sounds, "slaughter-loop.wav", true);
            audio.outro = audio.Source(sounds, "slaughter-outro.wav", false);
            if (character.health > 0) { audio.spawn.volume = 0.75f; audio.spawn.Play(); }
            if (clock.Active) audio.Begin();
            return audio;
        }

        private AudioSource Source(string path, string file, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = 0f;
            source.loop = loop;
            source.clip = ResourcesController.GetAudioClip(path, file);
            return source;
        }

        internal void Begin()
        {
            StopSkill();
            active = true;
            lastElapsed = state.Elapsed;
            if (state.Elapsed < intro.clip.length)
            {
                intro.time = state.Elapsed;
                intro.volume = 0.75f;
                intro.Play();
            }
        }

        internal void Reward()
        {
            // A late reward inserts more loop time, then resumes the unplayed ending.
            if (ending || loopDelay > 0f) loopDelay += SlaughterState.KillBonus;
        }

        private void Update()
        {
            if (owner == null) { Destroy(gameObject); return; }
            bool shouldPause = PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f;
            if (shouldPause != paused)
            {
                paused = shouldPause;
                SetPaused(spawn); SetPaused(intro); SetPaused(middle); SetPaused(outro);
            }
            if (paused) return;
            if (owner.health <= 0 || !owner.isActiveAndEnabled) { Cancel(); return; }
            if (!state.Active) { if (active) StopSkill(); return; }
            if (!active) Begin();
            float seconds = Mathf.Max(0f, state.Elapsed - lastElapsed);
            lastElapsed = state.Elapsed;
            loopDelay = Mathf.Max(0f, loopDelay - seconds);
            bool nextEnding = loopDelay <= 0f && state.Remaining <= outro.clip.length;
            bool looping = state.Elapsed >= intro.clip.length - FadeSeconds && !nextEnding;
            if (looping && !middle.isPlaying) middle.Play();
            if (nextEnding && !ending)
            {
                outro.time = Mathf.Max(0f, outro.clip.length - state.Remaining);
                outro.Play();
            }
            ending = nextEnding;
            float fade = Time.unscaledDeltaTime / FadeSeconds;
            Fade(spawn, 0f, fade);
            Fade(intro, state.Elapsed < intro.clip.length - FadeSeconds ? 0.75f : 0f, fade);
            Fade(middle, looping ? 0.75f : 0f, fade);
            Fade(outro, ending ? 0.75f : 0f, fade);
        }

        private static void Fade(AudioSource source, float target, float step)
        {
            source.volume = Mathf.MoveTowards(source.volume, target, step);
            // Keep the silent loop's phase across a late reward and the following crossfade.
            if (!source.loop && target == 0f && source.volume <= 0f) source.Stop();
        }

        private void SetPaused(AudioSource source)
        { if (paused) source.Pause(); else source.UnPause(); }

        private void StopSkill()
        {
            intro.Stop(); middle.Stop(); outro.Stop();
            intro.volume = middle.volume = outro.volume = 0f;
            active = ending = false;
            loopDelay = 0f;
        }

        internal void Cancel() { StopSkill(); spawn.Stop(); }
        internal void Release() { Cancel(); Destroy(gameObject); }
    }
}
