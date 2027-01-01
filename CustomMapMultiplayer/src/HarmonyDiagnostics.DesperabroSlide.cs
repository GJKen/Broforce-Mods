using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Networking;
using UnityEngine;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private sealed class DesperabroSlideState
        {
            internal int Rolling, Revision, DeflectRevision, PresentedRolling;
            internal float Counter, Rate, ReceivedAt, SendAt, DeflectAt;
        }

        private static readonly FieldInfo DesperabroRolling = AccessTools.Field(typeof(TestVanDammeAnim), "rollingFrames");
        private static readonly FieldInfo DesperabroFrameRate = AccessTools.Field(typeof(TestVanDammeAnim), "frameRate");
        private static readonly FieldInfo DeflectEffectScale = AccessTools.Field(typeof(EffectsController), "meleeStrikeYScale");
        private static readonly MethodInfo DesperabroAnimateRoll = AccessTools.Method(typeof(Desperabro), "AnimateRolling", null, null);
        private static readonly MethodInfo DesperabroHideGun = AccessTools.Method(typeof(TestVanDammeAnim), "DeactivateGun", null, null);
        private static readonly Dictionary<NID, DesperabroSlideState> DesperabroSlides = new Dictionary<NID, DesperabroSlideState>(new WorldIdComparer());
        private static readonly Dictionary<int, int> DesperabroEffectReceived = new Dictionary<int, int>();
        private static readonly Dictionary<long, float> DesperabroPredictedEffects = new Dictionary<long, float>();

        private static void PatchDesperabroSlide()
        {
            PatchWorldMethod(AccessTools.Method(typeof(Desperabro), "Update", null, null), null, "DesperabroSlideUpdatePostfix");
            foreach (var name in new[] { "AnimateRunning", "AnimateJumping", "AnimateActualIdleFrames" })
                PatchWorldMethod(AccessTools.DeclaredMethod(name == "AnimateActualIdleFrames" ? typeof(Desperabro) :
                    typeof(TestVanDammeAnim), name, null, null), "DesperabroSlideAnimationPrefix", null);
            PatchWorldMethod(AccessTools.Method(typeof(Map), "DeflectProjectiles", null, null), "DesperabroDeflectPrefix", null);
        }

        private static bool IsDesperabroSlideHero(Desperabro hero)
        {
            return hero != null && hero.GetType() == typeof(Desperabro) &&
                hero.mariachiBroType == Desperabro.MariachiBroType.Desperabro && hero.Nid != NID.NoID;
        }

        private static DesperabroSlideState GetDesperabroSlide(Desperabro hero)
        {
            DesperabroSlideState state;
            if (!DesperabroSlides.TryGetValue(hero.Nid, out state))
                DesperabroSlides.Add(hero.Nid, state = new DesperabroSlideState());
            return state;
        }

        private static void DesperabroSlideUpdatePostfix(Desperabro __instance)
        {
            if (!IsMariachiSession() || !IsDesperabroSlideHero(__instance)) return;
            if (!__instance.IsMine)
            {
                DesperabroSlideState replica;
                if (DesperabroSlides.TryGetValue(__instance.Nid, out replica))
                    DesperabroRolling.SetValue(__instance, __instance.health > 0 ? ProjectDesperabroRolling(replica, Time.time) : 0);
                return;
            }
            var state = GetDesperabroSlide(__instance);
            var rolling = __instance.health > 0 ? (int)DesperabroRolling.GetValue(__instance) : 0;
            // Reliable starts/interrupts plus a small active-phase correction also
            // recover native jump, firing and landing writes without replaying input.
            if ((rolling > 0) != (state.Rolling > 0) || rolling > state.Rolling ||
                rolling > 0 && Time.time >= state.SendAt)
                SendDesperabroSlide(__instance, state, rolling, PID.TargetOthers);
            state.Rolling = rolling;
        }

        private static void SendDesperabroSlide(Desperabro hero, DesperabroSlideState state, int rolling, PID target)
        {
            state.SendAt = Time.time + .1f;
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                WriteWorldId(writer, hero.Nid); writer.Write(++_worldSequence); writer.Write((byte)rolling);
                writer.Write(hero.counter); writer.Write((float)DesperabroFrameRate.GetValue(hero));
            }
            global::Networking.Networking.RPC<long, byte[]>(target,
                new RpcSignature<long, byte[]>(ReceiveDesperabroSlideRPC), _worldEpoch, stream.ToArray(), false);
            _worldHitMessagesPending = true;
        }

        private static void SendDesperabroSlideBaseline(PID target)
        {
            foreach (var player in HeroController.players)
            {
                var hero = player == null ? null : player.character as Desperabro;
                if (IsDesperabroSlideHero(hero) && hero.IsMine)
                    SendDesperabroSlide(hero, GetDesperabroSlide(hero), hero.health > 0 ? (int)DesperabroRolling.GetValue(hero) : 0, target);
            }
        }

        [AllowedRPC]
        private static void ReceiveDesperabroSlideRPC(long epoch, byte[] bytes)
        {
            if (!AcceptWorldRpc(epoch)) return;
            using (var reader = new BinaryReader(new MemoryStream(bytes)))
            {
                var id = ReadWorldId(reader); var revision = reader.ReadInt32(); var rolling = reader.ReadByte();
                var counter = reader.ReadSingle(); var rate = reader.ReadSingle();
                var hero = Registry.GetObject(id) as Desperabro;
                if (!IsWorldRpcObject(id, id.OwnerID.AsInt) || !IsDesperabroSlideHero(hero) || hero.IsMine ||
                    !IsWorldRpcOwner(hero.Owner.AsInt) || rolling > 13 || float.IsNaN(counter) || float.IsInfinity(counter) ||
                    float.IsNaN(rate) || rate <= 0f || rate > 1f) return;
                var state = GetDesperabroSlide(hero);
                if (revision <= state.Revision) return;
                state.Revision = revision; state.Rolling = hero.health > 0 ? rolling : 0;
                state.Counter = counter; state.Rate = rate; state.ReceivedAt = Time.time;
                DesperabroRolling.SetValue(hero, state.Rolling);
            }
        }

        private static int ProjectDesperabroRolling(DesperabroSlideState state, float now)
        {
            var rolling = state.Rolling;
            var counter = state.Counter + Mathf.Max(0f, now - state.ReceivedAt);
            var rate = state.Rate;
            while (rolling > 0 && counter > rate)
            {
                counter -= rate;
                rolling--;
                rate = rolling >= 3 && rolling <= 11 ? .08f : .025f;
            }
            return rolling;
        }

        private static bool DesperabroSlideAnimationPrefix(TestVanDammeAnim __instance)
        {
            var hero = __instance as Desperabro;
            DesperabroSlideState state;
            if (!IsMariachiSession() || !IsDesperabroSlideHero(hero) || hero.IsMine || hero.health <= 0 ||
                !DesperabroSlides.TryGetValue(hero.Nid, out state)) return true;
            var rolling = ProjectDesperabroRolling(state, Time.time);
            DesperabroRolling.SetValue(hero, rolling);
            if (rolling <= 0) { state.PresentedRolling = 0; return true; }
            // Only the native roll presentation runs. Do not invoke StartDashing,
            // change actionState, add speed, or let replica landing decide a roll.
            if (state.PresentedRolling != rolling) DesperabroAnimateRoll.Invoke(hero, null);
            else DesperabroHideGun.Invoke(hero, null);
            state.PresentedRolling = rolling;
            return false;
        }

        private static bool DesperabroDeflectPrefix(UnityEngine.MonoBehaviour __0, int __1, float __2,
            float __3, float __4, float __5, bool __6, ref bool __result)
        {
            var hero = __0 as Desperabro;
            if (!IsMariachiSession() || !IsDesperabroSlideHero(hero)) return true;
            __result = false;
            if (!hero.IsMine || hero.health <= 0) return false;
            var locallyReversed = ApplyDesperabroDeflection(hero, __2, __3, __4, __5, __6, PID.MyID.AsInt, 0);
            var state = GetDesperabroSlide(hero);
            if (Time.time >= state.DeflectAt)
            {
                state.DeflectAt = Time.time + .025f;
                var requestSequence = ++_worldSequence;
                if (!Connect.IsHost && !locallyReversed &&
                    HasDesperabroDeflectPrediction(hero.playerNum, __2, __3, __4, __5))
                {
                    // Predict presentation only. The request still goes to the
                    // projectile owner, and the correlated effect RPC suppresses
                    // this local copy when authority confirms the reversal.
                    RememberDesperabroPredictedEffect(PID.MyID.AsInt, requestSequence);
                    EffectsController.CreateMeleeStrikeLargeEffect(__3, __4, 0f, 0f);
                }
                var stream = new MemoryStream();
                using (var writer = new BinaryWriter(stream))
                {
                    WriteWorldId(writer, hero.Nid); writer.Write(requestSequence);
                    writer.Write(__3); writer.Write(__4); writer.Write(__5);
                }
                global::Networking.Networking.UnreliableRPC<long, byte[]>(PID.TargetOthers, true, false,
                    new RpcSignature<long, byte[]>(ReceiveDesperabroDeflectionRPC), _worldEpoch, stream.ToArray());
                // Flush the request with the same-frame world messages instead of
                // waiting for RPCBatcher's normal 50 ms timer.
                _worldHitMessagesPending = true;
            }
            // Replicas never mutate projectile gameplay. A non-owner client may
            // predict only the visual; the owner remains authoritative.
            return false;
        }

        [AllowedRPC]
        private static void ReceiveDesperabroDeflectionRPC(long epoch, byte[] bytes)
        {
            if (!AcceptWorldRpc(epoch)) return;
            using (var reader = new BinaryReader(new MemoryStream(bytes)))
            {
                var id = ReadWorldId(reader); var sequence = reader.ReadInt32();
                var x = reader.ReadSingle(); var y = reader.ReadSingle(); var vx = reader.ReadSingle();
                var hero = Registry.GetObject(id) as Desperabro;
                if (!IsWorldRpcObject(id, id.OwnerID.AsInt) || !IsDesperabroSlideHero(hero) || hero.IsMine ||
                    !IsWorldRpcOwner(hero.Owner.AsInt) || hero.health <= 0 ||
                    float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y) || Mathf.Abs(vx) != 200f) return;
                // messageInfo.TimeStamp is the sender's local realtime. Compare it
                // with the sender time already synchronized by PingController;
                // Connect.Timef is this process's uptime and cannot be compared
                // directly across the two game processes.
                var sender = RPCController.CurrentRPC.messageInfo.Sender;
                var senderTime = PingController.GetLocalTime(sender);
                if (senderTime > 0f && senderTime - (float)RPCController.CurrentRPC.messageInfo.TimeStamp > .25f) return;
                var state = GetDesperabroSlide(hero);
                if (sequence <= state.DeflectRevision) return;
                state.DeflectRevision = sequence;
                ApplyDesperabroDeflection(hero, 8f, x, y, vx, true,
                    RPCController.CurrentRPC.messageInfo.Sender.AsInt, sequence);
            }
        }

        private static bool ApplyDesperabroDeflection(Desperabro hero, float range, float x, float y, float vx,
            bool achievement, int requester, int requestSequence)
        {
            var candidates = new List<Projectile>();
            // Replica CheckSpawnPoint and factory registration do not guarantee
            // Map.projectiles contains every authoritative world projectile.
            foreach (var entry in WorldCandidates)
            {
                var projectile = entry.Object as Projectile;
                if (CanDesperabroDeflect(projectile, hero.playerNum, range, x, y)) candidates.Add(projectile);
            }
            if (Map.projectiles != null)
                foreach (var projectile in Map.projectiles)
                    if (CanDesperabroDeflect(projectile, hero.playerNum, range, x, y) && !candidates.Contains(projectile))
                        candidates.Add(projectile);
            var reversed = false;
            foreach (var projectile in candidates)
            {
                // Preserve native faction-only contacts as well as reversals.
                projectile.playerNum = hero.playerNum; projectile.firedBy = hero;
                if (Mathf.Sign(vx) != Mathf.Sign(projectile.xI) || vx == 0f)
                {
                    projectile.xI *= -1f;
                    projectile.yI += Mathf.Abs(projectile.xI) * (UnityEngine.Random.value * .4f - .2f);
                    projectile.SetDamage(5); projectile.life += .5f;
                    projectile.giveDeflectAchievementOnMookKill = achievement;
                    reversed = true;
                    if (projectile.isDamageable) projectile.Damage(500, DamageType.Bullet, vx, 0f, .1f, hero.playerNum);
                }
                if (projectile != null && projectile.Nid != NID.NoID)
                {
                    var entry = RegisterWorldObject(projectile);
                    entry.ProjectileRedirected = true;
                    entry.ProjectileCapturedAt = Time.unscaledTime;
                    entry.ProjectileCapturedPosition = new Vector2(projectile.X, projectile.Y);
                    entry.ProjectileRate = new Vector2(projectile.xI, projectile.yI) *
                        (Time.timeScale * (projectile.doubleSpeed ? 2f : 1f));
                    var snapshot = CaptureWorldState(entry);
                    snapshot.Revision = ++_worldSequence; entry.Last = snapshot;
                    SendWorldStates(new[] { snapshot }, PID.TargetOthers, true);
                    _worldHitMessagesPending = true;
                }
            }
            if (reversed) SendDesperabroDeflectEffect(x, y, requester, requestSequence);
            return reversed;
        }

        private static bool CanDesperabroDeflect(Projectile projectile, int player, float range, float x, float y)
        {
            return projectile != null && projectile.IsMine && !projectile.destroyed && projectile.gameObject.activeInHierarchy &&
                GameModeController.DoesPlayerNumDamage(projectile.playerNum, player) &&
                Mathf.Abs(projectile.X - x) - range < 10f && Mathf.Abs(projectile.Y - y) - range < 6f;
        }

        private static bool HasDesperabroDeflectPrediction(int player, float range, float x, float y, float vx)
        {
            foreach (var entry in WorldCandidates)
                if (CanDesperabroDeflectPrediction(entry.Object as Projectile, player, range, x, y, vx)) return true;
            if (Map.projectiles != null)
                foreach (var projectile in Map.projectiles)
                    if (CanDesperabroDeflectPrediction(projectile, player, range, x, y, vx)) return true;
            return false;
        }

        private static bool CanDesperabroDeflectPrediction(Projectile projectile, int player, float range, float x, float y, float vx)
        {
            return projectile != null && !projectile.IsMine && !projectile.destroyed && projectile.gameObject.activeInHierarchy &&
                GameModeController.DoesPlayerNumDamage(projectile.playerNum, player) &&
                Mathf.Abs(projectile.X - x) - range < 10f && Mathf.Abs(projectile.Y - y) - range < 6f &&
                (Mathf.Sign(vx) != Mathf.Sign(projectile.xI) || vx == 0f);
        }

        private static long DesperabroPredictionKey(int requester, int requestSequence)
        {
            return ((long)requester << 32) ^ (uint)requestSequence;
        }

        private static void RememberDesperabroPredictedEffect(int requester, int requestSequence)
        {
            var now = Time.time;
            List<long> expired = null;
            foreach (var pair in DesperabroPredictedEffects)
                if (now - pair.Value > 1f)
                {
                    if (expired == null) expired = new List<long>();
                    expired.Add(pair.Key);
                }
            if (expired != null)
                foreach (var key in expired) DesperabroPredictedEffects.Remove(key);
            DesperabroPredictedEffects[DesperabroPredictionKey(requester, requestSequence)] = now;
        }

        private static bool ConsumeDesperabroPredictedEffect(int requester, int requestSequence)
        {
            if (requestSequence <= 0) return false;
            var key = DesperabroPredictionKey(requester, requestSequence);
            if (!DesperabroPredictedEffects.ContainsKey(key)) return false;
            DesperabroPredictedEffects.Remove(key);
            return true;
        }

        private static void CaptureWorldProjectileRedirect(Projectile projectile, WorldEntry entry, WorldSnapshot state)
        {
            state.ProjectileRedirected = entry.ProjectileRedirected;
            if (!state.ProjectileRedirected) return;
            state.Player = projectile.playerNum;
            state.ProjectileFiredBy = Registry.GetNID(projectile.firedBy);
            state.ProjectileDamage = projectile.damage;
            state.ProjectileDamageInternal = projectile.damageInternal;
            state.ProjectileDeflectAchievement = projectile.giveDeflectAchievementOnMookKill;
        }

        private static void ApplyWorldProjectileRedirect(Projectile projectile, WorldEntry entry, WorldSnapshot state)
        {
            entry.ProjectileRedirected = state.ProjectileRedirected;
            if (!state.ProjectileRedirected) return;
            projectile.playerNum = state.Player;
            projectile.firedBy = Registry.GetObject(state.ProjectileFiredBy) as UnityEngine.MonoBehaviour;
            projectile.damage = state.ProjectileDamage;
            projectile.damageInternal = state.ProjectileDamageInternal;
            projectile.giveDeflectAchievementOnMookKill = state.ProjectileDeflectAchievement;
        }

        private static void SendDesperabroDeflectEffect(float x, float y, int requester, int requestSequence)
        {
            var scale = (int)DeflectEffectScale.GetValue(null);
            EffectsController.CreateMeleeStrikeLargeEffect(x, y, 0f, 0f);
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(++_worldSequence); writer.Write(x); writer.Write(y); writer.Write(scale);
                writer.Write(requester); writer.Write(requestSequence);
            }
            global::Networking.Networking.RPC<long, byte[]>(PID.TargetOthers,
                new RpcSignature<long, byte[]>(ReceiveDesperabroDeflectEffectRPC), _worldEpoch, stream.ToArray(), true);
            _worldHitMessagesPending = true;
        }

        [AllowedRPC]
        private static void ReceiveDesperabroDeflectEffectRPC(long epoch, byte[] bytes)
        {
            if (!AcceptWorldRpc(epoch)) return;
            using (var reader = new BinaryReader(new MemoryStream(bytes)))
            {
                var sequence = reader.ReadInt32(); var x = reader.ReadSingle(); var y = reader.ReadSingle(); var scale = reader.ReadInt32();
                var requester = 0; var requestSequence = 0;
                if (reader.BaseStream.Length - reader.BaseStream.Position >= sizeof(int) * 2)
                {
                    requester = reader.ReadInt32(); requestSequence = reader.ReadInt32();
                }
                var sender = RPCController.CurrentRPC.messageInfo.Sender.AsInt;
                int previous;
                if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y) ||
                    Mathf.Abs(scale) != 1f || DesperabroEffectReceived.TryGetValue(sender, out previous) && sequence <= previous) return;
                DesperabroEffectReceived[sender] = sequence;
                if (ConsumeDesperabroPredictedEffect(requester, requestSequence)) return;
                var localScale = (int)DeflectEffectScale.GetValue(null);
                try
                {
                    DeflectEffectScale.SetValue(null, scale);
                    EffectsController.CreateMeleeStrikeLargeEffect(x, y, 0f, 0f);
                }
                finally { DeflectEffectScale.SetValue(null, localScale); }
            }
        }

        private static void ClearDesperabroSlides()
        {
            DesperabroSlides.Clear(); DesperabroEffectReceived.Clear(); DesperabroPredictedEffects.Clear();
        }
    }
}
