using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Networking;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal static class TransportController
    {
        internal static int Selections, Plans, Received;
        private static readonly FieldInfo stun = AccessTools.Field(typeof(Tank), "stunTime");
        private static readonly FieldInfo seen = AccessTools.Field(typeof(PolymorphicAI), "seenEnemyNum");
        private static readonly FieldInfo spawned = AccessTools.Field(typeof(MookMotorBike), "mookSpawned");
        private static readonly FieldInfo count = AccessTools.Field(typeof(MookTruck), "mookSpawnCount");
        private static readonly FieldInfo moved = AccessTools.Field(typeof(MookDumpTruckAI), "_hasMoved");
        private static readonly FieldInfo passed = AccessTools.Field(typeof(MookDumpTruckAI), "hasMovedPastPlayer");
        private static readonly FieldInfo maxDistance = AccessTools.Field(typeof(MookDumpTruckAI), "maxDistance");
        private static readonly FieldInfo chucking = AccessTools.Field(typeof(DrillCarrier), "chuckingMooks");
        private static PID Owner(NetworkObject value) { return value.Owner == PID.TargetServer ? PID.ServerID : value.Owner; }

        internal static bool Exact(Tank tank)
        {
            if (tank == null) return false;
            if (tank.GetType() == typeof(DrillCarrier)) return tank.enemyAI == null;
            if (tank.enemyAI == null) return false;
            Type body = tank.GetType(), ai = tank.enemyAI.GetType();
            return body == typeof(MookTruck) && ai == typeof(MookTruckPolyAI) ||
                body == typeof(MookDumpTruck) && ai == typeof(MookDumpTruckAI) ||
                body == typeof(MookMotorBike) && ai == typeof(MookMotorBikePolyAI);
        }

        internal static bool Applicable(Tank tank)
        {
            return Plugin.Enabled && Plugin.Settings.Any(tank) && Exact(tank) && tank.enabled && tank.gameObject.activeInHierarchy && !Map.isEditing &&
                tank.health > 0 && tank.actionState != ActionState.Dead && tank.playerNum < 0 && !tank.IsHero &&
                !tank.beingControlledByTriggerAction && !tank.IsIncapacitated() && (float)stun.GetValue(tank) <= 0f &&
                (tank.enemyAI == null || tank.enemyAI.enabled && Owner(tank) == Owner(tank.enemyAI));
        }

        internal static bool Owns(Tank tank) { return tank.IsMine && (tank.enemyAI == null || tank.enemyAI.IsMine); }

        // The owner publishes observed positions; native host spawning may consume the mirror.
        internal static void Publish(Tank tank, VehicleObservation memory)
        { global::Networking.Networking.RPC<NID, int, Vector3>(PID.TargetOthers, new RpcSignature<NID, int, Vector3>(Receive), tank.Nid, memory.Player, memory.Position, false); }

        [AllowedRPC]
        private static void Receive(NID id, int player, Vector3 point)
        {
            if (Connect.IsOffline || id.Sid != Connect.SessionID || RPCController.CurrentRPC == null) return;
            Tank tank = Registry.GetObject(id) as Tank;
            if (tank != null) Accept(tank, RPCController.LastSender, player, point);
        }
        internal static bool Accept(Tank tank, PID sender, int player, Vector3 point)
        {
            if (!Applicable(tank) || tank.IsMine || sender == null || sender != Owner(tank) || player < -1 || player > 3 ||
                float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsInfinity(point.x) || float.IsInfinity(point.y) ||
                point.x < 0f || point.y < 0f || point.x > Map.Width * 16f || point.y > Map.Height * 16f || point.z != 0f) return false;
            VehicleObservation memory = VehicleController.ReceivedObservation(tank);
            memory.Owner = tank.Owner; memory.Player = player; memory.Position = point; memory.SeenAt = Time.time;
            Received++; return true;
        }

        private static bool ClearBody(Tank tank, float x, float y, float halfWidth, float height)
        {
            foreach (Collider collider in Physics.OverlapBox(new Vector3(x, y + height * 0.5f + 2f, 0f), new Vector3(halfWidth, height * 0.5f, 2f), Quaternion.identity, Map.groundLayer | Map.fragileLayer))
                if (!collider.transform.IsChildOf(tank.transform)) return false;
            return true;
        }
        // Include physical child colliders, rather than the small inherited Tank.width alone.
        internal static bool SafeDrive(Tank tank, float destination)
        {
            float width = tank.widthAgainstTerrain, height = tank.height;
            foreach (Collider collider in tank.GetComponentsInChildren<Collider>())
                if (collider.enabled && !collider.isTrigger)
                { width = Mathf.Max(width, Mathf.Abs(collider.bounds.min.x - tank.X), Mathf.Abs(collider.bounds.max.x - tank.X)); height = Mathf.Max(height, collider.bounds.max.y - tank.Y); }
            float low = Mathf.Min(tank.X, destination), high = Mathf.Max(tank.X, destination);
            if (low - width < 8f || high + width > Map.Width * 16f - 8f || tank.Y < 8f || tank.Y + height >= Map.Height * 16f) return false;
            int steps = Mathf.Max(1, Mathf.CeilToInt((high - low) / 4f));
            for (int i = 0; i <= steps; i++)
                if (!ClearBody(tank, Mathf.Lerp(low, high, (float)i / steps), tank.Y, width, height)) return false;
            for (float x = low - width; x <= high + width; x += 4f)
            {
                RaycastHit hit;
                if (!Physics.Raycast(new Vector3(x, tank.Y + 3f, 0f), Vector3.down, out hit, 6f, Map.groundLayer) || hit.collider.transform.IsChildOf(tank.transform)) return false;
            }
            return true;
        }
        internal static bool ExitClear(Tank tank, float first, float last, float extraRightClearance)
        {
            float low = Mathf.Min(first, last), high = Mathf.Max(first, last);
            if (low < 8f || high + extraRightClearance > Map.Width * 16f - 8f) return false;
            for (float x = low; x <= high; x += 8f)
                if (!ClearBody(tank, x, tank.Y + 24f, 6f, 20f)) return false;
            return true;
        }

        private static bool Deployable(Tank tank, VehicleObservation memory)
        {
            float dx = memory.Position.x - tank.X;
            return memory.Visible && dx >= 40f && dx <= 176f && Mathf.Abs(memory.Position.y - tank.Y) <= 64f && SafeDrive(tank, tank.X) &&
                ExitClear(tank, tank.X + 8f, tank.X + 72f, 0f);
        }
        private static bool Committed(MookTruck tank)
        {
            return (int)count.GetValue(tank) > 0 || tank.enemyAI.actionQueue.Count > 0 && tank.enemyAI.actionQueue[0].type == EnemyActionType.Fire;
        }
        internal static bool TruckStop(MookTruckPolyAI ai)
        {
            MookTruck tank = ai.GetComponent<MookTruck>();
            if (!Applicable(tank) || !Owns(tank) || !Plugin.Settings.Has(tank, Enhancement.Deployment) || Committed(tank)) return true;
            VehicleObservation memory = VehicleController.Observe(tank);
            if (ai.actionQueue.Count > 0 && ai.actionQueue[0].type == EnemyActionType.Move && Deployable(tank, memory))
            {
                ai.ClearActionQueue(true); seen.SetValue(ai, memory.Player); ai.SetMentalState(MentalState.Alerted);
                ai.AddAction(EnemyActionType.Fire, 1E+12f); memory.Planned = true; Plans++;
                if (ai is MookDumpTruckAI) passed.SetValue(ai, true);
            }
            return false; // A range-only nearby check cannot stop for an unseen hero.
        }
        internal static bool TruckThink(MookTruckPolyAI ai)
        {
            MookTruck tank = ai.GetComponent<MookTruck>();
            if (!Applicable(tank) || !Owns(tank) || Committed(tank)) return true;
            VehicleObservation memory = VehicleController.Observe(tank);
            if (!memory.Visible || memory.Planned) return true;
            bool deploy = Plugin.Settings.Has(tank, Enhancement.Deployment);
            bool deployable = Deployable(tank, memory);
            if (deployable && !deploy) return true;
            bool dump = ai is MookDumpTruckAI;
            if (dump && (bool)moved.GetValue(ai)) return true;
            float destination = Mathf.Max(tank.X - (dump ? (float)maxDistance.GetValue(ai) : 160f), memory.Position.x - 80f);
            destination = Mathf.Min(tank.X, Map.GetCollumn(destination) * 16f);
            if (!deployable && (!Plugin.Settings.Has(tank, Enhancement.Pursuit) || destination >= tank.X - 8f || !SafeDrive(tank, destination) ||
                !ExitClear(tank, destination + 8f, destination + 72f, 8f))) return true;
            ai.ClearActionQueue(true); seen.SetValue(ai, memory.Player); ai.SetMentalState(MentalState.Alerted);
            if (!deployable)
            {
                ai.AddAction(EnemyActionType.Move, Map.GetGridPoint(destination, tank.Y));
                if (dump) moved.SetValue(ai, true); // Set after native AddAction's one-drive gate.
            }
            if (deploy) ai.AddAction(EnemyActionType.Fire, 1E+12f);
            memory.Planned = deploy; Plans++; return false;
        }
        internal static bool BikeInput(MookMotorBikePolyAI ai, ref bool left, ref bool right, ref bool fire)
        {
            MookMotorBike bike = ai.GetComponent<MookMotorBike>();
            if (!Applicable(bike) || !Owns(bike) || (bool)spawned.GetValue(bike) || !bike.IsOnGround() || Mathf.Abs(bike.yI) > 1f ||
                Controller.PreferNativeNPC(ai, bike, false, Vector2.zero)) return true;
            VehicleObservation memory = VehicleController.Observe(bike);
            bool pursue = Plugin.Settings.Has(bike, Enhancement.Pursuit), attack = Plugin.Settings.Has(bike, Enhancement.Attack);
            if (pursue) { right = false; left = false; }
            if (attack) fire = false;
            bool rolling = Mathf.Abs(bike.xI) > 1f;
            if (memory.Player < 0) { if (pursue) left = rolling; return false; }
            float dx = memory.Position.x - bike.X;
            // Native vehicle has no braking input: validate the whole approach before starting.
            if (pursue && (rolling || dx < -16f && SafeDrive(bike, Mathf.Min(bike.X, memory.Position.x + ai.attackXRange))))
            { left = true; ai.SetMentalState(MentalState.Alerted); }
            Vector3 intercept = memory.Position + (memory.Visible && Plugin.Settings.Has(bike, Enhancement.AttackPrediction) ? Vector3.ClampMagnitude(memory.Velocity * 0.2f, Plugin.Settings.Value(bike, Enhancement.AttackPrediction)) : Vector3.zero);
            float reach = ai.attackXRange + (bike.nuclearBombSprite != null ? 12f : 16f);
            if (attack && memory.Visible && Mathf.Abs(intercept.y - bike.Y) <= 32f && intercept.x <= bike.X + 8f && bike.X - intercept.x <= reach)
                fire = true;
            return false;
        }
        internal static int DrillDirection(int native, DrillCarrier tank)
        {
            if (!Connect.IsHost || !Applicable(tank) || !Plugin.Settings.Has(tank, Enhancement.ThrowDirection) || !(bool)chucking.GetValue(tank)) return native;
            VehicleObservation memory = VehicleController.Observe(tank);
            if (memory == null || memory.Player < 0 || Time.time - memory.SeenAt > Plugin.Settings.Value(tank, Enhancement.Memory)) return native;
            int direction = memory.Position.x < tank.X ? -1 : 1;
            if (!ExitClear(tank, tank.X + direction * 8f, tank.X + direction * 72f, 0f)) return native;
            Plans++; return direction;
        }
        internal static void Tick(Tank tank) { if (Exact(tank)) VehicleController.Observe(tank); }
    }

    [HarmonyPatch(typeof(Tank), "Update")]
    internal static class ObserveTransports { private static void Postfix(Tank __instance) { TransportController.Tick(__instance); } }
    [HarmonyPatch]
    internal static class TransportStopOpportunity
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new MethodBase[] {
                AccessTools.Method(typeof(MookTruckPolyAI), "StopForNearbyPlayer", null, null),
                AccessTools.Method(typeof(MookDumpTruckAI), "StopForNearbyPlayer", null, null)
            };
        }
        private static bool Prefix(MookTruckPolyAI __instance) { return TransportController.TruckStop(__instance); }
    }
    [HarmonyPatch]
    internal static class TransportParkingOpportunity
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new MethodBase[] {
                AccessTools.Method(typeof(MookTruckPolyAI), "LookForEnemy", null, null),
                AccessTools.Method(typeof(MookTruckPolyAI), "DoAlertedThink", null, null),
                AccessTools.Method(typeof(MookDumpTruckAI), "LookForEnemy", null, null),
                AccessTools.Method(typeof(MookDumpTruckAI), "DoAlertedThink", null, null)
            };
        }
        private static bool Prefix(MookTruckPolyAI __instance) { return TransportController.TruckThink(__instance); }
    }
    [HarmonyPatch(typeof(MookMotorBikePolyAI), "GetInput")]
    internal static class TransportBikeOpportunity
    {
        private static void Postfix(MookMotorBikePolyAI __instance, ref bool left, ref bool right, ref bool fire)
        {
            TransportController.BikeInput(__instance, ref left, ref right, ref fire);
        }
    }
    [HarmonyPatch(typeof(DrillCarrier), "FireWeapon")]
    internal static class TransportDrillOpportunity
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                // Native local 0 is the already obstacle-adjusted throw direction, immediately before the sound/spawn.
                if (instruction.operand is FieldInfo && ((FieldInfo)instruction.operand).Name == "throwSound")
                {
                    // The stack already contains the sound receiver and this; keep it intact.
                    yield return new CodeInstruction(OpCodes.Ldloc_0, null);
                    yield return new CodeInstruction(OpCodes.Ldarg_0, null);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(TransportController), "DrillDirection", null, null));
                    yield return new CodeInstruction(OpCodes.Stloc_0, null);
                }
                yield return instruction;
            }
        }
    }
}
