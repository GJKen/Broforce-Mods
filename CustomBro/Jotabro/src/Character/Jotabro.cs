using System.IO;
using System.Collections.Generic;
using BroMakerLib;
using BroMakerLib.Vanilla.Bros;
using Networking;
using UnityEngine;

namespace JotabroMod
{
    // NebroM keeps Neo's native fists, movement and BroMaker setup.
    [HeroPreset("Jotabro", HeroType.Nebro)]
    public partial class Jotabro : NebroM
    {
        public float releaseEffectSpeed = 1f;
        private bool specialCommitted;
        private AudioClip[] activationClips;
        private AudioClip activationEffectClip;
        private AudioClip releaseClip;
        private AudioClip manualEndClip;
        private int lastTimeStopActionFrame = -1;
        private AudioClip hitVoiceClip;
        private AudioClip[] spawnVoiceClips;
        private int spawnVoiceIndex = -1;
        private bool spawnVoicePlayed;
        private static readonly System.Random voiceRandom = new System.Random();
        private Material[] artworkMaterials;
        private StarPlatinum stand;
        internal StandPortrait Portrait { get; private set; }
        private StandVoice voice;
        private bool standBarrage;
        private Bounds lastPunch;
        private float punchThreatUntil;
        private readonly ZiplineAttackState ziplineAttack = new ZiplineAttackState();
        private readonly HashSet<object> punchHits = new HashSet<object>();
        private readonly HashSet<object> knifeHits = new HashSet<object>();

        protected override void Awake()
        {
            base.Awake();
            if (enabled)
            {
                // BroMaker does not copy these serialized prefab settings.
                // Use the native running/dash rows instead of legacy cells 0-3.
                var preset = HeroController.GetHeroPrefab(HeroType.Nebro);
                fireRate = preset.fireRate;
                useNewFrames = preset.useNewFrames;
                useDashFrames = preset.useDashFrames;
                doRollOnLand = true;
                canChimneyFlip = preset.canChimneyFlip;
                // These completed source rows replace the legacy pose reuse.
                useNewDuckingFrames = true;
                useNewThrowingFrames = true;
                useNewHighFivingFrames = true;
                useNewKnifingFrames = true;
                useNewKnifeClimbingFrames = true;
                useNewLedgeGrappleFrames = true;
                useNewPushingFrames = false;
                // Preserve Neo's ladder presentation; the alternative row is
                // a different two-handed animation, not a completion switch.
                useNewLadderClimbingFrames = preset.useNewLadderClimbingFrames;
                // Neo has no artwork in the ladder transition row.
                useLadderClimbingTransition = false;
                // Helicopter transport disables the hero before Start can run.
                // Install the artwork now, following Aquabro's early refresh.
                ApplyArtwork();
                Portrait = gameObject.AddComponent<StandPortrait>();
                Portrait.Initialize(this);
            }
        }

        protected override void Start()
        {
            base.Start();
            ApplyArtwork();
            string soundPath = Path.Combine(Info.path, "sounds");
            activationClips = new AudioClip[] {
                ResourcesController.GetAudioClip(soundPath, "time-stop-cast-1.wav"),
                ResourcesController.GetAudioClip(soundPath, "time-stop-cast-2.wav")
            };
            releaseClip = ResourcesController.GetAudioClip(soundPath, "time-resume.wav");
            manualEndClip = ResourcesController.GetAudioClip(soundPath, "time-stop-cancel.wav");
            activationEffectClip = ResourcesController.GetAudioClip(soundPath, "time-stop.wav");
            hitVoiceClip = ResourcesController.GetAudioClip(soundPath, "ora-hit-1.wav");
            spawnVoiceClips = new AudioClip[] {
                ResourcesController.GetAudioClip(soundPath, "spawn-1.wav"),
                ResourcesController.GetAudioClip(soundPath, "spawn-2.wav"),
                ResourcesController.GetAudioClip(soundPath, "spawn-3.wav")
            };
            voice = StandVoice.Create(this, hitVoiceClip, soundPath);
            stand = new StarPlatinum(this, gunSprite.meshRender);
            if (IsMine && health > 0)
                global::Networking.Networking.RPC<int>(PID.TargetAll,
                    new RpcSignature<int>(PlaySpawnVoiceRPC), voiceRandom.Next(spawnVoiceClips.Length), false);
            else if (spawnVoiceIndex >= 0)
                PlaySpawnVoiceRPC(spawnVoiceIndex);
        }

