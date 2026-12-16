using System.Collections.Generic;
using Networking;
using UnityEngine;

namespace MichaelBroMod
{
    public sealed partial class MichaelBro
    {
        internal const float SlaughterDuration = SlaughterState.Duration;
        private readonly SlaughterState slaughter = new SlaughterState();
        private SlaughterVisual slaughterVisual;
        private SlaughterAudio slaughterAudio;
        private readonly Dictionary<NID, SlaughterMark> slaughterMarks = new Dictionary<NID, SlaughterMark>();
        private readonly HashSet<NID> slaughterTargets = new HashSet<NID>();
        private readonly HashSet<NID> reportedSlaughterKills = new HashSet<NID>();
        private readonly List<NID> deadMarks = new List<NID>();
        private int slaughterCast;
        private bool specialCommitted;
        private float slaughterPanicDelay;
        internal bool Empowered { get { return slaughter.Active; } }

        protected override float GetSpeed
        { get { return base.GetSpeed * slaughter.MovementMultiplier; } }

        protected override void PressSpecial()
        {
            if (Empowered || health <= 0 || IsIncapacitated()) return;
            if (SpecialAmmo <= 0) { HeroController.FlashSpecialAmmo(playerNum); return; }
            swing.Cancel();
            gunFrame = 0;
            specialCommitted = false;
            base.PressSpecial();
        }

        protected override void UseSpecial()
        {
            if (specialCommitted || !IsMine || SpecialAmmo <= 0 || Empowered) return;
            specialCommitted = true;
            SpecialAmmo--;
            HeroController.SetSpecialAmmo(playerNum, SpecialAmmo);
            TriggerBroSpecialEvent();
            global::Networking.Networking.RPC<int, NID[]>(PID.TargetAll,
                new RpcSignature<int, NID[]>(StartSlaughterRPC), slaughterCast + 1, GetSlaughterEnemies(), false);
        }

        private NID[] GetSlaughterEnemies()
        {
            List<NID> targets = new List<NID>();
            foreach (Unit unit in Map.units)
                if (unit != null && CanMarkSlaughterTarget(unit) && GetSlaughterTarget(unit) == unit && unit != this &&
                    !(unit is Villager) && unit.playerNum < 0 &&
                    unit.health > 0 && !unit.destroyed && unit.gameObject.activeInHierarchy && unit.Nid != NID.NoID &&
                    GameModeController.DoesPlayerNumDamage(playerNum, unit.playerNum) &&
                    SortOfFollow.IsItSortOfVisible(unit.X, unit.Y + unit.height * 0.5f, 0f, 0f))
                    targets.Add(unit.Nid);
            return targets.ToArray();
        }

        private static Unit GetSlaughterTarget(Unit unit)
        {
            Transform parent = unit.transform.parent;
            while (parent != null)
            {
                Unit target = parent.GetComponent<Unit>();
                if (target != null) return target;
                parent = parent.parent;
            }
            return unit;
        }

        private static bool CanMarkSlaughterTarget(Unit unit)
        {
            // Vehicle and mech weapons are registered as Units, but belong to their host enemy.
            return !(unit is TankWeapon) && !(unit is MechWeapon) &&
                !(unit is AlienWormFacehuggerLauncher);
        }

        [AllowedRPC]
        public void StartSlaughterRPC(int cast, NID[] targets)
        {
            if (cast <= slaughterCast || targets == null || health <= 0 || !slaughter.Begin()) return;
            slaughterCast = cast;
            slaughterPanicDelay = 0.5f;
            PanicSlaughterEnemiesRPC(cast, targets);
            if (slaughterVisual != null) slaughterVisual.Begin();
            if (slaughterAudio != null) slaughterAudio.Begin();
            slaughterTargets.Clear();
            reportedSlaughterKills.Clear();
            foreach (KeyValuePair<NID, SlaughterMark> entry in slaughterMarks)
                if (entry.Value.Target != null && entry.Value.Target.health > 0) slaughterTargets.Add(entry.Key);
            HashSet<NID> selected = new HashSet<NID>(targets);
            // The caster's screen snapshot is shared, rather than reselected by remote cameras.
            foreach (Unit unit in Map.units)
                if (unit != null && CanMarkSlaughterTarget(unit) && GetSlaughterTarget(unit) == unit && unit.health > 0 &&
                    !unit.destroyed && selected.Contains(unit.Nid))
                {
                    if (!slaughterMarks.ContainsKey(unit.Nid))
                        slaughterMarks.Add(unit.Nid, new SlaughterMark(this, artwork[0], unit));
                }
            foreach (NID id in selected) slaughterTargets.Add(id);
        }

