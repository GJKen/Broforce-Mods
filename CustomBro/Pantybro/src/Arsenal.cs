using System.Collections.Generic;
using Networking;
using UnityEngine;

namespace PantybroMod
{
    public sealed partial class Pantybro
    {
        private enum Weapon { Pistol, Gatling, Rocket, Grenade, Cannon, Shotgun }
        // Same order as the six guns in arsenal.png. The two borrowed guns have independent magazines.
        private static readonly int[] Magazine = { 18, 36, 4, 5, 6, 8 };
        private static readonly float[] Interval = { 0.18f, 0.065f, 0.85f, 0.70f, 0.54f, 0.48f };
        private const float TransformTime = 0.22f, VolleyTime = 4f, MergeTime = 0.22f;
        private readonly List<Gun> companions = new List<Gun>(2);
        private readonly Queue<KillReward> pendingRewards = new Queue<KillReward>();
        private readonly List<Gun> ring = new List<Gun>(8);
        private readonly List<LightBolt> bolts = new List<LightBolt>();
        private readonly Transform[] wings = new Transform[2];
        private float castAge;
        private Vector2 Center { get { return new Vector2(X, Y + 12f); } }

        private sealed class Gun
        {
            internal Weapon kind;
            internal Transform visual;
            internal Vector2 origin;
            internal float age, cooldown;
            internal int ammo;
        }

        private struct KillReward
        {
            internal Weapon kind;
            internal Vector2 origin;
        }

        private static bool TryWeapon(Unit unit, out Weapon kind)
        {
            kind = Weapon.Pistol;
            Mook mook = unit as Mook;
            if (mook == null || mook is MookHellBigGuy || mook is UndeadTrooper) return false;
            if (mook is MookBazooka || mook is MookJetpackBazooka) kind = Weapon.Rocket;
            else if (mook is MookSuicide || mook is MookGrenadier) kind = Weapon.Grenade;
            else if (mook is MookRiotShield) kind = Weapon.Cannon;
            else if (mook is MookBigGuyElite || mook is MookArmouredGuy) kind = Weapon.Gatling;
            else if (mook is MookBigGuy) kind = Weapon.Shotgun;
            else if (!(mook is MookTrooper || mook is ScoutMook || mook is MookGeneral)) return false;
            return true;
        }

        private Gun NewGun(Weapon kind, Vector2 origin)
        {
            return new Gun { kind = kind, origin = origin, ammo = Magazine[(int)kind],
                visual = art.Create((int)kind, origin) };
        }

        private void Borrow(Weapon kind, Vector2 origin)
        {
            AddCompanion((int)kind, origin.x, origin.y);
            if (!Connect.IsOffline)
                global::Networking.Networking.RPC<int,float,float>(PID.TargetOthers, true, false,
                    new RpcSignature<int,float,float>(AddCompanion), (int)kind, origin.x, origin.y);
        }

        [AllowedRPC]
        private void AddCompanion(int kind, float x, float y)
        {
            if (art == null || health <= 0 || kind < 0 || kind >= Magazine.Length) return;
            if (companions.Count == 2) DropGun(0);
            companions.Add(NewGun((Weapon)kind, new Vector2(x,y)));
        }

        private void DropGun(int slot)
        {
            Transform gun = companions[slot].visual;
            Destroy(gun.gameObject);
            companions.RemoveAt(slot);
        }

        protected override void PressSpecial()
        {
            if (!IsMine || art == null || health <= 0 || IsIncapacitated() || doingMelee ||
                hasBeenCoverInAcid || throwingHeldObject || ring.Count != 0) return;
            if (SpecialAmmo <= 0) { HeroController.FlashSpecialAmmo(playerNum); return; }
            // Keep the native grenade animation flag clear so the player can still run, shoot and knife.
            SpecialAmmo--;
            TriggerBroSpecialEvent();
            BeginArsenal();
            if (!Connect.IsOffline)
                global::Networking.Networking.RPC(PID.TargetOthers, new RpcSignature(BeginArsenal), false);
        }