        [AllowedRPC]
        public void PlaySpawnVoiceRPC(int clipIndex)
        {
            if (spawnVoicePlayed || clipIndex < 0 || clipIndex >= 3) return;
            // A remote spawn RPC can arrive before this instance's Start.
            spawnVoiceIndex = clipIndex;
            if (voice == null) return;
            spawnVoicePlayed = true;
            voice.PlaySpawn(spawnVoiceClips[clipIndex]);
        }

        private void ApplyArtwork()
        {
            if (artworkMaterials == null)
            {
                // Nebro assigns materialNormal in Start; the renderer already
                // has its normal material after the BroMaker Awake completes.
                Material normal = GetComponent<Renderer>().sharedMaterial;
                JotabroArtwork.Load(Info.path, normal, materialArmless, gunSprite.meshRender.sharedMaterial);
                // Retain native shaders and the per-character flash lifecycle.
                artworkMaterials = new Material[] { new Material(normal),
                    new Material(materialArmless), new Material(gunSprite.meshRender.sharedMaterial) };
                artworkMaterials[0].mainTexture = JotabroArtwork.Normal;
                artworkMaterials[1].mainTexture = JotabroArtwork.Punch;
                artworkMaterials[2].mainTexture = JotabroArtwork.Gun;
                artworkMaterials[0].SetColor("_TintColor", Color.gray);
                artworkMaterials[2].SetColor("_TintColor", Color.gray);
            }
            materialNormal = artworkMaterials[0];
            materialArmless = artworkMaterials[1];
            material = materialNormal;
            defaultMaterial = materialNormal;
            gunMaterial = artworkMaterials[2];
            gunSprite.meshRender.sharedMaterial = gunMaterial;
            // Refresh again after base.Start, reusing the same owned materials.
            RefreshTexture(sprite);
            RefreshTexture(gunSprite);
        }

        private static void RefreshTexture(SpriteSM target)
        {
            target.RecalcTexture();
            target.CalcUVs();
            target.UpdateUVs();
        }

        protected override void Update()
        {
            base.Update();
            StepMookPickup();
            if (stand != null && PauseController.pauseStatus == PauseStatus.UnPaused &&
                Time.timeScale > 0f && TimeStopController.CanMove(this))
            {
                bool canControlStand = health > 0 && !usingSpecial && !HasMookPickup && !IsIncapacitated();
                stand.Step(t, fire, canControlStand && !doingMelee, highFive,
                    canControlStand && !buttonGesture);
            }
            // RunFiring can replace the arm frame after RunGun. Pair the final
            // visible pose without changing native punch timing or damage.
            if (t > 0f && health > 0 && !doingMelee && !HasMookPickup &&
                specialAttackDashTime <= 0f && gunFrame >= 0 && gunFrame <= 5)
                SyncBodyAndArms();
        }

        public void CollectAttackThreats(float horizon, List<Bounds> melee, List<Bounds> skills)
        {
            if (health <= 0 || usingSpecial || doingMelee || HasMookPickup || IsIncapacitated() ||
                !TimeStopController.CanMove(this)) return;
            if (stand != null && stand.SuppressNativeAttack)
            {
                stand.CollectFist(melee);
                return;
            }
            if (Time.time < punchThreatUntil) melee.Add(lastPunch);
            else if (fire && fireDelay <= horizon && !(ziplineAttack.Active && attachedToZipline != null))
                melee.Add(PunchBounds(X + Direction * 10f, Y + 6.5f, false));
        }

