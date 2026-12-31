# Aquabro mechanics and development

[简体中文](development.en.md)

[Gameplay](../README.en.md) · [Installation](../Release/README.en.md) · [Artwork and slots](../aseprite-source/Readme.en.md) · [Multiplayer](networking.en.md) · [Validation](validation.en.md) · [Materials](MATERIALS.en.md)

This guide covers build commands, code responsibilities and implementation constraints. Distances use game-world pixels; source frames start at 1, while code frames and atlas cells start at 0. The game modifies base damage before the native receiver resolves it. Historical diagnostics and deployment snapshots are indexed as materials, rather than evidence of the current installation.

## Layout and dependencies

AquabroMod.Aquabro extends CustomHero with the Rambro preset. The manifest version is 0.1.0 and the assembly version is 0.1.0.0. This documentation cleanup does not change versions.

| Location | Purpose |
| --- | --- |
| [src/Aquabro.cs](../src/Aquabro.cs) | Initialization, movement, charge/throw input, tip sweeps, splashes and melee |
| [src/AquabroSkills.cs](../src/AquabroSkills.cs) | Four skills, selection, casting, terrain, damage, HUD and lifecycle |
| [src/CollisionDamageTarget.cs](../src/CollisionDamageTarget.cs) | Collider/proxy discovery, eligibility and shared propagation budgets |
| [src/PixelMask.cs](../src/PixelMask.cs), [SkillContactMask.cs](../src/SkillContactMask.cs) | Pixel queries, world conversion, scale, facing and waterline clipping |
| [src/WaterProjectileBarrier.cs](../src/WaterProjectileBarrier.cs) | Projectile sweeps, extinguishing, acid sources and contamination |
| src/TridentAtlas.cs and generated masks | Source-generated animation mappings, offsets and embedded contact data |
| aseprite-source/, tools/ | Layered production sources and build/export tools |
| _Mod/, Release/ | Runtime content and the current package |
| tests/, bin/, obj/, materials/ | Tests, generated output and historical material; not installation sources |

