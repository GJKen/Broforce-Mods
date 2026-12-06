using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private static readonly MethodInfo WorldWormSetup = typeof(AlienGiantSandWorm).GetMethod("SetupSandWorm", WorldFields);
        private static readonly MethodInfo WorldWormPath = typeof(AlienGiantSandWorm).GetMethod("SetWormPoints", WorldFields);
        private static readonly MethodInfo WorldWormOrientation = typeof(AlienGiantSandWorm).GetMethod("SetSpriteOrientations", WorldFields);
        private static readonly MethodInfo WorldWormPoint = typeof(AlienGiantSandWorm).GetMethod("GetWormPoint", WorldFields);
        private static readonly MethodInfo WorldWormPosition = AccessTools.Method(typeof(AlienGiantSandWorm), "SetPosition", new Type[] { typeof(float) }, null);
        private static readonly MethodInfo WorldWormRotation = typeof(AlienGiantSandWorm).GetMethod("SetWormRotation", WorldFields);
        private static readonly MethodInfo WorldWormBody = typeof(AlienGiantSandWorm).GetMethod("SetWormPositions", WorldFields);
        private static readonly MethodInfo WorldFireBallTrail = typeof(FireBall).GetMethod("RunFlameTrail", WorldFields);
        private static readonly FieldInfo WorldFleshRegenerating = AccessTools.Field(typeof(AlienFleshBlock), "regenerating");
        private static readonly string[] WorldFleshHidden = { "hiddenTop", "hiddenBottom", "hiddenLeft", "hiddenRight" };
        private static readonly string[] WorldFleshGrowing = { "regeningTop", "regeningBot", "regeningLeft", "regeningRight" };
        private static readonly string[] WorldFleshFrames = { "regenTopFrame", "regenBotFrame", "regenLeftFrame", "regenRightFrame" };

        private static void PatchWorldHellObjects()
        {
            PatchWorldMethod(WorldWormPath, null, "WorldWormPathPostfix");
            PatchWorldMethod(typeof(AlienSandWorm).GetMethod("RunWormInactive", WorldFields), "WorldWormSimulationPrefix", null);
            PatchWorldMethod(typeof(AlienGiantSandWorm).GetMethod("RunWormActivated", WorldFields), "WorldWormSimulationPrefix", null);
            PatchWorldMethod(typeof(AlienGiantSandWorm).GetMethod("RepositionAndRestartWorm", WorldFields), "WorldWormSimulationPrefix", null);
            PatchWorldMethod(typeof(AlienGiantSandWorm).GetMethod("Activate", WorldFields), "WorldWormSimulationPrefix", null);
            PatchWorldMethod(typeof(BossSatanRainOfFire).GetMethod("Update", WorldFields), "WorldRainSimulationPrefix", null);
            PatchWorldMethod(typeof(BossSatanRainOfFire).GetMethod("StartRainOfFire", WorldFields), "WorldRainSimulationPrefix", null);
            PatchWorldMethod(AccessTools.Method(typeof(Block), "Bloody", new Type[] { typeof(DirectionEnum), typeof(BloodColor), typeof(bool) }, null),
                null, "WorldFleshBloodyPostfix");
            PatchWorldMethod(AccessTools.Method(typeof(BloodSeepage), "Bloody", new Type[] { typeof(BloodColor), typeof(bool) }, null),
                null, "WorldFleshSeepagePostfix");
            PatchWorldMethod(typeof(AlienFleshBlock).GetMethod("Update", WorldFields), null, null, "WorldFleshUpdateTranspiler", null);
            PatchWorldMethod(typeof(AlienFleshBlock).GetMethod("RequestDelayedRegeneration", WorldFields), "WorldFleshSimulationPrefix", null);
            PatchWorldMethod(typeof(AlienFleshBlock).GetMethod("StartRegenerating", WorldFields), "WorldFleshSimulationPrefix", "WorldFleshChangedPostfix");
            PatchWorldMethod(typeof(AlienFleshBlock).GetMethod("FinishRegenerating", WorldFields), "WorldFleshSimulationPrefix", "WorldFleshChangedPostfix");
            PatchWorldMethod(typeof(AlienFleshBlock).GetMethod("RunRegenSides", WorldFields), "WorldFleshSimulationPrefix", null);
            foreach (var name in new string[] { "FadeInEdge", "FadeOutEdge", "ShowTopEdge", "ShowBottomEdge", "ShowLeftEdge", "ShowRightEdge" })
                PatchWorldMethod(typeof(AlienFleshBlock).GetMethod(name, WorldFields), null, "WorldFleshChangedPostfix");
            foreach (var name in new string[] { "CrushUnitsAgainstWallsVertical", "CrushUnitsAgainstWallsHorizontal" })
                PatchWorldMethod(typeof(Map).GetMethod(name, BindingFlags.Public | BindingFlags.Static), null, null, "WorldFleshCrushUnitsTranspiler", null);
        }

        private static List<Unit> WorldFleshCrushUnits(MonoBehaviour sender)
        {
            // Crushing may synchronously remove several units. The native reverse index then
            // exceeds the live list; keep a call-local view without replacing Map.units.
            return sender is AlienFleshBlock && IsWorldSession() && Map.units != null ? new List<Unit>(Map.units) : Map.units;
        }

        private static IEnumerable<CodeInstruction> WorldFleshCrushUnitsTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var units = generator.DeclareLocal(typeof(List<Unit>));
            yield return new CodeInstruction(OpCodes.Ldarg_0, null);
            yield return new CodeInstruction(OpCodes.Call, GetPatchMethod("WorldFleshCrushUnits"));
            yield return new CodeInstruction(OpCodes.Stloc, units);
            var field = AccessTools.Field(typeof(Map), "units");
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldsfld && Equals(instruction.operand, field))
                {
                    instruction.opcode = OpCodes.Ldloc;
                    instruction.operand = units;
                }
                yield return instruction;
            }
        }

        private static bool WorldFleshSimulationPrefix(AlienFleshBlock __instance)
        {
            return !IsWorldReplica(__instance);
        }

        private static IEnumerable<CodeInstruction> WorldFleshUpdateTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                // Keep native neighbour discovery, bounce and background setup. Only the owner
                // advances regeneration; SetRegenCollider also crushes units and cannot run here.
                if (instruction.opcode == OpCodes.Ldfld && Equals(instruction.operand, WorldFleshRegenerating))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = GetPatchMethod("WorldFleshRunsRegeneration");
                }
                yield return instruction;
            }
        }

        private static bool WorldFleshRunsRegeneration(AlienFleshBlock block)
        {
            return !IsWorldReplica(block) && (bool)WorldFleshRegenerating.GetValue(block);
        }

        private static void WorldFleshChangedPostfix(AlienFleshBlock __instance)
        {
            if (_worldApplying == 0 && IsWorldSession() && IsWorldObject(__instance))
                RegisterWorldObject(__instance).Dirty = true;
        }

        private static void CaptureWorldFleshState(AlienFleshBlock block, WorldSnapshot state)
        {
            if (block == null) return;
            state.FleshRegenerating = (bool)WorldFleshRegenerating.GetValue(block);
            state.FleshFrame = (byte)(int)WorldHitField(block, "regenerationFrame").GetValue(block);
            state.FleshDirection = (byte)(DirectionEnum)WorldHitField(block, "regeningFrom").GetValue(block);
            state.FleshRow = (byte)(int)WorldHitField(block, "regenSpriteRow").GetValue(block);
            state.FleshDelay = (float)WorldHitField(block, "regenerateAnimDelay").GetValue(block);
            state.FleshSideDelay = (float)WorldHitField(block, "regenSideAnimDelay").GetValue(block);
            for (var i = 0; i < 4; i++)
            {
                if ((bool)WorldHitField(block, WorldFleshHidden[i]).GetValue(block)) state.FleshHidden |= (byte)(1 << i);
                if ((bool)WorldHitField(block, WorldFleshGrowing[i]).GetValue(block)) state.FleshGrowing |= (byte)(1 << i);
                state.FleshEdges |= (uint)(int)WorldHitField(block, WorldFleshFrames[i]).GetValue(block) << (i * 8);
            }
            var sprites = WorldFleshSprites(block);
            for (var i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null) continue;
                if (sprites[i].gameObject.activeSelf) state.FleshVisual |= (ushort)(1 << i);
                var renderer = sprites[i].GetComponent<Renderer>();
                if (renderer != null && renderer.enabled) state.FleshRenderers |= (ushort)(1 << i);
            }
            var collider = block.GetComponent<BoxCollider>();
            if (collider != null)
            {
                if (collider.enabled) state.FleshVisual |= 1 << 10;
                state.FleshSize = collider.size; state.FleshCentre = collider.center;
            }
        }

        private static Component[] WorldFleshSprites(AlienFleshBlock block)
        {
            return new Component[] { block.regenSprite, block.centreObject, block.topEdge, block.bottomEdge,
                block.leftEdge, block.rightEdge, block.regenTopEdge, block.regenBotEdge, block.regenLeftEdge, block.regenRightEdge };
        }

        private static bool WorldFleshChanged(WorldSnapshot a, WorldSnapshot b)
        {
            return a.FleshRegenerating != b.FleshRegenerating || a.FleshFrame != b.FleshFrame ||
                a.FleshDirection != b.FleshDirection || a.FleshRow != b.FleshRow || a.FleshHidden != b.FleshHidden ||
                a.FleshGrowing != b.FleshGrowing || a.FleshEdges != b.FleshEdges || a.FleshVisual != b.FleshVisual || a.FleshRenderers != b.FleshRenderers ||
                a.FleshSize != b.FleshSize || a.FleshCentre != b.FleshCentre;
        }

        private static void ApplyWorldFleshState(AlienFleshBlock block, WorldSnapshot state, WorldSnapshot previous)
        {
            if (block == null) return;
            if (state.FleshRegenerating && (previous == null || !previous.FleshRegenerating ||
                state.FleshFrame < previous.FleshFrame || state.FleshDirection != previous.FleshDirection))
                foreach (var blood in block.GetComponentsInChildren<BloodSeepage>(true)) blood.Reset();
            // Apply both directions, including interrupted growth and a missed completion.
            // Do not call FinishRegenerating: it changes neighbouring edges according to packet order.
            block.destroyed = (state.Flags & WorldFlags.Destroyed) != 0;
            WorldFleshRegenerating.SetValue(block, state.FleshRegenerating);
            WorldHitField(block, "regenerationFrame").SetValue(block, (int)state.FleshFrame);
            WorldHitField(block, "regeningFrom").SetValue(block, (DirectionEnum)state.FleshDirection);
            WorldHitField(block, "regenSpriteRow").SetValue(block, (int)state.FleshRow);
            WorldHitField(block, "regenerateAnimDelay").SetValue(block, state.FleshDelay);
            WorldHitField(block, "regenSideAnimDelay").SetValue(block, state.FleshSideDelay);
            for (var i = 0; i < 4; i++)
            {
                var hidden = (state.FleshHidden & (1 << i)) != 0;
                if (!hidden)
                {
                    if (i == 0 && block.topEdge == null) block.ShowTopEdge();
                    if (i == 1 && block.bottomEdge == null) block.ShowBottomEdge();
                    if (i == 2 && block.leftEdge == null) block.ShowLeftEdge();
                    if (i == 3 && block.rightEdge == null) block.ShowRightEdge();
                }
                WorldHitField(block, WorldFleshHidden[i]).SetValue(block, hidden);
                WorldHitField(block, WorldFleshGrowing[i]).SetValue(block, (state.FleshGrowing & (1 << i)) != 0);
                WorldHitField(block, WorldFleshFrames[i]).SetValue(block, (int)((state.FleshEdges >> (i * 8)) & 255));
            }
            block.regenSprite.SetLowerLeftPixel(16 * state.FleshFrame, 16 * state.FleshRow);
            var sides = new SpriteSM[] { block.regenTopEdge, block.regenBotEdge, block.regenLeftEdge, block.regenRightEdge };
            for (var i = 0; i < sides.Length; i++)
                if (sides[i] != null) sides[i].SetLowerLeftPixel(272, 5 * ((state.FleshEdges >> (i * 8)) & 255));
            var sprites = WorldFleshSprites(block);
            for (var i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null) continue;
                sprites[i].gameObject.SetActive((state.FleshVisual & (1 << i)) != 0);
                var renderer = sprites[i].GetComponent<Renderer>();
                if (renderer != null) renderer.enabled = (state.FleshRenderers & (1 << i)) != 0;
            }
            var collider = block.GetComponent<BoxCollider>();
            if (collider != null)
            {
                collider.size = state.FleshSize; collider.center = state.FleshCentre;
                collider.enabled = (state.FleshVisual & (1 << 10)) != 0;
            }
            WorldFleshBloodyPostfix(block);
        }

        private static bool WorldWormSimulationPrefix(AlienSandWorm __instance)
        {
            return !(__instance is AlienGiantSandWorm) || _worldApplying != 0 || !IsWorldReplica(__instance);
        }

        private static void WorldWormPathPostfix(AlienGiantSandWorm __instance, float centerX)
        {
            var entry = RegisterWorldObject(__instance);
            if (entry != null) { entry.WormCenterX = centerX; entry.Dirty = true; }
        }

        private static void CaptureWorldHellState(WorldEntry entry, WorldSnapshot state)
        {
            var worm = entry.Object as AlienGiantSandWorm;
            if (worm != null)
            {
                state.WormSetup = (bool)WorldHitField(worm, "hasSetup").GetValue(worm);
                state.WormActive = (bool)WorldHitField(worm, "activated").GetValue(worm);
                state.WormProgress = worm.wormFollowCounter; state.WormCenterX = entry.WormCenterX;
                state.WormCurveY = (float)WorldHitField(worm, "startCurveYHeight").GetValue(worm);
                state.WormRadius = worm.curveRadius; state.WormDirection = worm.sandwormArcDirection;
                state.WormMinimum = (float)WorldHitField(worm, "minWormFollowCounter").GetValue(worm);
                state.WormDisappear = (float)WorldHitField(worm, "wormDisappearPoint").GetValue(worm);
            }
            var head = entry.Object as BossSatanFloatingHead;
            if (head == null || head.rainOfFire == null) return;
            var rain = head.rainOfFire;
            state.RainingFire = rain.IsRainingFire();
            state.RainColumn = (int)WorldHitField(rain, "rainOfFireCollumn").GetValue(rain);
            state.RainCentre = (int)WorldHitField(rain, "centreCollumn").GetValue(rain);
            state.RainDirection = (int)WorldHitField(rain, "direction").GetValue(rain);
            state.RainHeight = (float)WorldHitField(rain, "spawnFireHeight").GetValue(rain);
            state.RainCounter = (float)WorldHitField(rain, "rainOfFireCounter").GetValue(rain);
        }

        private static bool WorldHellCriticalChanged(WorldSnapshot a, WorldSnapshot b)
        {
            return a.WormSetup != b.WormSetup || a.WormActive != b.WormActive || a.WormCenterX != b.WormCenterX ||
                a.WormCurveY != b.WormCurveY || a.WormRadius != b.WormRadius || a.WormDirection != b.WormDirection ||
                a.WormMinimum != b.WormMinimum || a.WormDisappear != b.WormDisappear ||
                a.RainingFire != b.RainingFire || a.RainCentre != b.RainCentre || a.RainDirection != b.RainDirection || a.RainHeight != b.RainHeight;
        }

        private static void ApplyWorldWormState(WorldEntry entry, WorldSnapshot state)
        {
            var worm = entry.Object as AlienGiantSandWorm;
            if (worm == null || !state.WormSetup) return;
            if (!(bool)WorldHitField(worm, "hasSetup").GetValue(worm)) WorldWormSetup.Invoke(worm, null);
            var previous = entry.Last;
            var newPath = previous == null || !previous.WormSetup || previous.WormCenterX != state.WormCenterX ||
                previous.WormCurveY != state.WormCurveY || previous.WormDirection != state.WormDirection || previous.WormRadius != state.WormRadius;
            worm.curveRadius = state.WormRadius; worm.sandwormArcDirection = state.WormDirection;
            WorldHitField(worm, "startCurveYHeight").SetValue(worm, state.WormCurveY);
            if (newPath)
            {
                WorldWormPath.Invoke(worm, new object[] { state.WormCenterX, state.WormCurveY, state.WormDirection });
                WorldWormOrientation.Invoke(worm, new object[] { state.WormDirection });
            }
            entry.WormLerpFrom = newPath || state.WormProgress < worm.wormFollowCounter ? state.WormProgress : worm.wormFollowCounter;
            WorldHitField(worm, "minWormFollowCounter").SetValue(worm, state.WormMinimum);
            WorldHitField(worm, "wormDisappearPoint").SetValue(worm, state.WormDisappear);
            // Native disappearance creates damaging fire. Only the owner runs those effects.
            WorldHitField(worm, "lastDisappearedIndex").SetValue(worm, int.MaxValue);
            if (state.WormActive && !(bool)WorldHitField(worm, "activated").GetValue(worm)) worm.Activate();
            WorldHitField(worm, "activated").SetValue(worm, state.WormActive);
            if (state.WormActive) SetWorldWormPose(worm, entry.WormLerpFrom);
        }

        private static void SetWorldWormPose(AlienGiantSandWorm worm, float progress)
        {
            worm.wormFollowCounter = progress;
            var point = (Vector2)WorldWormPoint.Invoke(worm, new object[] { progress });
            worm.SetXY(point.x, point.y);
            WorldWormPosition.Invoke(worm, new object[] { 0f });
            WorldWormRotation.Invoke(worm, new object[] { progress, worm.transform });
            WorldWormBody.Invoke(worm, new object[] { progress });
        }

        private static BossSatanFloatingHead WorldRainActor(BossSatanRainOfFire rain)
        {
            var holder = rain.GetComponentInParent<BossSatanHolder>();
            return holder == null ? rain.GetComponentInParent<BossSatanFloatingHead>() : holder.floatingHead;
        }

        private static bool WorldRainSimulationPrefix(BossSatanRainOfFire __instance)
        {
            return !IsWorldReplica(WorldRainActor(__instance));
        }

        private static void ApplyWorldRainState(BossSatanFloatingHead head, WorldSnapshot state)
        {
            if (head == null || head.rainOfFire == null) return;
            var rain = head.rainOfFire;
            WorldHitField(rain, "rainingFire").SetValue(rain, state.RainingFire);
            WorldHitField(rain, "rainOfFireCollumn").SetValue(rain, state.RainColumn);
            WorldHitField(rain, "centreCollumn").SetValue(rain, state.RainCentre);
            WorldHitField(rain, "direction").SetValue(rain, state.RainDirection);
            WorldHitField(rain, "spawnFireHeight").SetValue(rain, state.RainHeight);
            WorldHitField(rain, "rainOfFireCounter").SetValue(rain, state.RainCounter);
        }

        private static void WorldFleshSeepagePostfix(BloodSeepage __instance)
        {
            var block = __instance.GetComponentInParent<AlienFleshBlock>();
            if (block != null) WorldFleshBloodyPostfix(block);
        }

        private static void WorldFleshBloodyPostfix(Block __instance)
        {
            if (!(__instance is AlienFleshBlock) || !IsWorldSession()) return;
            // Blood is cosmetic and local; it must not expose a border covered by a solid neighbour.
            HideWorldFleshEdge(__instance, "hiddenTop", __instance.topEdge, __instance.bloodSprayTop);
            HideWorldFleshEdge(__instance, "hiddenBottom", __instance.bottomEdge, __instance.bloodSprayBottom);
            HideWorldFleshEdge(__instance, "hiddenLeft", __instance.leftEdge, __instance.bloodSprayLeft);
            HideWorldFleshEdge(__instance, "hiddenRight", __instance.rightEdge, __instance.bloodSprayRight);
        }

        private static void HideWorldFleshEdge(Block block, string hidden, BlockPiece edge, GameObject spray)
        {
            if (!(bool)WorldHitField(block, hidden).GetValue(block)) return;
            if (edge != null && edge.gameObject.activeSelf) edge.gameObject.SetActive(false);
            if (spray != null && spray.activeSelf) spray.SetActive(false);
        }
    }
}
