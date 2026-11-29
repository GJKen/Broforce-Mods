using BroMakerLib;
using UnityEngine;

namespace JotaroMod
{
    public sealed class StandVoice : MonoBehaviour
    {
        private Jotaro owner;
        private AudioSource barrageAudio;
        private AudioSource hitAudio;
        private AudioSource spawnAudio;
        private AudioClip hitClip;
        private readonly StandVoiceEnvelope envelope = new StandVoiceEnvelope();
        private bool attacking;
        private bool paused;
        private bool released;

        internal static StandVoice Create(Jotaro character, AudioClip shortClip, string soundPath)
        {
            GameObject root = new GameObject("Jotaro Ora Voice");
            // Native pause may disable the character hierarchy. This audio clock
            // must stay active so it can pause sources and finish release fades.
            root.tag = "Unpausable";
            StandVoice voice = root.AddComponent<StandVoice>();
            voice.owner = character;
            voice.hitClip = shortClip;
            voice.barrageAudio = root.AddComponent<AudioSource>();
            voice.hitAudio = root.AddComponent<AudioSource>();
            voice.spawnAudio = root.AddComponent<AudioSource>();
            foreach (AudioSource source in new AudioSource[] { voice.barrageAudio, voice.hitAudio, voice.spawnAudio })
            {
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
            }
            voice.barrageAudio.clip = ResourcesController.GetAudioClip(soundPath, "ora-barrage.wav");
            voice.barrageAudio.loop = true;
            voice.barrageAudio.volume = 0f;
            return voice;
        }

        internal void SetBarrage(bool active)
        {
            attacking = active && !released;
            if (attacking && !barrageAudio.isPlaying && !paused) barrageAudio.Play();
        }

        internal void PlayHit()
        {
            if (attacking || released) return;
            hitAudio.volume = 1f;
            hitAudio.PlayOneShot(hitClip);
        }

        internal void PlaySpawn(AudioClip clip)
        {
            spawnAudio.clip = clip;
            spawnAudio.Play();
        }

        private void Update()
        {
            bool alive = owner != null && owner.health > 0;
            bool shouldPause = !released && alive &&
                (PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f ||
                !TimeStopController.CanMove(owner));
            if (shouldPause != paused)
            {
                paused = shouldPause;
                if (paused) { barrageAudio.Pause(); hitAudio.Pause(); spawnAudio.Pause(); }
                else { barrageAudio.UnPause(); hitAudio.UnPause(); spawnAudio.UnPause(); }
            }
            if (paused) return;
            if (!alive || !owner.isActiveAndEnabled) attacking = false;
            float seconds = Time.unscaledDeltaTime;
            barrageAudio.volume = envelope.Advance(seconds, attacking);
            if (!attacking && barrageAudio.volume <= 0f) barrageAudio.Stop();
            if (attacking || released || !alive)
            {
                hitAudio.volume = Mathf.MoveTowards(hitAudio.volume, 0f, seconds / 0.08f);
                if (hitAudio.volume <= 0f) hitAudio.Stop();
                spawnAudio.volume = Mathf.MoveTowards(spawnAudio.volume, 0f, seconds / 0.08f);
                if (spawnAudio.volume <= 0f) spawnAudio.Stop();
            }
            if (released && barrageAudio.volume <= 0f && !hitAudio.isPlaying && !spawnAudio.isPlaying)
                Destroy(gameObject);
        }

        internal void Release()
        {
            released = true;
            attacking = false;
        }
    }
}
