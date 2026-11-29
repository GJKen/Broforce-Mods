using System.IO;
using BroMakerLib;
using BroMakerLib.Vanilla.Bros;
using Networking;
using UnityEngine;

namespace JotaroMod
{
    // NebroM keeps Neo's native fists, movement and BroMaker setup.
    [HeroPreset("Jotaro", HeroType.Nebro)]
    public class Jotaro : NebroM
    {
        public float releaseEffectSpeed = 1.5f;
        private bool specialCommitted;
        private AudioClip[] activationClips;
        private AudioClip releaseClip;
        private AudioClip hitVoiceClip;
        private float hitVoiceCooldown;
        private static readonly System.Random voiceRandom = new System.Random();
        private Material[] artworkMaterials;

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
                useNewKnifingFrames = true;
                useNewKnifeClimbingFrames = true;
                useNewLedgeGrappleFrames = true;
                useNewPushingFrames = false;
                // Preserve Neo's ladder presentation; the alternative row is
                // a different two-handed animation, not a completion switch.
                useNewLadderClimbingFrames = preset.useNewLadderClimbingFrames;
                // Neo has no artwork in the ladder transition row.
                useLadderClimbingTransition = false;
                TimeStopController.InstallPatches();
                // Helicopter transport disables the hero before Start can run.
                // Install the artwork now, following Aquabro's early refresh.
                ApplyArtwork();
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
            releaseClip = ResourcesController.GetAudioClip(Info.path, "time-resume.wav");
            hitVoiceClip = ResourcesController.GetAudioClip(soundPath, "ora-hit-1.wav");
        }

        private void ApplyArtwork()
        {
            if (artworkMaterials == null)
            {
                // Nebro assigns materialNormal in Start; the renderer already
                // has its normal material after the BroMaker Awake completes.
                Material normal = GetComponent<Renderer>().sharedMaterial;
                JotaroArtwork.Load(Info.path, normal, materialArmless, gunSprite.meshRender.sharedMaterial);
                // Retain native shaders and the per-character flash lifecycle.
                artworkMaterials = new Material[] { new Material(normal),
                    new Material(materialArmless), new Material(gunSprite.meshRender.sharedMaterial) };
                artworkMaterials[0].mainTexture = JotaroArtwork.Normal;
                artworkMaterials[1].mainTexture = JotaroArtwork.Punch;
                artworkMaterials[2].mainTexture = JotaroArtwork.Gun;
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
            hitVoiceCooldown = Mathf.Max(0f, hitVoiceCooldown - t);
            // RunFiring can replace the arm frame after RunGun. Pair the final
            // visible pose without changing native punch timing or damage.
            if (t > 0f && health > 0 && !doingMelee &&
                specialAttackDashTime <= 0f && gunFrame >= 0 && gunFrame <= 5)
                SyncBodyAndArms();
        }

        protected override void FireWeapon(float x, float y, float xSpeed, float ySpeed)
        {
            int previousPunch = punchingIndex;
            base.FireWeapon(x, y, xSpeed, ySpeed);
            // Zipline fire starts a dash without resolving a new punch.
            if (punchingIndex != previousPunch && (hasHitWithSlice || hasHitWithWall))
                TryPlayHitVoice();
        }

        protected override void PerformKnifeMeleeAttack(bool shouldTryHitTerrain, bool playMissSound)
        {
            bool hadHit = meleeHasHit;
            base.PerformKnifeMeleeAttack(shouldTryHitTerrain, playMissSound);
            if (!hadHit && meleeHasHit)
                TryPlayHitVoice();
        }

        private void TryPlayHitVoice()
        {
            if (!IsMine || hitVoiceClip == null || hitVoiceCooldown > 0f ||
                voiceRandom.NextDouble() >= 0.45) return;
            hitVoiceCooldown = 0.9f;
            global::Networking.Networking.RPC(PID.TargetAll, new RpcSignature(PlayHitVoiceRPC), false);
        }

        [AllowedRPC]
        public void PlayHitVoiceRPC()
        {
            // Voice is separate from the native impact sound in the same frame.
            Sound.GetInstance().PlayAudioClip(hitVoiceClip, transform.position, 1f,
                1f, true, false, 0f, false, false);
        }

        private void SyncBodyAndArms()
        {
            Vector2 pixel = sprite.lowerLeftPixel;
            int body = (Mathf.RoundToInt(pixel.y / spritePixelHeight) - 1) * 32 +
                Mathf.RoundToInt(pixel.x / spritePixelWidth);
            if (JotaroAnimation.HasTraversalArms(body, gunFrame))
            {
                DeactivateGun();
                if (!hasBeenCoverInAcid)
                    GetComponent<Renderer>().sharedMaterial = materialNormal;
                return;
            }

            int restingArms = JotaroAnimation.RestingArms(body);
            if (restingArms < 0 || !gunSprite.gameObject.activeSelf || hasBeenCoverInAcid)
                return;
            // Preserve Neo's return-zone pose and its native material handling.
            if (gunFrame == 0 && currentZone != null && currentZone.PoolIndex != -1)
                return;

            if (JotaroAnimation.IsCrouching(body))
                SetGunPosition(2f, -1f);
            else if (body == 0 || (body >= 32 && body <= 39))
                SetGunPosition(0f, 0f);
            else if (body >= 96 && body <= 103)
                SetGunPosition(1f, 0f);
            // Jumping keeps the vertical offset selected by native animation.

            int arms = gunFrame > 0 ?
                JotaroAnimation.PunchArms(body, gunFrame, punchingIndex) : restingArms;
            if (gunFrame == 0 && body >= 64 && body <= 75)
                arms = JotaroAnimation.RestingJumpArms(body,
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
            if (!TimeStopController.CanActivate(this)) return;
            if (SpecialAmmo <= 0)
            {
                HeroController.FlashSpecialAmmo(playerNum);
                return;
            }
            specialCommitted = false;
            base.PressSpecial();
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
            if (!IsMine || !TimeStopController.CanActivate(this)) return;
            if (SpecialAmmo <= 0)
            {
                HeroController.FlashSpecialAmmo(playerNum);
                return;
            }
            if (activationClips == null || activationClips.Length != 2 ||
                activationClips[0] == null || activationClips[0].length <= 0f ||
                activationClips[1] == null || activationClips[1].length <= 0f)
            {
                Debug.LogError("Jotaro: time-stop-cast audio sequence could not be loaded; ability was not consumed.");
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
            TimeStopController.Begin(this, activationClips, releaseClip);
        }

        // Releasing the key must not shorten the five-second ability.
        protected override void ReleaseSpecial() { }

        public override void Death(float xI, float yI, DamageObject damage)
        {
            TimeStopController.EndOwnedBy(this);
            base.Death(xI, yI, damage);
        }

        protected override void OnDestroy()
        {
            TimeStopController.EndOwnedBy(this);
            base.OnDestroy();
            if (artworkMaterials != null)
                foreach (Material artwork in artworkMaterials)
                {
                    float remainingLife = GetGibLifetime(artwork);
                    UnityEngine.Object.Destroy(artwork, remainingLife > 0f ? remainingLife + 0.25f : 0f);
                }
        }

        private static float GetGibLifetime(Material artwork)
        {
            float remainingLife = 0f;
            foreach (Gib gib in UnityEngine.Object.FindObjectsOfType<Gib>())
            {
                Renderer gibRenderer = gib.GetComponent<Renderer>();
                if (gibRenderer != null && gibRenderer.sharedMaterial == artwork)
                    remainingLife = Mathf.Max(remainingLife, gib.life);
            }
            return remainingLife;
        }
    }
}
