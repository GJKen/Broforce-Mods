using BroMakerLib;
using UnityEngine;

namespace JotabroMod
{
    public sealed class StandVoice : MonoBehaviour
    {
        private Jotabro owner;
        private AudioSource barrageAudio;
        private AudioSource hitAudio;
        private AudioSource spawnAudio;
        private AudioClip hitClip;
        private float nextHitTime;
        private StandBarrageTiming barrageTiming;
        private readonly StandVoiceEnvelope envelope = new StandVoiceEnvelope();
        private bool attacking;
        private bool paused;
        private bool released;

        internal static StandVoice Create(Jotabro character, AudioClip shortClip, string soundPath)
        {
            GameObject root = new GameObject("Jotabro Ora Voice");
            // Native pause may disable the character hierarchy. This audio clock
            // must stay active so it can pause sources and finish release fades.
            root.tag = "Unpausable";
            StandVoice voice = root.AddComponent<StandVoice>();
            voice.owner = character;
            voice.hitClip = shortClip;
            voice.barrageAudio = JotabroAudio.Create(root, false);
            voice.hitAudio = JotabroAudio.Create(root, false);
            voice.spawnAudio = JotabroAudio.Create(root, false);
            voice.barrageAudio.clip = ResourcesController.GetAudioClip(soundPath, "ora-barrage.wav");
            AudioClip clip = voice.barrageAudio.clip;
            if (clip != null)
            {
                float[] samples = new float[clip.samples * clip.channels];
                if (clip.GetData(samples, 0)) voice.barrageTiming = new StandBarrageTiming(samples, clip.channels, clip.frequency);
                else Debug.LogError("Jotabro: could not read ora-barrage.wav samples for punch timing.");
            }
            voice.barrageAudio.loop = true;
            voice.barrageAudio.volume = 0f;
            return voice;
        }

        internal bool SetBarrage(bool active)
        {
            attacking = active && !released;
            if (attacking && !barrageAudio.isPlaying && !paused) barrageAudio.Play();
            // Keep the loop running through its quiet tail; only the punches
            // pause. Otherwise a stopped attack would restart the voice here.
            return attacking && !paused && barrageTiming != null &&
                barrageTiming.CanAttack(barrageAudio.timeSamples, barrageAudio.isPlaying);
        }

        internal void PlayHit()
        {
            float now = Time.unscaledTime;
            if (attacking || released || now < nextHitTime) return;
            hitAudio.volume = 1f;
            hitAudio.PlayOneShot(hitClip);
            nextHitTime = now + 0.1f;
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
                JotabroAudio.SetPaused(barrageAudio, paused);
                JotabroAudio.SetPaused(hitAudio, paused);
                JotabroAudio.SetPaused(spawnAudio, paused);
            }
            if (paused) return;
            if (!alive || !owner.isActiveAndEnabled) attacking = false;
            float seconds = Time.unscaledDeltaTime;
            barrageAudio.volume = envelope.Advance(seconds, attacking);
            if (!attacking && barrageAudio.volume <= 0f) barrageAudio.Stop();
            if (attacking || released || !alive)
            {
                JotabroAudio.FadeOut(hitAudio, seconds);
                JotabroAudio.FadeOut(spawnAudio, seconds);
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