        [AllowedRPC]
        public void PanicSlaughterEnemiesRPC(int cast, NID[] targets)
        {
            if (cast != slaughterCast || !Empowered || health <= 0 || targets == null) return;
            HashSet<NID> selected = new HashSet<NID>(targets);
            foreach (Unit unit in Map.units)
                if (unit != null && unit.health > 0 && !unit.destroyed && !unit.invulnerable &&
                    unit.gameObject.activeInHierarchy && selected.Contains(unit.Nid))
                    unit.Panic(unit.X < X ? -1 : 1, 2f, false);
        }

        public override void ReceiveHeroKillReport(KillData kill)
        {
            base.ReceiveHeroKillReport(kill);
            ReportMarkedKill(kill.killedUnit);
        }

        public override void YouKilledMe(Unit unit)
        {
            base.YouKilledMe(unit);
            ReportMarkedKill(unit);
        }

        private void ReportMarkedKill(Unit unit)
        {
            if (!Empowered || health <= 0 || unit == null ||
                !slaughterTargets.Contains(unit.Nid) || !reportedSlaughterKills.Add(unit.Nid)) return;
            global::Networking.Networking.RPC<NID, int>(PID.TargetAll,
                new RpcSignature<NID, int>(RewardSlaughterKillRPC), unit.Nid, slaughterCast, false);
        }

        [AllowedRPC]
        public void RewardSlaughterKillRPC(NID target, int cast)
        {
            SlaughterMark mark;
            if (cast != slaughterCast || health <= 0 || !Empowered || !slaughterTargets.Remove(target)) return;
            // The credit set survives visual cleanup, including a death RPC arriving first.
            if (slaughterMarks.TryGetValue(target, out mark))
            {
                slaughterMarks.Remove(target);
                mark.Destroy();
            }
            if (slaughter.RewardKill())
            {
                if (slaughterVisual != null) slaughterVisual.Reward();
                if (slaughterAudio != null) slaughterAudio.Reward();
            }
        }

        private void StepSlaughter()
        {
            // Refresh from the caster's current view, independently of the original marks.
            if (Empowered && health > 0 && IsMine && t > 0f)
            {
                slaughterPanicDelay -= t;
                if (slaughterPanicDelay <= 0f)
                {
                    slaughterPanicDelay = 0.5f;
                    NID[] targets = GetSlaughterEnemies();
                    if (targets.Length > 0)
                        global::Networking.Networking.RPC<int, NID[]>(PID.TargetAll,
                            new RpcSignature<int, NID[]>(PanicSlaughterEnemiesRPC), slaughterCast, targets, false);
                }
            }
            deadMarks.Clear();
            foreach (KeyValuePair<NID, SlaughterMark> entry in slaughterMarks)
                if (!entry.Value.Step(t)) deadMarks.Add(entry.Key);
            foreach (NID id in deadMarks)
            {
                slaughterMarks[id].Destroy();
                slaughterMarks.Remove(id);
            }
            // Living marks survive expiry; the owner's outline follows the skill in LateUpdate.
        }

        private void CancelSlaughter()
        {
            slaughter.Cancel();
            slaughterPanicDelay = 0f;
            foreach (SlaughterMark mark in slaughterMarks.Values) mark.Destroy();
            slaughterMarks.Clear();
            slaughterTargets.Clear();
            reportedSlaughterKills.Clear();
            if (slaughterVisual != null) slaughterVisual.Hide();
            if (slaughterAudio != null) slaughterAudio.Cancel();
        }

        protected override void ReleaseSpecial() { }
    }
}