        [AllowedRPC]
        private void BeginArsenal()
        {
            if (art == null || health <= 0 || ring.Count != 0) return;
            castAge = 0f;
            Vector2 center = Center;
            wings[0] = art.Create(9, center);
            wings[1] = art.Create(9, center);
            // Take up to eight nearest enemy uniforms. Bosses, dogs and friendly units never donate.
            List<Unit> donors = new List<Unit>();
            foreach (Unit unit in Map.units)
            {
                Weapon kind;
                if (!Enemy(unit) || !TryWeapon(unit, out kind) || (AimPoint(unit) - center).sqrMagnitude > 144f * 144f) continue;
                donors.Add(unit);
            }
            donors.Sort(delegate(Unit a, Unit b) {
                return (AimPoint(a)-center).sqrMagnitude.CompareTo((AimPoint(b)-center).sqrMagnitude);
            });
            foreach (Unit unit in donors)
            {
                Weapon kind;
                TryWeapon(unit, out kind);
                ring.Add(NewGun(kind, AimPoint(unit)));
                if (ring.Count == 8) break;
            }
            while (ring.Count < 4) ring.Add(NewGun(Weapon.Pistol, center));
            for (int i = 0; i < ring.Count; i++) ring[i].cooldown = TransformTime + i * 0.035f;
            EffectsController.CreateProjectilePopWhiteEffect(X, Y + 12f);
        }

        private bool Enemy(Unit unit)
        {
            return unit != null && unit != this && unit.health > 0 && !unit.invulnerable &&
                unit.gameObject.activeInHierarchy && unit.playerNum < 0 &&
                GameModeController.DoesPlayerNumDamage(playerNum, unit.playerNum);
        }

        private static Vector2 AimPoint(Unit unit)
        { return new Vector2(unit.X, unit.Y + unit.height * 0.5f + 3f); }

        private Vector2 Aim(Vector2 origin)
        {
            float best = 200f * 200f;
            Vector2 aim = new Vector2(Mathf.Sign(transform.localScale.x), 0f);
            foreach (Unit unit in Map.units)
            {
                if (!Enemy(unit)) continue;
                Vector2 delta = AimPoint(unit) - origin;
                float score = delta.sqrMagnitude;
                if (score < best && score > 1f && !Physics.Raycast(origin, delta, delta.magnitude * 0.85f, Map.groundLayer))
                {
                    best = score;
                    aim = delta.normalized;
                }
            }
            // Several bosses register damageable parts separately from Map.units.
            if (Map.targetableObjects != null)
                foreach (TargetableObject target in Map.targetableObjects)
                {
                    if (target == null || !target.IsBossTarget || !target.gameObject.activeInHierarchy ||
                        !GameModeController.DoesPlayerNumDamage(playerNum, target.playerNum)) continue;
                    Vector2 delta = new Vector2(target.X, target.Y) - origin;
                    if (delta.sqrMagnitude < best && delta.sqrMagnitude > 1f)
                    {
                        best = delta.sqrMagnitude;
                        aim = delta.normalized;
                    }
                }
            return aim;
        }

        private void FireCompanions()
        {
            for (int i = companions.Count - 1; i >= 0; i--)
            {
                Gun gun = companions[i];
                if (gun.cooldown > 0 || gun.age < TransformTime) continue;
                ShootGun(gun, Aim(gun.visual.position));
                if (--gun.ammo == 0) DropGun(i);
            }
        }

        private void ShootGun(Gun gun, Vector2 aim)
        {
            PointGun(gun, aim);
            gun.cooldown = Interval[(int)gun.kind];
            Vector2 muzzle = (Vector2)gun.visual.position + aim * 6f;
            art.Float(12, muzzle, 0.07f);
            switch (gun.kind)
            {
                case Weapon.Shotgun:
                    for (int i = -2; i <= 2; i++)
                        ShootBullet(HeroController.GetHeroPrefab(HeroType.BrodellWalker).projectile, muzzle,
                            Quaternion.Euler(0,0,i * 6f) * (Vector3)(aim * 340f));
                    break;
                case Weapon.Rocket:
                case Weapon.Grenade:
                    if (!IsMine) break;
                    bool rocket = gun.kind == Weapon.Rocket;
                    Projectile round = rocket ? ((Brommando)HeroController.GetHeroPrefab(HeroType.Brommando)).barageProjectile
                        : ((CherryBroling)HeroController.GetHeroPrefab(HeroType.CherryBroling)).rocketGrenade;
                    Vector2 speed = aim * (rocket ? 225f : 345f);
                    ProjectileController.SpawnProjectileOverNetwork(round, this, muzzle.x, muzzle.y,
                        speed.x, speed.y, false, playerNum, false, false, 0f);
                    break;
                case Weapon.Cannon:
                    bolts.Add(new LightBolt(this, art.Create(10, muzzle), aim, false));
                    break;
                default:
                    ShootBullet(projectile, muzzle, aim * 420f);
                    break;
            }
        }

