using UnityEngine;

namespace MichaelBroMod
{
    internal sealed class SlaughterVisual
    {
        private readonly SlaughterOutline outline;
        private const float RewardDuration = 0.45f;
        private float rewardTime = RewardDuration;
        private float rewardFrom;
        private float opacity;

        internal SlaughterVisual(Renderer body, Renderer arms, byte[] bodyMask, byte[] armsMask)
        {
            outline = new SlaughterOutline(body, arms, bodyMask, armsMask);
        }

        internal void Begin() { Hide(); }

        internal void Reward()
        {
            rewardFrom = opacity;
            rewardTime = 0f;
        }

        internal void Step(float seconds, SlaughterState state, bool alive)
        {
            if (!alive || !state.Active) { Hide(); return; }
            rewardTime = Mathf.Min(RewardDuration, rewardTime + Mathf.Max(0f, seconds));
            float phase = rewardTime / RewardDuration;
            float reward = Mathf.Lerp(rewardFrom, 1f, Mathf.SmoothStep(0f, 1f, phase / 0.2f)) *
                (1f - Mathf.SmoothStep(0f, 1f, (phase - 0.2f) / 0.8f));
            float warning = 0f;
            if (state.Remaining <= 3f)
            {
                float elapsed = 3f - state.Remaining;
                float flash = elapsed % 1f;
                warning = Mathf.SmoothStep(0f, 1f, flash / 0.22f) *
                    (1f - Mathf.SmoothStep(0f, 1f, (flash - 0.45f) / 0.33f));
            }
            // Casting, short kill feedback and the expiry warning have separate clocks.
            float cast = state.Elapsed < 0.9f ? Mathf.Sin(state.Elapsed / 0.9f * Mathf.PI) : 0f;
            opacity = Mathf.Max(cast, Mathf.Max(reward, warning));
            outline.Step(opacity * 0.9f, opacity);
        }

        internal void Hide()
        {
            rewardTime = RewardDuration;
            rewardFrom = opacity = 0f;
            outline.Step(0f, 0f);
        }

        internal void Destroy() { outline.Destroy(); }
    }
}
