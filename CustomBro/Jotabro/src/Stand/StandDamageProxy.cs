using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace JotabroMod
{
    // Native projectiles, melee and explosions test Map.units, not sprite meshes.
    public sealed class StandDamageProxy : Unit
    {
        internal Jotabro OwnerCharacter;
        private bool registered;

        internal void Bind(Jotabro owner)
        {
            OwnerCharacter = owner;
            isHero = true;
            playerNum = owner.playerNum;
            width = owner.width;
            height = owner.height;
        }

        public override bool invulnerable
        {
            get { return !registered || OwnerCharacter == null || OwnerCharacter.health <= 0 || OwnerCharacter.invulnerable; }
            set { }
        }

        internal void Refresh(bool visible)
        {
            bool active = visible && OwnerCharacter != null && OwnerCharacter.health > 0 &&
                OwnerCharacter.gameObject.activeInHierarchy;
            health = active ? OwnerCharacter.health : 0;
            X = transform.position.x;
            Y = transform.position.y - 8f;
            if (active == registered) return;
            if (active) Map.RegisterUnit(this, false);
            else if (Map.units != null) Map.RemoveUnit(this);
            registered = active;
        }

        public override void Damage(int damage, DamageType type, float xI, float yI,
            int direction, MonoBehaviour sender, float hitX, float hitY)
        {
            if (!invulnerable && health > 0)
                Map.KnockAndDamageUnit(sender, OwnerCharacter, damage, type, xI, yI, direction, false, hitX, hitY, false);
        }

        public override void BurnInternal(int damage, int direction)
        {
            if (!invulnerable && health > 0) OwnerCharacter.BurnInternal(damage, direction);
        }

        private void Update()
        {
            if (invulnerable || !OwnerCharacter.IsMine || OwnerCharacter.hasBeenCoverInAcid ||
                PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f ||
                !TimeStopController.CanMove(OwnerCharacter)) return;
            // Acid pools are checked by TestVanDammeAnim.CheckForTraps rather
            // than Map.HitUnits. Use the same contact point and fullness rule.
            DoodadAcidPool acid = Map.GetNearestAcid(X, Y + 8f, 2f);
            if (acid != null && acid.fullness > 0.2f)
                Damage(0, DamageType.Acid, 0f, 0f, 0, acid, X, Y + 8f);
        }

        protected override void OnDestroy()
        {
            if (registered && Map.units != null) Map.RemoveUnit(this);
            // This local hit region has no network identity of its own.
        }

        internal static void Install(Harmony harmony)
        {
            HarmonyMethod redirect = new HarmonyMethod(typeof(StandDamageProxy).GetMethod(
                "RedirectUnit", BindingFlags.Static | BindingFlags.NonPublic));
            // Redirect before policy selection and RPC construction: only the
            // real hero is a network target, never the locally created proxy.
            foreach (MethodInfo method in typeof(Map).GetMethods(BindingFlags.Public | BindingFlags.Static))
                if (method.Name == "KnockAndDamageUnit" || method.Name == "HeadShotUnit")
                    harmony.Patch(method, redirect, null, null, null);
            harmony.Patch(typeof(DamagePolicy).GetMethod("GetPolicyType", new System.Type[] { typeof(MonoBehaviour) }),
                new HarmonyMethod(typeof(StandDamageProxy).GetMethod("RedirectPolicy",
                    BindingFlags.Static | BindingFlags.NonPublic)), null, null, null);
        }

        internal static bool RedirectUnit(ref Unit unit)
        {
            StandDamageProxy proxy = unit as StandDamageProxy;
            if (proxy == null) return true;
            if (proxy.invulnerable || proxy.health <= 0) return false;
            unit = proxy.OwnerCharacter;
            return true;
        }

        internal static void RedirectPolicy(ref MonoBehaviour mono)
        {
            StandDamageProxy proxy = mono as StandDamageProxy;
            if (proxy != null) mono = proxy.OwnerCharacter;
        }
    }
}
