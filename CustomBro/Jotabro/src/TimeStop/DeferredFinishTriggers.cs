using System.Collections.Generic;

namespace JotabroMod
{
    // TriggerManager remains frozen. Remember only native area conditions whose
    // actions finish/switch the level, then queue them after the world unlocks.
    internal sealed class DeferredFinishTriggers
    {
        private TriggerManager manager;
        private readonly Dictionary<Trigger, HashSet<TestVanDammeAnim>> pending =
            new Dictionary<Trigger, HashSet<TestVanDammeAnim>>();

        internal void Record(TimeStopState state)
        {
            if (manager != TriggerManager.Instance)
            {
                Clear();
                manager = TriggerManager.Instance;
            }
            if (manager == null || Map.isEditing) return;
            foreach (Trigger trigger in TriggerManager.Triggers.Values)
            {
                if (!IsFinishArea(trigger)) continue;
                foreach (Player player in HeroController.players)
                {
                    if (player == null || player.character == null || !player.IsAlive()) continue;
                    TestVanDammeAnim hero = player.character;
                    if (hero.health <= 0 || !state.CanMove(hero.GetInstanceID())) continue;
                    // Match Trigger.SingleConditionEvaluation, including streamed
                    // map offsets. Sample every LateUpdate, not the 0.25s scan.
                    if (hero.collumn < trigger.bottomLeft.collumn - Map.lastXLoadOffset ||
                        hero.collumn > trigger.upperRight.collumn - Map.lastXLoadOffset ||
                        hero.row < trigger.bottomLeft.row - Map.lastYLoadOffset ||
                        hero.row > trigger.upperRight.row - Map.lastYLoadOffset) continue;
                    HashSet<TestVanDammeAnim> actors;
                    if (!pending.TryGetValue(trigger, out actors))
                    {
                        actors = new HashSet<TestVanDammeAnim>();
                        pending.Add(trigger, actors);
                    }
                    actors.Add(hero);
                }
            }
        }

        private static bool IsFinishArea(Trigger trigger)
        {
            if (!trigger.enabled || trigger.hasBeenTriggered || trigger.type != TriggerType.Area) return false;
            foreach (TriggerAction action in trigger.actions)
            {
                LevelEventActionInfo info = action.Info as LevelEventActionInfo;
                if (info != null && (info.levelActionType == LevelEventActionType.LevelEndSuccess ||
                    info.levelActionType == LevelEventActionType.LevelEndSuccessSilent ||
                    info.levelActionType == LevelEventActionType.GoToLevelSilent ||
                    info.levelActionType == LevelEventActionType.SilentlyFinishWorldMapCampaign)) return true;
            }
            return false;
        }

        internal void Replay()
        {
            List<Trigger> ready = new List<Trigger>();
            TriggerManager recordedManager = manager;
            if (recordedManager != null && recordedManager == TriggerManager.Instance)
                foreach (KeyValuePair<Trigger, HashSet<TestVanDammeAnim>> entry in pending)
                {
                    if (!IsFinishArea(entry.Key) || !TriggerManager.Triggers.ContainsValue(entry.Key)) continue;
                    foreach (Player player in HeroController.players)
                        if (player != null && player.character != null && player.IsAlive() &&
                            player.character.health > 0 && entry.Value.Contains(player.character))
                        {
                            ready.Add(entry.Key);
                            break;
                        }
                }
            Clear();
            foreach (Trigger trigger in ready)
            {
                if (recordedManager != TriggerManager.Instance) break;
                // Use the same RPC and native once-only/action queue as Update.
                // Do not force a victory or run other frozen trigger actions.
                if (IsFinishArea(trigger)) recordedManager.ExecuteTrigger_Networked(trigger);
            }
        }

        internal void Clear()
        {
            pending.Clear();
            manager = null;
        }
    }
}
