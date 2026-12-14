using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal struct CR666FireInput
    {
        internal bool Left, Right, Fire;
    }

    [HarmonyPatch(typeof(DolfLundgrenAI), "GetInput")]
    internal static class CR666MobileFireInput
    {
        private static readonly FieldInfo UsingSpecial = AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial");
        private static readonly FieldInfo UsingSpecial2 = AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial2");
        private static readonly FieldInfo UsingSpecial3 = AccessTools.Field(typeof(TestVanDammeAnim), "usingSpecial3");

        private static void Prefix(bool left, bool right, bool fire, out CR666FireInput __state)
        { __state = new CR666FireInput { Left = left, Right = right, Fire = fire }; }

        private static void Postfix(DolfLundgrenAI __instance, ref bool left, ref bool right, ref bool fire,
            bool special1, bool special2, bool special3, CR666FireInput __state)
        {
            DolphLundrenSoldier body = __instance.GetComponent<DolphLundrenSoldier>();
            if (!BossController.Applicable(body) || !BossController.Matching(body, false) || !__instance.enabled ||
                !Plugin.Settings.Has(body, Enhancement.Attack) || !Plugin.Settings.Has(body, Enhancement.Pursuit) ||
                __instance.actionQueue.Count == 0 || __instance.actionQueue[0].type != EnemyActionType.Fire ||
                special1 || special2 || special3 || Special(body)) return;

            if (!BossController.Owns(body))
            { left = __state.Left; right = __state.Right; fire = __state.Fire; return; }

            if (!body.IsOnGround()) return;
            BossObservation memory = BossController.Observe(body);
            if (memory == null || memory.Npc || memory.Player < 0 || !memory.Visible) return;

            float dx = memory.Aim.x - body.X;
            int direction = 0;
            if (Mathf.Abs(dx) < 176f) direction = dx == 0f ? -(int)Mathf.Sign(body.transform.localScale.x) : -(int)Mathf.Sign(dx);
            else if (Mathf.Abs(dx) > 256f && Mathf.Abs(memory.Aim.y - body.Y) < 48f) direction = (int)Mathf.Sign(dx);
            if (direction == 0) return;

            float reach = Mathf.Max(16f, body.speed * MovementSpeedController.Multiplier(body) * 0.15f);
            if (!SafeStep(body, direction, reach)) return;
            left = direction < 0; right = direction > 0; fire = true;
        }

        internal static bool Special(DolphLundrenSoldier body)
        { return (bool)UsingSpecial.GetValue(body) || (bool)UsingSpecial2.GetValue(body) || (bool)UsingSpecial3.GetValue(body); }

        private static bool SafeStep(DolphLundrenSoldier body, int direction, float distance)
        {
            Vector3 start = new Vector3(body.X, body.Y, 0f);
            Vector3 end = start + Vector3.right * direction * distance;
            Bounds bounds = BossController.BodyBounds(body);
            if (!Supported(body, start) || !BossController.Segment(body, start, end, bounds)) return false;

            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / 8f));
            for (int i = 1; i <= steps; i++)
                if (!Supported(body, Vector3.Lerp(start, end, (float)i / steps))) return false;
            return true;
        }

        private static bool Supported(DolphLundrenSoldier body, Vector3 point)
        {
            if (point.x - body.width < 0f || point.x + body.width > Map.Width * 16f || point.y <= 0f) return false;
            for (int side = -1; side <= 1; side++)
            {
                RaycastHit hit;
                if (!Physics.Raycast(point + new Vector3(side * body.width, 6f, 0f), Vector3.down,
                    out hit, 14f, Map.groundLayer) || hit.collider.transform.IsChildOf(body.transform) || hit.normal.y < 0.5f) return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(DolphLundrenSoldier), "FireWeapon")]
    internal static class CR666MovingMuzzle
    {
        private static void Prefix(DolphLundrenSoldier __instance, ref float x, ref float y)
        {
            if (!BossController.Applicable(__instance) || !Plugin.Settings.Has(__instance, Enhancement.Attack)) return;
            Vector3 muzzle = __instance.gunSprite.transform.TransformPoint(new Vector3(17f, 18f, 0f));
            x = muzzle.x; y = muzzle.y;
        }
    }

    [HarmonyPatch(typeof(TestVanDammeAnim), "CheckFacingDirection")]
    internal static class CR666MobileFireAim
    {
        private static void Postfix(TestVanDammeAnim __instance)
        {
            DolphLundrenSoldier body = __instance as DolphLundrenSoldier;
            if (body == null || !body.fire || !Plugin.Settings.Has(body, Enhancement.Attack) ||
                CR666MobileFireInput.Special(body)) return;
            DolfLundgrenAI ai = body.GetComponent<DolfLundgrenAI>();
            if (ai.actionQueue.Count == 0 || ai.actionQueue[0].type != EnemyActionType.Fire) return;

            BossObservation memory;
            if (BossController.Observations.TryGetValue(body, out memory) && !memory.Npc && memory.Player >= 0 &&
                (memory.Visible || !body.IsMine))
                body.ForceFaceDirection(memory.Aim.x >= body.X ? 1 : -1);
        }
    }
}