        private static Bounds PunchBounds(float x, float y, bool wall)
        {
            return new Bounds(new Vector3(x, y, 0f), new Vector3(wall ? 12f : 24f, wall ? 12f : 18f, 0f));
        }

        protected override void UseFire()
        {
            if (ziplineAttack.Active && attachedToZipline != null) return;
            if (HasMookPickup) return;
            if (stand != null && stand.SuppressNativeAttack) return;
            base.UseFire();
        }

        internal void PublishStandPose(bool attacking, int phase, float elapsed, Vector2 offset, int facing)
        {
            global::Networking.Networking.RPC<bool, int, float, Vector2, int>(PID.TargetOthers,
                new RpcSignature<bool, int, float, Vector2, int>(StandPoseRPC), attacking, phase, elapsed, offset, facing, false);
        }

        [AllowedRPC]
        public void StandPoseRPC(bool attacking, int phase, float elapsed, Vector2 offset, int facing)
        {
            if (stand != null) stand.ReceivePose(attacking, phase, elapsed, offset, facing);
        }

        internal void HitStandProjectile(Projectile projectile, int damage, float forceX, float forceY)
        {
            global::Networking.Networking.RPC<Projectile, int, float, float>(PID.TargetAll,
                new RpcSignature<Projectile, int, float, float>(StandHitProjectileRPC), projectile, damage, forceX, forceY, false);
        }

        [AllowedRPC]
        public void StandHitProjectileRPC(Projectile projectile, int damage, float forceX, float forceY)
        {
            if (projectile == null || projectile.destroyed || projectile.health <= 0 ||
                !projectile.gameObject.activeInHierarchy || !projectile.isDamageable ||
                !GameModeController.DoesPlayerNumDamage(playerNum, projectile.playerNum)) return;
            // Zero delay lets native Death run during time stop, without waiting for Invoke.
            // Rocket.Damage assigns this number before exploding. Keep its
            // original team so shooting it down cannot make its blast friendly.
            Map.DamageProjectile(projectile, damage, DamageType.Melee, forceX, forceY, 0f, projectile.playerNum);
        }

        internal bool SetStandBarrage(bool active, bool suppressNativeAttack)
        {
            standBarrage = suppressNativeAttack;
            bool audible = voice.SetBarrage(active);
            if (!suppressNativeAttack) return audible;
            ziplineAttack.Cancel();
            // Suppressing UseFire alone leaves the preceding native punch alive.
            gunFrame = 0;
            gunCounter = 0f;
            hasHitWithSlice = false;
            hasHitWithWall = false;
            SetGunFrame();
            if (!hasBeenCoverInAcid)
                GetComponent<Renderer>().sharedMaterial = materialNormal;
            return audible;
        }

