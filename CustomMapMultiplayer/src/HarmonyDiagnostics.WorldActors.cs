using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Networking;
using UnityEngine;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private static readonly FieldInfo WorldScaredTime = AccessTools.Field(typeof(Mook), "scaredTime");
        private static readonly HashSet<MethodBase> WorldHeroStatusMethods = new HashSet<MethodBase>();
        private static Unit _worldStatusSource;
        private static readonly FieldInfo WorldMosquitoExploded = AccessTools.Field(typeof(AlienMosquito), "exploded");
        private static readonly FieldInfo WorldMelterExploded = AccessTools.Field(typeof(AlienMelter), "exploded");

        private static void PatchWorldHeroStatusContext(Type type)
        {
            foreach (var name in new[] { "Update", "LateUpdate", "FixedUpdate" })
            {
                var method = type.GetMethod(name, WorldFields);
                if (method == null || !typeof(Unit).IsAssignableFrom(method.DeclaringType)) continue;
                // Harmony requires the declaration, not an inherited MethodInfo reflected from a hero subtype.
                method = AccessTools.DeclaredMethod(method.DeclaringType, name, Type.EmptyTypes, null);
                if (WorldHeroStatusMethods.Contains(method)) continue;
                PatchWorldMethod(method, "WorldHeroStatusPrefix", null, null, "WorldHeroStatusFinalizer");
                WorldHeroStatusMethods.Add(method);
            }
        }

        private static void WorldHeroStatusPrefix(Unit __instance, out Unit __state)
        {
            __state = _worldStatusSource;
            _worldStatusSource = _worldEpoch != 0 && IsWorldSession() && __instance.IsHero ? __instance : null;
        }

        private static void WorldHeroStatusFinalizer(Unit __state)
        {
            _worldStatusSource = __state;
        }

        private static bool WorldStatusPrefix(Unit __instance, MethodBase __originalMethod, object[] __args)
        {
            if (_worldEpoch != 0 && IsWorldSession() && _worldApplying == 0 &&
                __originalMethod.Name == "Blind" && __instance is Mook && __instance.health <= 0) return false;
            if (_worldEpoch == 0 || !IsWorldSession() || !IsWorldObject(__instance) || _worldApplying != 0) return true;
            if (__instance.IsMine) return true;
            // Native replica AI also calls Panic. Only an owning hero may initiate a new remote status.
            if (_worldStatusSource == null || !_worldStatusSource.IsMine || RPCController.CurrentRPC != null) return false;
            var kind = __originalMethod.Name == "Stun" ? 7 : __originalMethod.Name == "Freeze" ? 8 : __originalMethod.Name == "TearGas" ? 6 : __originalMethod.Name == "Panic" ? __args.Length - 1 :
                (__originalMethod.Name == "Terrify" ? 3 : (__args.Length == 0 ? 4 : 5));
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                WriteWorldId(writer, __instance.Nid); WriteWorldId(writer, _worldStatusSource.Nid);
                writer.Write((byte)kind);
                writer.Write(kind == 2 ? (int)__args[0] : 0);
                writer.Write(kind == 1 || kind >= 5 ? (float)__args[0] : (kind == 2 ? (float)__args[1] : 0f));
                writer.Write(kind <= 2 && (bool)__args[__args.Length - 1]);
                global::Networking.Networking.RPC<long, byte[]>(__instance.Owner,
                    new RpcSignature<long, byte[]>(ReceiveWorldStatusRPC), _worldEpoch, stream.ToArray(), false);
            }
            return false;
        }

        [AllowedRPC]
        private static void ReceiveWorldStatusRPC(long epoch, byte[] bytes)
        {
            if (!AcceptWorldRpc(epoch)) return;
            var stream = new MemoryStream(bytes);
            using (var reader = new BinaryReader(stream))
            {
                var id = ReadWorldId(reader); var sourceId = ReadWorldId(reader);
                var target = Registry.GetObject(id) as Unit;
                var source = Registry.GetObject(sourceId) as Unit;
                if (id.Sid != Connect.SessionID || sourceId.Sid != Connect.SessionID ||
                    target == null || !IsWorldObject(target) || !target.IsMine || source == null || !source.IsHero ||
                    RPCController.CurrentRPC.messageInfo.Sender != (source.Owner == PID.TargetServer ? PID.ServerID : source.Owner)) return;
                var kind = reader.ReadByte(); var direction = reader.ReadInt32();
                var time = reader.ReadSingle(); var forget = reader.ReadBoolean();
                switch (kind)
                {
                    case 0: target.Panic(forget); break;
                    case 1: target.Panic(time, forget); break;
                    case 2: target.Panic(direction, time, forget); break;
                    case 3: target.Terrify(); break;
                    case 4: target.Blind(); break;
                    case 5: target.Blind(time); break;
                    case 6: target.TearGas(time); break;
                    case 7: target.Stun(time); break;
                    case 8: target.Freeze(time); break;
                }
            }
        }

        private static void ApplyWorldStatus(Unit unit, WorldSnapshot state, float age)
        {
            var tvd = unit as TestVanDammeAnim;
            age = Mathf.Max(age, WorldStatusAge(state));
            ApplyWorldCR666(unit as DolphLundrenSoldier, state, age);
            if (tvd != null) ApplyWorldPersistentStatus(tvd, state, age);
            var mook = unit as Mook;
            if (mook == null) return;
            ApplyWorldBlind(mook, state, age);
            ApplyWorldScared(mook, state, age);
            if (mook.enemyAI != null) mook.enemyAI.mentalState = (MentalState)state.Mental;
        }

        private static IEnumerable<CodeInstruction> WorldBlindCountdownTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            var timer = AccessTools.Field(typeof(Mook), "blindTime");
            var step = AccessTools.Field(typeof(Unit), "t");
            var replaced = 0;
            for (var i = 4; i < codes.Count; i++)
            {
                if (codes[i].opcode != OpCodes.Stfld || !timer.Equals(codes[i].operand) ||
                    codes[i - 1].opcode != OpCodes.Sub || codes[i - 2].opcode != OpCodes.Ldfld ||
                    !step.Equals(codes[i - 2].operand) || codes[i - 4].opcode != OpCodes.Ldfld ||
                    !timer.Equals(codes[i - 4].operand)) continue;
                codes[i].opcode = OpCodes.Call;
                codes[i].operand = GetPatchMethod("SetWorldBlindCountdown");
                replaced++;
            }
            if (replaced != 1) throw new InvalidOperationException("Mook native blind countdown pattern changed.");
            return codes;
        }

        private static void SetWorldBlindCountdown(Mook mook, float remaining)
        {
            WorldEntry entry;
            if (_worldEpoch != 0 && WorldEntries.TryGetValue(mook.Nid, out entry))
                entry.BlindClock += mook.blindTime - remaining;
            mook.blindTime = remaining;
        }

        private static void ApplyWorldBlind(Mook mook, WorldSnapshot state, float age)
        {
            var entry = WorldEntries[mook.Nid];
            if (!state.BlindClockReady)
            {
                var transit = age * (Time.deltaTime > 0f ? (float)WorldCRStep.GetValue(mook) / Time.deltaTime : 0f);
                state.BlindClock = entry.BlindClock - transit;
                state.BlindClockReady = true;
            }
            mook.blindTime = Mathf.Max(0f, state.BlindTime -
                (float)System.Math.Max(0d, entry.BlindClock - state.BlindClock));
        }

        private static IEnumerable<CodeInstruction> WorldScaredCountdownTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            var timer = AccessTools.Field(typeof(Mook), "scaredTime");
            var step = AccessTools.Field(typeof(Unit), "t");
            var replaced = 0;
            for (var i = 4; i < codes.Count; i++)
            {
                if (codes[i].opcode != OpCodes.Stfld || !timer.Equals(codes[i].operand) ||
                    codes[i - 1].opcode != OpCodes.Sub || codes[i - 2].opcode != OpCodes.Ldfld ||
                    !step.Equals(codes[i - 2].operand) || codes[i - 4].opcode != OpCodes.Ldfld ||
                    !timer.Equals(codes[i - 4].operand)) continue;
                codes[i].opcode = OpCodes.Call;
                codes[i].operand = GetPatchMethod("SetWorldScaredCountdown");
                replaced++;
            }
            if (replaced != 1) throw new InvalidOperationException("Mook native scared countdown pattern changed.");
            return codes;
        }

        private static void SetWorldScaredCountdown(Mook mook, float remaining)
        {
            WorldEntry entry;
            if (_worldEpoch != 0 && WorldEntries.TryGetValue(mook.Nid, out entry))
                entry.ScaredClock += (float)WorldScaredTime.GetValue(mook) - remaining;
            WorldScaredTime.SetValue(mook, remaining);
        }

        private static void ApplyWorldScared(Mook mook, WorldSnapshot state, float age)
        {
            var entry = WorldEntries[mook.Nid];
            if (!state.ScaredClockReady)
            {
                var transit = age * (Time.deltaTime > 0f ? (float)WorldCRStep.GetValue(mook) / Time.deltaTime : 0f);
                state.ScaredClock = entry.ScaredClock - transit;
                state.ScaredClockReady = true;
            }
            WorldScaredTime.SetValue(mook, Mathf.Max(0f, state.ScaredTime -
                (float)System.Math.Max(0d, entry.ScaredClock - state.ScaredClock)));
        }

        private static bool WorldSuicideEffectsPrefix(BroforceObject __instance, out WorldDamageContext __state)
        {
            __state = new WorldDamageContext { Previous = _worldDamageSource };
            if (_worldApplying != 0) return false;
            if (_worldEpoch == 0 || !IsWorldSession() || !IsWorldObject(__instance)) return true;
            if (!__instance.IsMine) return false;
            var suicide = __instance as MookSuicide;
            var undead = __instance as MookSuicideUndead;
            var mosquito = __instance as AlienMosquito;
            var melter = __instance as AlienMelter;
            if (suicide != null ? suicide.exploded || suicide.HasBeenCoveredInAcid() :
                undead != null ? undead.exploded : mosquito != null ? (bool)WorldMosquitoExploded.GetValue(mosquito) :
                (bool)WorldMelterExploded.GetValue(melter)) return true;
            var entry = RegisterWorldObject(__instance);
            // Acid-covered Lost Souls gib without an explosion in the native branch.
            entry.Exploded = !(__instance is HellLostSoul && mosquito.HasBeenCoveredInAcid()); entry.Dirty = true;
            // Reuse target-owner damage routing for the explosion, including remote heroes.
            _worldDamageSource = __instance;
            return true;
        }

        private static void ReplayWorldSuicideEffects(BroforceObject obj, WorldSnapshot state)
        {
            if (obj is AlienMosquito || obj is AlienMelter)
            {
                ReplayWorldAlienExplosion((TestVanDammeAnim)obj, state);
                return;
            }
            var suicide = obj as MookSuicide;
            var undead = obj as MookSuicideUndead;
            if (suicide == null && undead == null) return;
            var x = state.X; var y = state.Y;
            var range = suicide != null ? suicide.range : undead.range;
            EffectsController.CreateExplosionRangePop(x, y, -1f, range * 2f);
            EffectsController.CreateShrapnel(suicide != null ? suicide.shrapnel : undead.shrapnel, x, y, 3f, 160f, 40f, 0f, 60f);
            if (suicide != null)
            {
                suicide.exploded = true;
                for (var i = 0; i < 4; i++)
                {
                    var offset = UnityEngine.Random.insideUnitCircle;
                    EffectsController.CreateEffect(i < 2 ? suicide.smoke1 : suicide.smoke2,
                        x + offset.x * range * 0.25f, y + offset.y * range * 0.25f, 0f,
                        UnityEngine.Random.value * (i == 1 ? 0.2f : 0.5f),
                        i == 1 ? UnityEngine.Random.insideUnitSphere * range * 3f : (Vector3)(offset * range * 3f), null);
                }
                var fire = new[] { suicide.fire1, suicide.fire2, suicide.fire3 };
                for (var i = 0; i < 3; i++)
                {
                    var offset = UnityEngine.Random.insideUnitCircle;
                    var spread = i == 1 ? 0.15f : 0.25f;
                    EffectsController.CreateShaderExplosion(suicide.explosionSize,
                        new Vector3(x + offset.x * range * spread, y + offset.y * range * spread),
                        i == 1 ? 0f : (i == 0 ? UnityEngine.Random.value * 0.5f : 0.15f + UnityEngine.Random.value * 0.4f));
                    offset = UnityEngine.Random.insideUnitCircle;
                    EffectsController.CreateEffect(fire[i], x + offset.x * range * 0.25f, y + offset.y * range * 0.25f,
                        0.1f + UnityEngine.Random.value * 0.2f, offset * range * 1.5f);
                }
            }
            else
            {
                undead.exploded = true;
                EffectsController.CreateSlimeExplosion(x, y, 15f, 15f, 140f, 0f, 0f, 0f, 0f, 0, 20, 120f, 0f, Vector3.up, BloodColor.Red);
            }
            // Damage, burning, terrain changes and Gib are delivered through authoritative state.
            SortOfFollow.Shake(1f);
        }

        private static void ReplayWorldAlienExplosion(TestVanDammeAnim unit, WorldSnapshot state)
        {
            var mosquito = unit as AlienMosquito;
            var melter = unit as AlienMelter;
            var range = mosquito != null ? mosquito.explodeRange : melter.explodeRange;
            var harm = mosquito != null ? mosquito.broHarmRangeM : melter.broHarmRangeM;
            if (mosquito != null)
            {
                WorldMosquitoExploded.SetValue(mosquito, true);
                if (mosquito.diveLine != null) mosquito.diveLine.gameObject.SetActive(false);
                if (mosquito.diveCross != null) mosquito.diveCross.GoAway();
            }
            else WorldMelterExploded.SetValue(melter, true);
            var x = state.X; var y = state.Y;
            EffectsController.CreateExplosionRangePop(x, y + 6f, -1f, range * harm * 2.4f);
            if (unit is HellLostSoul)
            {
                EffectsController.CreateExplosion(x, y, 0f, 0f, 20f, 0f, 1f, 1f, 0.3f, false);
                EffectsController.CreateBloodParticlesBig(unit.bloodColor, x, y + 6f, 5, 4f, 4f, 50f, state.VX, state.VY);
                EffectsController.CreateBloodSprayExplodeEffect(unit.bloodColor, x, y, state.VX, state.VY);
            }
            else
            {
                EffectsController.CreateSlimeParticlesSpray(unit.bloodColor, x, y + 6f, 1f, 34, 6f, 5f, 300f,
                    state.VX * 0.6f, state.VY * 0.2f + 150f, 0.6f);
                EffectsController.CreateSlimeExplosion(x, y, 15f, 15f, 140f, 0f, 0f, 0f, 0f, 0, 20, 120f, 0f, Vector3.up, BloodColor.Green);
                // Terrain slime is local, like the native explosion. Unit hits are owner-routed separately.
                EffectsController.CreateSlimeCover(15, x, y + 8f, 60f, false);
            }
            SortOfFollow.Shake(1f);
        }
    }
}
