using UnityEngine;

namespace JotabroMod
{
    public sealed class StandDeathFade : MonoBehaviour
    {
        internal StarPlatinumVisual Visual;
        internal StandVisibilityState Presence;

        private void Update()
        {
            if (PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f) return;
            Presence.AdvanceTransition(Time.deltaTime);
            if (!Presence.Visible) { Destroy(gameObject); return; }
            Visual.SetCell(Presence.AnimationCell);
        }

        private void OnDestroy() { Visual.ReleaseAssets(); }
    }
}