        protected override void FireWeapon(float x, float y, float xSpeed, float ySpeed)
        {
            // Use our punch on ziplines too; Neo's FireWeapon detaches and dashes.
            Map.HurtWildLife(x + transform.localScale.x * 13f, y + 5f, 12f);
            gunFrame = 1;
            if (attachedToZipline != null && !ziplineAttack.Begin()) return;
            punchingIndex++;
            gunCounter = 0f;
            SetGunFrame();
            hasHitWithSlice = hasHitWithWall = false;
            punchThreatUntil = Time.time + 0.18f;
            lastPunch = PunchBounds(x, y, false);
            if (!IsMine) return;
            punchHits.Clear();
            float facing = Mathf.Sign(transform.localScale.x);
            Vector2 origin = new Vector2(X, Y + 8f);
            RaycastHit fragile;
            if (Physics.Raycast(new Vector3(X - facing * 2f, Y + waistHeight, 0f), Vector3.right * facing,
                out fragile, 28f, fragileLayer) && fragile.collider.GetComponent<Parachute>() == null &&
                !PunchCombat.IsReceiver(fragile.collider) &&
                PunchCombat.Visible(origin, new Vector2(fragile.point.x, fragile.point.y), null, null, null))
            {
                EffectsController.CreateProjectilePuff(fragile.point.x, fragile.point.y);
                MapController.Damage_Networked(this, fragile.collider.gameObject, 1,
                    breakDoorsOpen ? DamageType.Crush : DamageType.Melee, xI, yI, fragile.point.x, fragile.point.y);
                punchHits.Add(fragile.collider.gameObject);
            }
            RaycastHit wall;
            int layers = groundLayer | (1 << LayerMask.NameToLayer("FLUI"));
            bool wallContact = Physics.Raycast(new Vector3(x - facing * 12f, y + 5.5f, 0f),
                Vector3.right * facing, out wall, 19f, layers) ||
                Physics.Raycast(new Vector3(x - facing * 12f, y + 10.5f, 0f),
                    Vector3.right * facing, out wall, 19f, layers);
            // Receivers use the shared punch pass, never an extra 9-point
            // terrain hit before their normal 5-point melee hit.
            if (wallContact && !wall.collider.isTrigger && !PunchCombat.IsReceiver(wall.collider))
            {
                MakeEffects(wall.point.x + facing * 4f, wall.point.y);
                if (!punchHits.Contains(wall.collider.gameObject))
                    MapController.Damage_Networked(this, wall.collider.gameObject, 9, DamageType.Bullet,
                        xI + facing * 200f, 0f, x, y);
                hasHitWithWall = true;
                Map.DisturbWildLife(x, y, 80f, playerNum);
            }
            if (hasHitWithWall) lastPunch = PunchBounds(x, y, true);
            hasHitWithSlice = PunchCombat.Hit(this, origin, new Vector2(x, y),
                lastPunch.extents.x, lastPunch.extents.y, float.MaxValue,
                5, DamageType.Melee, facing * 520f, 460f, false, punchHits, !hasHitWithWall, false, false, false);
            if (hasHitWithSlice || hasHitWithWall) TryPlayHitVoice();
        }

        protected override void StartKnifeMelee()
        {
            knifeHits.Clear();
            base.StartKnifeMelee();
        }

        protected override void AnimateKnifeMelee()
        {
            // Native startup renders frame zero before setting doingMelee.
            int previousFrame = frame;
            base.AnimateKnifeMelee();
            if ((!doingMelee && previousFrame != 0) || throwingHeldObject ||
                (attachedToZipline == null && actionState != ActionState.Hanging)) return;
            // Keep native damage, holds, follow-ups and throw interactions.
            int cell = 262 + Mathf.Clamp(frame, 0, 6);
            SetSpriteOffset(0f, actionState == ActionState.Hanging ? -2f : 0f);
            sprite.SetLowerLeftPixel(cell % 32 * spritePixelWidth, (cell / 32 + 1) * spritePixelHeight);
            DeactivateGun();
            if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialNormal;
        }

        protected override void AnimateHanging()
        {
            if (throwingHeldObject) AnimateThrowingHeldObject();
            else if (doingMelee) AnimateMelee();
            else base.AnimateHanging();
        }

        protected override void CancelMelee()
        {
            bool keepHanging = doingMelee && currentMeleeType == MeleeType.Knife &&
                actionState == ActionState.Hanging;
            base.CancelMelee();
            // Native recovery selects ground/air states even while gripping a ceiling.
            if (keepHanging)
            {
                actionState = ActionState.Hanging;
                AnimateHanging();
            }
        }

