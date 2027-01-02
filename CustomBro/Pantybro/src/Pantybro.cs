using BroMakerLib;
using BroMakerLib.CustomObjects.Bros;
using UnityEngine;

[assembly: System.Reflection.AssemblyVersion("0.1.0.0")]

namespace PantybroMod
{
    [HeroPreset("Pantybro", HeroType.BroHard)]
    public sealed partial class Pantybro : CustomHero
    {
        private const int PrimaryDamage = 4;
        private const float PrimaryLifetime = 0.33f;
        private ArsenalArt art;
        private float shotAge = 1f;
        private bool leftGun;

        protected override void Awake()
        {
            SoundHolderVoiceType = SoundHolderVoiceTypes.Female;
            base.Awake();
            if (!enabled) return;
            useNewFrames = useDashFrames = useNewDuckingFrames = true;
            useNewThrowingFrames = useNewHighFivingFrames = useNewKnifingFrames = true;
            useNewKnifeClimbingFrames = useNewLedgeGrappleFrames = true;
            useNewLadderClimbingFrames = HeroController.GetHeroPrefab(HeroType.BroHard).useNewLadderClimbingFrames;
            useLadderClimbingTransition = false;
            useNewPushingFrames = canAirdash = false;
            canChimneyFlip = doRollOnLand = hasNewAirFlexFrames = true;
            RefreshBody();
        }

        protected override void Start()
        {
            base.Start();
            if (!enabled) return;
            meleeType = currentMeleeType = MeleeType.Knife;
            RefreshBody();
            art = new ArsenalArt(this);
        }

        protected override void Update()
        {
            // TestMod freezes native callbacks, while this mod callback can still run with stale t.
            // timeScale also covers the frame where pausing begins, before deltaTime reaches zero.
            if (Time.timeScale <= 0f || Time.deltaTime <= 0f) return;
            RestoreBody();
            base.Update();
            if (!enabled || art == null || health <= 0) return;
            ShowFiringPose();
            SyncArms();
            StepArsenal();
            art.Step(t);
        }

        protected override void SetDeltaTime()
        {
            base.SetDeltaTime();
            shotAge += t;
        }

        protected override void SetHighFiveBoostDeltaTime()
        {
            base.SetHighFiveBoostDeltaTime();
            shotAge += t;
        }

        // Native StartFiring primes fireCounter on a new press. Limit rapid tapping to 11/s.
        protected override void StartFiring()
        {
            if (shotAge >= 0.09f) base.StartFiring();
        }

        protected override void UseFire()
        {
            if (art == null || doingMelee || throwingHeldObject || IsIncapacitated()) return;
            leftGun = !leftGun;
            shotAge = 0f;
            float side = Mathf.Sign(transform.localScale.x);
            float x = X + (HasGrip ? 9f : leftGun ? 5f : 12f) * side;
            float y = Y + (ducking ? 5.5f : 8.5f);
            ShootBullet(projectile, new Vector2(x, y), new Vector2(side * 465f, Random.Range(-8f, 8f)), PrimaryDamage, PrimaryLifetime);
            PlayAttackSound();
            Map.DisturbWildLife(X, Y, 80f, playerNum);
            TriggerBroFireEvent();
            FireCompanions();
        }

        private void ShootBullet(Projectile prefab, Vector2 origin, Vector2 velocity)
        {
            ShootBullet(prefab, origin, velocity, prefab.damage, prefab.life);
        }

        private void ShootBullet(Projectile prefab, Vector2 origin, Vector2 velocity, int damage, float lifetime)
        {
            if (!IsMine) return;
            Projectile shot = (Projectile)Instantiate(prefab, new Vector3(origin.x, origin.y, 0f), Quaternion.identity);
            // Fire checks the muzzle for targets, so configure this instance before that first hit.
            shot.SetDamage(damage);
            shot.life = lifetime;
            shot.Fire(origin.x, origin.y, velocity.x, velocity.y, 0f, playerNum, this);
        }

        protected override void RunKnifeMeleeMovement()
        {
            // Wall contact resets the shared animation frame. End a blocked ground dash
            // before it can keep resetting the melee windup and suppress falling forever.
            if (dashingMelee && actionState == ActionState.Jumping &&
                ((left && canTouchLeftWalls) || (right && canTouchRightWalls)))
            {
                CancelMelee();
                return;
            }
            base.RunKnifeMeleeMovement();
        }

        protected override void PerformKnifeMeleeAttack(bool terrain, bool missSound)
        {
            if (!IsMine || meleeHasHit) return;
            bool hitProp;
            float side = Mathf.Sign(transform.localScale.x);
            Map.DamageDoodads(3, DamageType.Knifed, X + 4f * side, Y, 0f, 0f, 6f, playerNum, out hitProp, null);
            KickDoors(24f);
            // Native selection prioritizes living targets, then sends a non-gibbing knife hit to corpses.
            Unit victim = Map.HitClosestUnit(this, playerNum, 4, DamageType.Knifed, 14f, 24f,
                X + side * 8f, Y + 8f, side * 200f, 500f, true, false, true, false, true);
            if (victim != null)
            {
                meleeHasHit = true;
                sound.PlaySoundEffectAt(soundHolder.meleeHitSound, 1f, transform.position, 1f, true, false, false, 0f);
            }
            else if (missSound)
                sound.PlaySoundEffectAt(soundHolder.missSounds, 0.3f, transform.position, 1f, true, false, false, 0f);
            meleeChosenUnit = null;
            if (terrain && TryMeleeTerrain(0, 2)) meleeHasHit = true;
            if (terrain) TriggerBroMeleeEvent();
        }

        public override void YouKilledMe(Unit unit)
        {
            base.YouKilledMe(unit);
            if (art == null || health <= 0) return;
            Weapon kind;
            if (IsMine && unit.playerNum < 0 && GameModeController.DoesPlayerNumDamage(playerNum, unit.playerNum) &&
                TryWeapon(unit, out kind))
                pendingRewards.Enqueue(new KillReward { kind = kind, origin = new Vector2(unit.X, unit.Y + 8f) });
            if (Random.value > 0.3f) return;
            Vector2 point = new Vector2(unit.X, unit.Y + unit.height);
            art.Float(7, point, 0.58f);
            art.Float(8, point + new Vector2(5f, -6f), 0.48f);
        }

        public override void Death(float forceX, float forceY, DamageObject damage)
        {
            ClearArsenal();
            base.Death(forceX, forceY, damage);
        }

        public override void StartPilotingUnit(Unit unit)
        {
            ClearArsenal();
            base.StartPilotingUnit(unit);
        }

        protected override void OnDestroy()
        {
            ClearArsenal();
            if (art != null) art.Dispose();
            base.OnDestroy();
            if (artwork != null)
                foreach (Material owned in artwork) Destroy(owned, 10f);
        }
    }
}
