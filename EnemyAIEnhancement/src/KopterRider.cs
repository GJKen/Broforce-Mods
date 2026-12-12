using System.Reflection;
using HarmonyLib;
using Networking;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal static partial class KopterController
    {
        private static readonly FieldInfo playerGround = AccessTools.Field(typeof(TestVanDammeAnim), "groundTransform");

        private static TestVanDammeAnim RoofPlayer(Mookopter body, Bounds bounds)
        {
            for (int i = 0; i < 4; i++)
            {
                if (!Targets.Available(body.playerNum, i)) continue;
                TestVanDammeAnim hero = HeroController.players[i].character;
                Transform support = hero.GetParentedToTransform();
                bool onBody = support != null && support.IsChildOf(body.transform);
                if ((onBody || support == null && Mathf.Abs(hero.yI - body.yI) < 40f) && RotorSurface(body, hero, 4f)) return hero;
            }
            return null;
        }

        private static Vector3 KeepDistanceForPlan(Mookopter body, Vector3 desired, Bounds bounds, KopterPlan plan)
        {
            float trigger = Plugin.Settings.KopterCloseRetreatDistance;
            if (trigger <= 0f || !Plugin.Settings.Has(body, Enhancement.Pursuit)) return desired;
            for (int i = 0; i < 4; i++)
            {
                if (!Targets.Available(body.playerNum, i)) continue;
                TestVanDammeAnim hero = HeroController.players[i].character;
                if (KopterController.PilotedVehicle(hero) != null || plan != null && plan.VehiclePlayer == i &&
                    KopterController.ShouldKeepVehicleTarget(plan.VehicleTarget, hero)) continue;
                float x = hero.X - body.X, y = hero.Y - body.Y;
                if (new Vector2(x, y).magnitude > trigger || !Sees(body, Position(hero))) continue;
                float away = Mathf.Abs(x) > 8f ? -Mathf.Sign(x) : -body.facingDirection;
                Vector3 retreat = Position(body) + new Vector3(away * 96f, Mathf.Clamp(-y * 0.5f, -32f, 32f), 0f);
                if (Clear(body, Position(body), retreat, bounds)) return retreat;
            }
            return desired;
        }

        private static BoxCollider RotorBlades(Mookopter body)
        {
            Rotors rotor = body.GetComponentInChildren<Rotors>();
            BoxCollider blades = rotor == null ? null : rotor.GetComponent<BoxCollider>();
            // Native blade volumes are triggers; only standing surfaces must be solid.
            return blades != null && blades.enabled && blades.gameObject.activeInHierarchy ? blades : null;
        }

        private static bool RotorContact(TestVanDammeAnim rider, Bounds blades)
        {
            return rider.X + 4f >= blades.min.x && rider.X - 4f <= blades.max.x &&
                rider.Y <= blades.max.y + 2f && rider.Y + rider.headHeight >= blades.min.y - 2f;
        }

        private static bool ApplyRotorTrap(Mookopter body, TestVanDammeAnim rider)
        {
            if (rider == null || !rider.IsMine || !RotorTrapZone(body, rider)) return false;
            Bounds blades = RotorBlades(body).bounds;
            if (RotorContact(rider, blades))
            {
                if (!rider.invulnerable)
                    Map.KnockAndDamageUnit(body, rider, rider.health + 20, DamageType.Crush,
                        body.xI, 0f, body.facingDirection, false, blades.center.x, blades.center.y, false);
                return true;
            }
            // Pull toward the blades, including downward for a rider above them.
            // Native character movement and collisions carry the player into contact.
            playerGround.SetValue(rider, null);
            rider.actionState = ActionState.Jumping;
            rider.xI = body.xI + Mathf.Clamp((blades.center.x - rider.X) * 8f, -100f, 100f);
            rider.yI = body.yI + Mathf.Clamp((blades.center.y - rider.Y - rider.headHeight * 0.5f) * 12f, -180f, 180f);
            return true;
        }

        private static void StartRotorTrap(Mookopter body, TestVanDammeAnim rider)
        {
            ApplyRotorTrap(body, rider);
            if (Connect.IsOffline || body.Nid.GameObjectID == 0 || rider.Nid.GameObjectID == 0) return;
            global::Networking.Networking.RPC<NID, NID>(PID.TargetOthers,
                new RpcSignature<NID, NID>(ReceiveRotorTrap), body.Nid, rider.Nid, false);
        }

        internal static void ContinueRotorTrap(Mookopter body, KopterPlan plan)
        {
            if (plan.Rider == null || Time.time >= plan.RotorTrapUntil || Time.time < plan.NextRotorPull) return;
            plan.NextRotorPull = Time.time + 0.05f;
            if (!RotorTrapZone(body, plan.Rider)) { plan.Rider = null; plan.RotorTrapUntil = 0f; return; }
            StartRotorTrap(body, plan.Rider);
        }

        private static bool RotorTrapZone(Mookopter body, TestVanDammeAnim rider)
        {
            BoxCollider blades = RotorBlades(body);
            return blades != null && rider != null && rider.enabled && rider.health > 0 &&
                (RotorContact(rider, blades.bounds) || RotorSurface(body, rider, 48f));
        }

        private static bool RotorSurface(Mookopter body, TestVanDammeAnim rider, float reach)
        {
            RaycastHit hit;
            // Match the native foot contact, using only active physical surfaces.
            // A nearer platform also blocks suction instead of pulling through it.
            return Physics.BoxCast(new Vector3(rider.X, rider.Y + 12f, 0f), new Vector3(4f, 4f, 1f), Vector3.down,
                out hit, Quaternion.identity, reach + 8f, Map.groundLayer | Map.fragileLayer | LayerMask.GetMask("Platform"), QueryTriggerInteraction.Ignore) &&
                hit.collider.transform.IsChildOf(body.transform) && hit.normal.y > 0.5f && rider.Y >= hit.point.y - 4f;
        }

        [AllowedRPC]
        private static void ReceiveRotorTrap(NID bodyId, NID riderId)
        {
            if (Connect.IsOffline || bodyId.Sid != Connect.SessionID || riderId.Sid != Connect.SessionID || RPCController.CurrentRPC == null) return;
            Mookopter body = Registry.GetObject(bodyId) as Mookopter;
            TestVanDammeAnim rider = Registry.GetObject(riderId) as TestVanDammeAnim;
            if (body == null || rider == null || body.Nid != bodyId || rider.Nid != riderId ||
                !BossController.Applicable(body) || !BossController.Matching(body, false) ||
                !BossController.OwnedBy(body, RPCController.LastSender) ||
                !Targets.Available(body.playerNum, rider.playerNum) ||
                !RotorTrapZone(body, rider)) return;
            ApplyRotorTrap(body, rider);
        }

        private static bool RiderPlan(Mookopter body, KopterPlan plan, Bounds bounds)
        {
            TestVanDammeAnim rider = RoofPlayer(body, bounds);
            if (rider != null && (rider != plan.Rider || Time.time >= plan.RotorTrapUntil))
            {
                plan.Rider = rider;
                plan.Route.Clear(); plan.Approaching = plan.Flanking = plan.Burst = false;
                plan.NextFlank = Time.time + 4f;
                plan.RotorTrapUntil = Time.time + 0.8f; plan.NextRotorPull = Time.time + 0.05f;
                StartRotorTrap(body, rider);
            }
            if (rider == null && (plan.Rider == null || !RotorTrapZone(body, plan.Rider)))
            { plan.Rider = null; plan.RotorTrapUntil = 0f; }
            return false;
        }

    }
}