        protected override void PerformKnifeMeleeAttack(bool shouldTryHitTerrain, bool playMissSound)
        {
            if (HasMookPickup) return;
            if (!IsMine) return;
            bool hadHit = meleeHasHit;
            Vector2 origin = new Vector2(X, Y + 8f);
            PunchCombat.DamageDoodads(this, origin, new Vector2(X + Direction * 4f, Y),
                6f, 3, DamageType.Knifed, 0f, 0f, knifeHits);
            RaycastHit door;
            if (Physics.Raycast(new Vector3(X - 6f * transform.localScale.x, Y + waistHeight, 0f),
                new Vector3(transform.localScale.x, 1f, 1f), out door, 30f, fragileLayer) &&
                !PunchCombat.IsReceiver(door.collider) && !knifeHits.Contains(door.collider.gameObject) &&
                (door.collider.GetComponentInParent<Doodad>() == null ||
                    !knifeHits.Contains(door.collider.GetComponentInParent<Doodad>())))
            {
                KickDoors(24f);
                knifeHits.Add(door.collider.gameObject);
                Doodad opened = door.collider.GetComponentInParent<Doodad>();
                if (opened != null) knifeHits.Add(opened);
            }
            if (!hadHit && PunchCombat.Hit(this, origin, new Vector2(X + transform.localScale.x * 8f, Y + 8f),
                14f, 24f, float.MaxValue, 4, DamageType.Knifed, transform.localScale.x * 200f, 500f, true, knifeHits, false, false, false, false))
            {
                sound.PlaySoundEffectAt(soundHolder.meleeHitSound, 1f, transform.position, 1f, true, false, false, 0f);
                meleeHasHit = true;
            }
            else if (!hadHit && playMissSound)
                sound.PlaySoundEffectAt(soundHolder.missSounds, .3f, transform.position, 1f, true, false, false, 0f);
            meleeChosenUnit = null;
            if (shouldTryHitTerrain && TryMeleeTerrain(0, 2)) meleeHasHit = true;
            TriggerBroMeleeEvent();
            if (!hadHit && meleeHasHit) TryPlayHitVoice();
        }

        protected override bool TryMeleeTerrain(int offset, int meleeDamage)
        {
            RaycastHit contact;
            if (!IsMine || !Physics.Raycast(new Vector3(X - transform.localScale.x * 4f, Y + 4f, 0f),
                Vector3.right * transform.localScale.x, out contact, 16 + offset, groundLayer) ||
                PunchCombat.IsReceiver(contact.collider) || contact.collider.isTrigger ||
                knifeHits.Contains(contact.collider.gameObject) ||
                (contact.collider.GetComponentInParent<Doodad>() != null &&
                    knifeHits.Contains(contact.collider.GetComponentInParent<Doodad>()))) return false;
            return base.TryMeleeTerrain(offset, meleeDamage);
        }

        private void TryPlayHitVoice()
        {
            if (!IsMine || standBarrage || hitVoiceClip == null ||
                voiceRandom.NextDouble() >= 0.45) return;
            global::Networking.Networking.RPC(PID.TargetAll, new RpcSignature(PlayHitVoiceRPC), false);
        }

        [AllowedRPC]
        public void PlayHitVoiceRPC()
        {
            if (voice != null && !standBarrage) voice.PlayHit();
        }

        protected override void RunGun()
        {
            if (!ziplineAttack.Active) { base.RunGun(); return; }
            ziplineAttack.Advance(t, attachedToZipline != null && health > 0 &&
                !usingSpecial && !doingMelee && !HasMookPickup && !IsIncapacitated());
            if (!ziplineAttack.Active)
            {
                gunFrame = 0;
                gunCounter = 0f;
                if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialNormal;
                return;
            }
            gunFrame = 1;
            DeactivateGun();
            if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialNormal;
        }

        protected override void AnimateZipline()
        {
            if (doingMelee && !throwingHeldObject)
            {
                AnimateMelee();
                return;
            }
            base.AnimateZipline();
            if (ziplineAttack.Active) ShowZiplineAttack();
            DeactivateGun();
            if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialNormal;
        }

        private void ShowZiplineAttack()
        {
            int cell = ziplineAttack.Cell;
            sprite.SetLowerLeftPixel(cell % 32 * spritePixelWidth, (cell / 32 + 1) * spritePixelHeight);
            DeactivateGun();
            if (!hasBeenCoverInAcid) GetComponent<Renderer>().sharedMaterial = materialNormal;
        }