Requirements are Aseprite, Windows PowerShell, a .NET Framework 3.5 compiler, Unity Mod Manager, RocketLib and BroMaker 2.6.2. Game/framework assemblies come from the local installation. Multiplayer needs the [matching framework sources](networking.en.md#dependencies); version labels alone do not establish compatibility.

## Building and deployment

Copy LocalBuild.example.json to LocalBuild.json in the project directory and set AsepritePath, ReferenceDirectory and DeployDirectories. Local paths and dependencies are not distributed.

```powershell
Copy-Item ./LocalBuild.example.json ./LocalBuild.json
./BuildAssets.ps1 -SkipDeploy
./tools/Package.ps1
```

The build command exports artwork and compiles. Package.ps1 only repackages existing _Mod output. To build and deploy, first confirm the game has exited, then run:

```powershell
./BuildAssets.ps1
```

The default .aquabro-buildrefs directory needs Assembly-CSharp.dll, 0Harmony.dll, BroMakerLib.dll, RocketLib.dll and the UnityEngine, CoreModule, PhysicsModule, ImageConversionModule, IMGUIModule and TextRenderingModule assemblies. A local LocalBroforcePath.props can override AquabroReferencesPath for the project file.

Aseprite selection checks -AsepritePath, AQUABRO_ASEPRITE_PATH, local configuration and PATH, in that order. -ReferenceDirectory and -DeployDirectories override configuration. Missing deployment configuration is an error; nonexistent target directories are skipped, so deployment=True does not prove files were copied.

The build generates atlases, tables, masks and the DLL in a system temporary directory, replacing production outputs only after success and cleaning temporary output. tools/aquabro-build.rsp is a maintained template without machine-specific paths. Roslyn builds must retain explicit .NET 2.0/3.5 references to avoid reflection operators missing from the old Mono runtime. Normal exports read saved Aseprite files without regenerating them.

Terminate Broforce and confirm exit before copying the DLL, JSON and all matching resources. Missing or incorrectly sized acid textures can fail color initialization. Masks are compiled into the DLL; replacing a skill PNG alone does not change contact boundaries. The release layout is UMM/BroMaker_Storage/GJKen-Aquabro/.

Use the desktop Broforce.url for required live tests. Wait at least four seconds after confirming termination before restarting. Clean up and close the game after validation. Documentation-only work requires no build or game launch.

## Primary attacks and scene interfaces

### Throw and charge timing

RunFiring throws on release; UseFire is empty. ThrowCooldown is 0.2 seconds and FullChargeDuration is 0.5 seconds; fireRate does not directly control either. Cooldown does not accumulate charge. Melee, incapacity, transport, held-object throwing, infestation/acid, casting and gestures clear charge without queuing a throw; holding afterward starts from zero.

The tip is about 24px ahead of the projectile. Unit detection sweeps from the preceding position to the current tip, respecting the first solid wall. A first sample still 0–40px in front also sweeps the spawn gap from the hero; distant or rearward projectiles do not. Body width/current head height affect contact, and direct hits share target records with splashes.

### Normal splash and charged water blast

| Property | Normal splash | Charged blast |
| --- | --- | --- |
| Unit contact | 12px circle around the target sample at (X,Y+6) | Body rectangle against currently visible splash pixels |
| Base damage | Direct hit at least 8, preserving higher damageInternal | 14 for visible contact within 25.2px of the center; outer contact only launches |
| Type and timing | Melee, once immediately | Explosion, immediately and first entry during 600ms |
| Deduplication | Once per target | One record for both zones; outer contact prevents a later inner hit |
| Visual | 48×48, 12 frames, 540ms | 64×64 source displayed at 72×72, six frames, 600ms |

Transparent, blocked or untouched targets are not registered early and can become eligible later. Only living units are hit; there is no lingering puddle. Normal horizontal/upward impulses are 110/90; charged impulses use a 400 directional component plus upward lift, subject to native resistance.

Impact uses abs(xI)>500 to identify a charged spear. Terrain, scenery and projectiles each resolve only at detonation: charged ground damage is 14 with range parameter 18.2px; scenery uses 10.92px; eligible hostile projectile centers within 18.2px receive 14 Explosion damage. This can detonate a rocket and differs from harmless barrier extinguishing. Normal ground retains spear damage, Crush and its radius; normal scenery retains the spear interface. Scene rays respect solid walls while excluding triggers, unit proxies and the receiver itself. Charged shake is limited to heroes within 26px of impact; throws alert nearby animals within 120px.

### Melee and Mook throwing

The custom stab bypasses BroBase.AnimateMeleeCommon, so its contact path preserves the highFive, nearbyMook and CanBeThrown checks. Eligible throws call CancelMelee, ThrowBackMook, clear the reference and return before stabbing. Native selection, grenade priority and release remain intact. Animal platforms retain the native Knife branch and corpse contact; offline inspection does not establish live pig-corpse reaction acceptance.

## Four-skill updates and terrain

Selection uses the native Flex press edge once; TriggerFlexEvent fires twice and is unsuitable. The owner reliably broadcasts ReceiveSkillSelection; each peer refreshes the matching player's HUD and CurrentSpecialMaterials. Four skills share native SpecialAmmo, default capacity five. Switching neither refills ammo nor clears active effects; a miss does not refund a cast. Startup fixes the selected skill and releases on body frame 3 at 65ms per frame. Shark startup and release require support; losing it before release cancels without spending ammo.

| Skill | Movement, contact and budgets |
| --- | --- |
| Tidal Wave | Scale 0.85, horizontal substeps up to 8px, 160px/s, 1.5 seconds advancing plus 0.5 seconds fading. Live solid obstacles stop it; removal resumes within the original window. Ordinary Mooks and Big Guy/Grenadier receive one 26-point hit; the heavy-Mook exceptions do not block. Other large receivers take 2 per hit, at least 0.12 seconds apart, at most 26 |
| Shark Hunt | Submerged steps up to 4px; support includes LargeObjects and neutral input stops. Breach speed 240 upward, gravity 800, horizontal about 106.67; same-height flight about 0.6 seconds/64px, maximum height 36px. Descending contact only sweeps the current step; bottomless timeout four seconds; one 28-point body hit |
| Maelstrom | Nearest forward living enemy within 180px horizontally/96px vertically and ground within 80px below. Fallback 70px forward, stopping 8px before walls. Bounds are origin ±48px; wall removal expands the unfinished route continuously. Movement ends at 3.6 seconds, total life 4.2; pulses 3 and finisher 9 |
| Abyssal Spring | Seven offsets from -90 to 90px in 30px steps. Center searches 55px down; sides use 4px steps, climb 16px and search 43px down. Missing ground retains the last height. Cages/crates do not block planning; high walls do. Per-target interval at least 0.12 seconds, seven shared hits/28 base damage |

Submerged shark fear checks eligible visible living enemies within 64px about every 0.3 seconds and requests 0.6 seconds of panic. Steering lifetime comes from Dredd's rocket resource, falling back to four seconds. Breaching immediately returns the camera and keeps the last facing, without further steering. Upward contact still attempts terrain damage; indestructible ceilings do not clear vertical velocity or end the animation early. Horizontal walls still constrain motion and removal restores it. Entry stops the ordinary ground/Doodad destruction path, not every enemy, Boss or shared-collider damage path. Entry slots 19–26 can hit; slot 27 is visual only.

Maelstrom can select vehicles without continuously lifting them. Unregistered damageable worms are found through open receiver colliders within 216px and then use the same distance, sight and ground rules from the part center; the native SandWorm's empty Damage is separate. Eligible living Mooks and intact corpses receive suction with stable independent phases and heavy-Mook resistance compensation. Corpses are not stunned or revived. Finishing contact uses the actual displayed frame, usually 24, including dropped frames. Routes begin toward world-right and do not follow changes in ground height or elevators.

Spring columns share contamination and damage state for one cast. All columns check sources before the original damage order, and delayed columns inherit progress; separate casts remain independent. The first successful column determines the launch center; later hits do not add that impulse again.

## Contact, damage, Bosses and projectile barriers

Skill sources use 128×128 frames with a scale-adjusted 5px world margin; transparent canvas is not damaging. Wave and initial maelstrom contacts use body rectangles; shark/spring unit paths sample (X,Y+6), while Bosses use actual part rectangles. Captured maelstrom targets may cross transparent gaps inside its bounds, still respecting sight. Scene-part contact clips at or below waterline Y+1 to protect support.

CollisionDamageTarget resolves nested DamageRelay and native Damage(DamageObject), preserving known eligibility, protection, death and connectedPieces budgets. Unit proxies/body share records; cycles do not submit. An available unit proxy takes priority, so an artificially displaced proxy may cause a miss; body fallback must not bypass armour. Unknown private immunity is left to the receiver. Slug proxies share the final head; Satan's sides share the head while six arms remain independent. Non-Unit parts are not forcibly moved.

Co-op does not directly damage allies or block their projectiles; versus uses native team rules. Automatic maelstrom placement and shark fear additionally exclude player targets. Skills can use native corpse-gib rules, while primary splashes only hit living units.

Only wave, maelstrom and spring have persistent barriers. WaterProjectileBarrier sweeps projectile trajectories against active visible water before movement, on the owner only, respecting solid walls and a projectile's earlier wall contact. Extinguishing does not invoke Death/MakeEffects, so missiles do not explode. Grenades, existing explosions and melee are outside this barrier. Hidden, fading, paused or disposed water does not intercept.

## Native corrosion and contamination sources

Only wave, maelstrom and spring become acid water. Stage one has a 50% chance and stage two a 100% chance to request native Acid. Eligible living TestVanDammeAnim targets need canBeCoveredInAcid and must pass the alien exclusions; HellLostSoul keeps its special case. Other receivers retain normal skill damage. Acid uses direction=0 and no extra Knock, preserving native DamagePolicy, armour and CoverInAcid/Melt rather than setting health or melting directly.

Later toxic hits on coated living targets remain Acid and maelstrom stops pulling them; clean water or other attacks may still break them. Native coating continues after the hero dies, switches or loses the water effect. Ordinary water-damage budgets do not predict corrosion deaths.

Sources are acid projectiles, DoodadAcidPool and valid green damaging SlimeGroundCover. Pixel/sight checks, object deduplication and the two-stage cap remain. One visible pool may contain multiple objects and raise two stages. Pools/slime are retained; the first eligible registered water consumes an acid projectile. Stage-two water still consumes projectiles without upgrading, extending life or restoring hits. Only one spring cast's columns share sources.

Acid transitions take about 0.3 seconds. Blood color independently takes 0.85 seconds and creates no acid level. Blends decode/cache source PNG RGB while preserving alpha and masks, avoiding unreliable CPU pixels from rendering caches. Enemy eligibility and historical sample limits are in the [validation guide](validation.en.md).

## Pause, cleanup and networking

Update clears a timestep-ready flag; SetDeltaTime/SetHighFiveBoostDeltaTime allow advancement only after a positive step. Keep the previous t for native lastT calculations rather than zeroing t every frame. Splashes require positive Time.deltaTime; single-step advances only that frame.

Death/disabling clears all four skills. Incapacity additionally ends the shark immediately; it does not immediately cancel every other water effect. Switching preserves effects; detonated splashes have their own short lifetime.

The hero owner initiates spawning, active splash damage and skill damage to prevent replica duplication. Maelstrom continuous control belongs to each enemy's owner, while pulse/finisher damage belongs to the caster; remote visuals use authoritative routes. Waves synchronize stopping/resuming; sharks use up to 30Hz state, at most 100ms prediction and reliable breaches, without reviving disposed casts. CMM provides the 60Hz spear smoothing path; see [multiplayer integration](networking.en.md).

## Animation, portraits and HUD

### Body, movement and attack poses

Body/weapon atlases are 1024×640 and 1024×288 with 32×32 cells. Thirty-three movement frames pair with 24 deduplicated arm/trident poses. Run/crouch-run timing is 0.025 seconds; ladder visuals use 0.1 seconds. Awake refreshes texture caches/UVs after native material setup, and Start repeats this so helicopter transport does not read the old atlas size.

Jump selection uses abs(xI)>50 for moving/stationary and yI>20, -55 through 20, or below -55 for ascent, apex/early fall, or fast fall. Native landing transitions remain. Standing charge has a 50ms startup and looping water after 0.5 seconds; movement, ladder and zipline groups layer independently. Ledges retain arms with the final running body, and crouch body/weapon share their source. The 35px attack sampling width restores to 32px afterward without duplicating old offsets.

Thirteen roll frames use body 51–63 and source baseline row 30; adjust artwork rather than hero collision. Complete melee, casting, wall and death poses hide separate arms. Source mappings and disabled ladder cells are documented in the [artwork guide](../aseprite-source/Readme.en.md).

The shark body has 59 cells at 7552×128; each water layer is 3584×128. Thirty-one interpolated flight poses end on calibrated entry body 19. A 3px export adjustment aligns the nose; contact slot 19 hides water, while 20 onward retains complete source water/layer order without terrain clipping.

### Portraits, skill icons and introduction artwork

The 128×64 avatar contains four 32×64 expressions. Icons use 16×16 canvases with at most 10×10 occupied pixels, native 10px spacing and a 3px offset away from the avatar, mirrored for right-side players. Pocketable items take priority using the native queue's last entry; exhaustion restores the selected skill.

The 192×224 introduction uses intro-portrait.png through cutscene for both the details page and intro, without resetting first-appearance records. Actual menu/intro rendering remains unverified. Layers and export rules are in the [texture guide](../aseprite-source/05_贴图/Readme.en.md).

### Rendering order

Flying tridents use Z=-0.6 with the native child hidden and X/Y preserved. Impact splashes use Z=-13; skills use Z=1 behind normal enemies, with shark water layers at ±0.05. Only overlapping native blood-pool mesh fronts move temporarily to Z=2. Multiple effects share restoration state, restoring after the last overlap without changing physics or contamination.

## Validation scope

The [issue index](../issues/README.en.md) distinguishes offline, controlled runtime and user acceptance. Complete masks, animation comparisons and targeted two-peer size-reduction checks belong to their recorded builds; old deployment snapshots do not establish current loading. Precise attack latency, final trident continuity, full Boss phases, all maps, three peers and extreme networks remain limited. New checks and test entry points are described in [validation](validation.en.md) and the [test guide](../tests/Readme.en.md).