        private void PositionGun(Gun gun, Vector2 destination, Vector2 aim)
        {
            gun.cooldown -= t;
            gun.age += t;
            float progress = Mathf.Clamp01(gun.age / TransformTime);
            Vector2 point = Vector2.Lerp(gun.origin, destination, progress);
            point.y += Mathf.Sin(progress * Mathf.PI) * 10f;
            gun.visual.position = new Vector3(point.x, point.y, transform.position.z - 2f);
            PointGun(gun, aim);
        }

        private static void PointGun(Gun gun, Vector2 aim)
        {
            float side = aim.x < 0f ? -1f : 1f;
            gun.visual.localScale = new Vector3(side, 1f, 1f);
            gun.visual.rotation = Quaternion.Euler(0,0,Mathf.Atan2(aim.y * side, Mathf.Abs(aim.x)) * Mathf.Rad2Deg);
        }

        private void StepArsenal()
        {
            float side = Mathf.Sign(transform.localScale.x);
            for (int i = 0; i < companions.Count; i++)
            {
                Gun gun = companions[i];
                Vector2 position = Center + new Vector2((-14f - i * 6f) * side, 6f + 10f * i + Mathf.Sin(gun.age * 5f));
                Vector2 aim = Aim(position);
                PositionGun(gun, position, aim);
                if (gun.kind == Weapon.Gatling && fire && !doingMelee && !IsIncapacitated() &&
                    gun.age >= TransformTime && gun.cooldown <= 0f)
                {
                    ShootGun(gun, aim);
                    if (--gun.ammo == 0) DropGun(i--);
                }
            }
            if (ring.Count > 0) StepVolley();
            for (int i = bolts.Count - 1; i >= 0; i--)
                if (!bolts[i].Advance(t))
                {
                    Destroy(bolts[i].visual.gameObject);
                    bolts.RemoveAt(i);
                }
            // Shots can kill during these loops. Apply rewards after firing and ammo consumption finish.
            while (pendingRewards.Count > 0)
            {
                KillReward reward = pendingRewards.Dequeue();
                Borrow(reward.kind, reward.origin);
            }
        }

        private void StepVolley()
        {
            castAge += t;
            float merge = Mathf.Clamp01((castAge - TransformTime - VolleyTime) / MergeTime);
            Vector2 center = Center;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                wings[i].position = new Vector3(center.x + side * 12f, center.y + 5f, transform.position.z + 1f);
                wings[i].localScale = new Vector3(side * 1.35f, 1.35f + 0.16f * Mathf.Sin(11f * castAge), 1f);
            }
            for (int i = 0; i < ring.Count; i++)
            {
                Gun gun = ring[i];
                float angle = castAge * 1.9f + 2f * Mathf.PI * i / ring.Count;
                Vector2 location = center + new Vector2(28f * Mathf.Cos(angle), 9f + 17f * Mathf.Sin(angle)) * (1f - merge);
                Vector2 aim = Aim(location);
                PositionGun(gun, location, aim);
                if (merge == 0f && gun.age >= TransformTime && gun.cooldown <= 0f)
                {
                    ShootGun(gun, aim);
                    gun.cooldown *= 1.6f;
                }
            }
            if (merge < 1f) return;
            EndVolley();
            bolts.Add(new LightBolt(this, art.Create(11, center), Aim(center), true));
            EffectsController.CreateProjectilePopWhiteEffect(center.x, center.y);
            PlayAttackSound();
        }

        private void EndVolley()
        {
            foreach (Gun gun in ring) if (gun.visual != null) Destroy(gun.visual.gameObject);
            ring.Clear();
            for (int i = 0; i < wings.Length; i++)
                if (wings[i] != null) { Destroy(wings[i].gameObject); wings[i] = null; }
        }

        private void ClearArsenal()
        {
            pendingRewards.Clear();
            EndVolley();
            foreach (Gun gun in companions) if (gun.visual != null) Destroy(gun.visual.gameObject);
            companions.Clear();
            foreach (LightBolt bolt in bolts) if (bolt.visual != null) Destroy(bolt.visual.gameObject);
            bolts.Clear();
            if (art != null) art.Clear();
            shotAge = 1f;
        }
    }
}