        private void SyncBodyAndArms()
        {
            Vector2 pixel = sprite.lowerLeftPixel;
            int body = (Mathf.RoundToInt(pixel.y / spritePixelHeight) - 1) * 32 +
                Mathf.RoundToInt(pixel.x / spritePixelWidth);
            if (ziplineAttack.Active && attachedToZipline != null)
            {
                ShowZiplineAttack();
                return;
            }
            if (JotabroAnimation.HasTraversalArms(body, gunFrame))
            {
                DeactivateGun();
                if (!hasBeenCoverInAcid)
                    GetComponent<Renderer>().sharedMaterial = materialNormal;
                return;
            }

            int restingArms = JotabroAnimation.RestingArms(body);
            if (restingArms < 0 || !gunSprite.gameObject.activeSelf || hasBeenCoverInAcid)
                return;
            // Preserve Neo's return-zone pose and its native material handling.
            if (gunFrame == 0 && currentZone != null && currentZone.PoolIndex != -1)
                return;

            if (JotabroAnimation.IsCrouching(body))
                SetGunPosition(2f, -1f);
            else if (body == 0 || (body >= 32 && body <= 39))
                SetGunPosition(0f, 0f);
            else if (body >= 96 && body <= 103)
                SetGunPosition(1f, 0f);
            // Jumping keeps the vertical offset selected by native animation.

            int arms = gunFrame > 0 ?
                JotabroAnimation.PunchArms(body, gunFrame, punchingIndex) : restingArms;
            if (gunFrame == 0 && body >= 64 && body <= 75)
                arms = JotabroAnimation.RestingJumpArms(body,
                    Mathf.RoundToInt(gunSprite.transform.localPosition.y));
            // Bypass logical ladder/hanging state: it can lag behind the body
            // when leaving a ledge or the top of a ladder.
            gunSprite.SetLowerLeftPixel((arms % 32) * gunSpritePixelWidth,
                (arms / 32 + 1) * gunSpritePixelHeight);
        }

        protected override void AnimateClimbingLadder()
        {
            base.AnimateClimbingLadder();
            // Native ladder firing still selects the old four-frame run row.
            // Keep its movement and firing logic, but use our actual run cycle.
            Vector2 cell = sprite.lowerLeftPixel;
            if (IsNearbyLadder(transform.localScale.x * 6f, 22f) &&
                (up || down || left || right) && cell.y == spritePixelHeight &&
                cell.x >= 0f && cell.x < spritePixelWidth * 4)
                sprite.SetLowerLeftPixel((Mathf.Max(frame, 0) % 8) * spritePixelWidth, spritePixelHeight * 2);
        }

        protected override void PressSpecial()
        {
            if (TryEndTimeStop()) return;
            if (HasMookPickup) return;
            if (!CanStartTimeStop()) return;
            specialCommitted = false;
            base.PressSpecial();
        }

        private bool CanStartTimeStop()
        {
            if (!TimeStopController.CanActivate(this)) return false;
            if (SpecialAmmo > 0) return true;
            HeroController.FlashSpecialAmmo(playerNum);
            return false;
        }

        protected override void AnimateSpecial()
        {
            SetSpriteOffset(0f, 0f);
            DeactivateGun();
            frameRate = 0.0334f;
            // Reuse the eight throw poses (cells 145-152); trigger only the
            // time stop, without invoking held-object positioning or release.
            int pose = Mathf.Clamp(frame, 0, 7);
            sprite.SetLowerLeftPixel((17 + pose) * spritePixelWidth, spritePixelHeight * 5);
            if (frame == 4) UseSpecial();
            if (frame >= 7)
            {
                frame = 0;
                ActivateGun();
                usingSpecial = false;
            }
        }

        protected override void UseSpecial()
        {
            if (specialCommitted || !IsMine) return;
            specialCommitted = true;
            TryActivateTimeStop();
        }

