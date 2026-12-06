using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace MichaelBroMod
{
    // Adapted from Aquabro's receiver routing. Damage still enters through
    // the original collider, so native armour and phase rules remain in force.
    internal sealed class CollisionDamageTarget
    {
        internal readonly Collider Contact;
        internal readonly object Key;
        internal Unit UnitTarget { get { return Key as Unit; } }
        private readonly GameObject receiver;
        private readonly bool open;
        private readonly List<DamageRelay> relays;
        private readonly DamageType damageType;
        private static readonly Dictionary<Type, bool> handlers = new Dictionary<Type, bool>();
        private static readonly FieldInfo destroyed = PrivateField(typeof(DamageRelay), "isDestroyed");
        private static readonly FieldInfo slugDead = PrivateField(typeof(BossSlugFace), "isDead");
        private static readonly FieldInfo headDead = PrivateField(typeof(BossSatanFloatingHead), "isDead");
        private static readonly FieldInfo armDead = PrivateField(typeof(BossSatanArm), "isDead");

        private static FieldInfo PrivateField(Type type, string name)
        { return type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic); }
        private static bool Flag(FieldInfo field, object target)
        { return field != null && (bool)field.GetValue(target); }

        private CollisionDamageTarget(Collider contact, object key, GameObject receiver,
            bool open, List<DamageRelay> relays, DamageType type)
        { Contact = contact; Key = key; this.receiver = receiver; this.open = open; this.relays = relays; damageType = type; }

        internal static bool Active(Collider contact)
        { return contact != null && contact.enabled && contact.gameObject.activeInHierarchy; }

        private static bool RelayOpen(DamageRelay relay)
        {
            return !Flag(destroyed, relay) && !Active(relay.ignoreDamageWhileColliderActive) &&
                !Active(relay.ignoreDamageWhileOtherColliderActive);
        }

        internal static CollisionDamageTarget Find(Collider contact, DamageType type)
        {
            if (!Active(contact) || contact.isTrigger) return null;
            GameObject receiver = contact.gameObject;
            List<DamageRelay> relays = new List<DamageRelay>();
            HashSet<GameObject> visited = new HashSet<GameObject>();
            object key = null;
            bool open = true;
            while (receiver != null)
            {
                DamageRelay relay = receiver.GetComponent<DamageRelay>();
                if (relay == null) break;
                if (!visited.Add(receiver)) return null;
                relays.Add(relay);
                open &= RelayOpen(relay);
                if (type != relay.immunity)
                {
                    if (relay.unit != null) { key = relay.unit; receiver = relay.unit.gameObject; break; }
                    if (relay.doodad != null) return null; // scenery has its own pass
                    if (relay.bossWeapon != null) { key = relay.bossWeapon; receiver = relay.bossWeapon.gameObject; break; }
                }
                if (relay.damageGameObject == null)
                {
                    if (relay.unit != null) { key = relay.unit; receiver = relay.unit.gameObject; }
                    else if (relay.bossWeapon != null) { key = relay.bossWeapon; receiver = relay.bossWeapon.gameObject; }
                    else return null;
                    open = false;
                    break;
                }
                receiver = relay.damageGameObject;
            }
            if (receiver == null) return null;
            if (key == null) key = receiver.GetComponent<SawBlade>();
            if (key == null) key = receiver.GetComponent<BossPiece>();
            if (key == null) key = receiver.GetComponent<BossBlockPiece>();
            if (key == null) key = receiver.GetComponent<BossBlockWeapon>();
            if (key == null) key = receiver.GetComponent<BossSlugFace>();
            if (key == null) key = receiver.GetComponent<BossSatanFloatingHead>();
            if (key == null) key = receiver.GetComponent<BossSatanArm>();
            if (key == null && receiver.GetComponent<Unit>() != null)
            {
                if (relays.Count == 0) return null; // native body geometry owns direct Units
                key = receiver.GetComponent<Unit>();
            }
            if (key == null && (receiver.GetComponent<Block>() != null || receiver.GetComponent<Doodad>() != null)) return null;
            if (key == null && HasDamageHandler(receiver)) key = receiver;
            return key == null ? null : new CollisionDamageTarget(contact, key, receiver, open, relays, type);
        }

        private static bool HasDamageHandler(GameObject receiver)
        {
            foreach (object component in receiver.GetComponents(typeof(MonoBehaviour)))
            {
                if (component == null) continue;
                Type type = component.GetType();
                bool handles;
                if (!handlers.TryGetValue(type, out handles))
                {
                    handles = false;
                    for (Type declaring = type; declaring != null && !handles; declaring = declaring.BaseType)
                        handles = declaring.GetMethod("Damage", BindingFlags.Instance | BindingFlags.Public |
                            BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null,
                            new Type[] { typeof(DamageObject) }, null) != null;
                    handlers[type] = handles;
                }
                if (handles) return true;
            }
            return false;
        }

        internal bool CanDamage(int playerNum, DamageType type)
        {
            if (!open || !Active(Contact) || receiver == null || !receiver.activeInHierarchy) return false;
            foreach (DamageRelay relay in relays) if (!RelayOpen(relay)) return false;
            Unit unit = UnitTarget;
            if (unit != null) return !unit.destroyed && !unit.invulnerable && unit.gameObject.activeInHierarchy &&
                GameModeController.DoesPlayerNumDamage(playerNum, unit.playerNum);
            SawBlade saw = Key as SawBlade;
            if (saw != null) return !saw.hidden && (!saw.IsDetached() || saw.invulnerabilityTime < 0f) &&
                (playerNum >= 0 ? !saw.immuneToHeroDamage : saw.CanBeDamagedByMooks);
            BossPiece piece = Key as BossPiece;
            if (piece != null) return piece.health > 0 && !piece.immortal &&
                GameModeController.DoesPlayerNumDamage(playerNum, piece.playerNum);
            BossBlockPiece block = Key as BossBlockPiece;
            if (block != null) return !block.IsDead && block.BossBlockHealth > 0 && block.damageTypeImmunity != type &&
                (block.ignoreDamageWhileOtherPieceAlive == null || block.ignoreDamageWhileOtherPieceAlive.BossBlockHealth <= 0);
            BossBlockWeapon weapon = Key as BossBlockWeapon;
            if (weapon != null) return weapon.health > 0 && !weapon.indestructible;
            BossSlugFace slug = Key as BossSlugFace;
            if (slug != null) return slug.health > 0 && !Flag(slugDead, slug);
            BossSatanFloatingHead head = Key as BossSatanFloatingHead;
            if (head != null) return head.health > 0 && !Flag(headDead, head) && type != DamageType.Unholy;
            BossSatanArm arm = Key as BossSatanArm;
            if (arm != null) return arm.health > 0 && !Flag(armDead, arm) && type != DamageType.Unholy;
            return true; // unknown Damage handlers retain their native private gates
        }

        internal bool Owns(Collider contact)
        {
            if (contact == Contact || contact.gameObject == receiver || contact.transform.IsChildOf(receiver.transform)) return true;
            CollisionDamageTarget other = Find(contact, damageType);
            return other != null && other.Key == Key;
        }

        internal void ExcludeBodies(HashSet<Unit> units)
        {
            foreach (DamageRelay relay in relays) if (relay.unit != null) units.Add(relay.unit);
            if (UnitTarget != null) units.Add(UnitTarget);
        }

        internal static bool AlreadyHit(object key, HashSet<object> hits)
        {
            if (hits.Contains(key)) return true;
            BossPiece piece = key as BossPiece;
            if (piece != null && piece.connectedPieces != null)
                foreach (BossPiece connected in piece.connectedPieces)
                    if (connected != null && hits.Contains(connected)) return true;
            return false;
        }

        internal static void Register(object key, HashSet<object> hits)
        {
            hits.Add(key);
            BossPiece piece = key as BossPiece;
            if (piece != null && piece.connectedPieces != null)
                foreach (BossPiece connected in piece.connectedPieces) if (connected != null) hits.Add(connected);
        }
    }
}