        internal void TryActivateTimeStop()
        {
            if (lastTimeStopActionFrame == Time.frameCount) return;
            if (!IsMine || !CanStartTimeStop()) return;
            if (activationClips == null || activationClips.Length != 2 ||
                activationClips[0] == null || activationClips[0].length <= 0f ||
                activationClips[1] == null || activationClips[1].length <= 0f ||
                activationEffectClip == null || activationEffectClip.length <= 0f)
            {
                Debug.LogError("Jotabro: time-stop-cast audio sequence could not be loaded; ability was not consumed.");
                return;
            }
            SpecialAmmo--;
            TriggerBroSpecialEvent();
            global::Networking.Networking.RPC(PID.TargetAll, new RpcSignature(StartTimeStopRPC), false);
        }

        [AllowedRPC]
        public void StartTimeStopRPC()
        {
            if (!TimeStopController.CanActivate(this)) return;
            lastTimeStopActionFrame = Time.frameCount;
            TimeStopController.Begin(this, activationClips, activationEffectClip, releaseClip);
        }

        internal bool TryEndTimeStop()
        {
            // The controller polls keys while the hero is frozen. Consume the
            // same edge in native input too, so it cannot cancel a fresh cast
            // or spend another charge after a manual end in the same frame.
            if (lastTimeStopActionFrame == Time.frameCount) return true;
            if (!IsMine || !TimeStopController.CanEndEarly(this)) return false;
            lastTimeStopActionFrame = Time.frameCount;
            global::Networking.Networking.RPC(PID.TargetAll, new RpcSignature(EndTimeStopRPC), false);
            return true;
        }

        [AllowedRPC]
        public void EndTimeStopRPC()
        {
            TimeStopController.EndEarly(this, manualEndClip);
        }

        internal void CancelTimeStopCast()
        {
            lastTimeStopActionFrame = Time.frameCount;
            specialCommitted = true;
            if (!usingSpecial) return;
            usingSpecial = false;
            frame = 0;
            counter = 0f;
            ActivateGun();
            ChangeFrame();
        }

        // Releasing the key must not shorten the five-second ability.
        protected override void ReleaseSpecial() { }

        public override void StartPilotingUnit(Unit pilottedUnit)
        {
            EndMookPickup();
            if (stand != null)
            {
                stand.DismissForVehicle();
                stand = null;
            }
            base.StartPilotingUnit(pilottedUnit);
        }

        public override void DischargePilotingUnit(float newX, float newY, float xI, float yI, bool stunPilot)
        {
            base.DischargePilotingUnit(newX, newY, xI, yI, stunPilot);
            if (stand == null && voice != null)
                stand = new StarPlatinum(this, gunSprite.meshRender);
        }

        public override void Death(float xI, float yI, DamageObject damage)
        {
            EndMookPickup();
            if (voice != null) voice.SetBarrage(false);
            if (stand != null) stand.Die();
            TimeStopController.EndOwnedBy(this);
            base.Death(xI, yI, damage);
        }

        protected override void Gib(DamageType damageType, float xI, float yI)
        {
            EndMookPickup();
            // Detach the fade before native gibbing destroys the hero hierarchy.
            if (stand != null) stand.Die();
            base.Gib(damageType, xI, yI);
        }

        protected override void OnDestroy()
        {
            EndMookPickup();
            if (voice != null) voice.Release();
            if (stand != null) stand.Destroy();
            TimeStopController.EndOwnedBy(this);
            base.OnDestroy();
            if (artworkMaterials == null) return;
            Gib[] gibs = UnityEngine.Object.FindObjectsOfType<Gib>();
            foreach (Material artwork in artworkMaterials)
            {
                float remainingLife = 0f;
                foreach (Gib gib in gibs)
                {
                    Renderer gibRenderer = gib.GetComponent<Renderer>();
                    if (gibRenderer != null && gibRenderer.sharedMaterial == artwork)
                        remainingLife = Mathf.Max(remainingLife, gib.life);
                }
                UnityEngine.Object.Destroy(artwork, remainingLife > 0f ? remainingLife + 0.25f : 0f);
            }
        }
    }
}
