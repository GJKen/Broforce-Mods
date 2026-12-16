# Implementation coverage and validation

> [中文](VALIDATION.md)

This page preserves detailed historical coverage from release **0.23.2**. Counts distinguish menu entries, supported type/AI combinations, and validation samples; they are not interchangeable.

## Guides

- [Implemented menu coverage](#implemented-menu-coverage)
- [Recorded 0.23.2 checks](#recorded-0232-checks)
- [Validation limits](#validation-limits)

## Current 0.24.00 verification

The user confirmed that the current GR666 behavior has improved substantially and meets their expectations, then requested version 0.24.00. This update synchronizes the version, release files, and current guides. GR666 tuning, combat logic, saved settings, and the corrected helicopter default descriptions remain unchanged. The feedback records user acceptance of the current GR666 behavior. Historical controlled checks and executor-run gameplay samples retain their original scope, and this round adds no executor-run combat evidence.

## Recorded 0.23.27 verification

GR666 defaults now match the user's current configuration, with 20 s memory, a 39-tile pursuit step while sight is blocked, 12 px prediction lead, and 2.2× movement speed. Warmup stays at 0.2 s, current-target preference at 15%, added response delay at 0 s, and health at 1×. Saved values and switches remain intact. The pursuit label now describes the single-step limit instead of a boundary around spawn.

Read-only inspection of the scene-independent `DolfLundgrenSoldier` resource in `InstantiationController.PrefabList` confirmed `fireRate=0.33`, `speed=95`, `jumpForce=260`, initial `health=110`, and `attackTime=2.3`. Source comparison confirmed 0.5 s native post-deployment warmup and 11 bombardment positions spaced 48 px apart, with a 1 s shell interval. Native hard mode changes the grounded character's internal clock, so these parameters do not establish measured combat timing. The project README lists the comparison and parameters that remain internal.

Build and packaging succeeded. A separate managed host ran the default-configuration method from `settings-tuning-regression.cs` against the new DLL and passed 13 checks for GR666 defaults, XML and switch preservation, reset, pursuit text, and isolation of other enemies. The host extracts only that method and its existing reflection helpers. It does not run the complete Unity suite. The controlled offline CR666 regression passed 425 behavior checks, retaining its physics and projectile substitutes. This round adds no combat acceptance. It leaves the running game and user settings untouched. The game still uses 0.23.26 and the new package is 0.23.27.

## Recorded 0.23.26 verification

GR666's rocket launcher warmup setting has been restored at the user's request, with a default of 0.2 seconds, a range of 0 to 2 seconds, and a 0.05-second step. The patch replaces only the first-shot constant written to native `fireDelay`, preserving deployment animation, sound parameters, and subsequent fire rate. Disabling attack enhancement restores 0.5 seconds. The enemy menu, Boss HUD, and current guides use GR666. Internal `EnemyId.CR666` and `CR666RocketWarmup` keys remain compatible with existing settings.

This version is built, packaged, and deployed locally. Offline checks cover the default, selected endpoints, and disabled-feature fallback. The game is not started in this round because the user will validate gameplay and menu interaction. The 0.23.25 results below do not establish acceptance of this build.

## 0.23.25 verification

The user's failed 0.23.24 gameplay report is the starting evidence. Comparison with the complete backup identified missing rejection when a target disappears or becomes invisible, confusion between live players and same-faction damage proxies, super-jump facing, launcher deployment across brief input gaps, and forced escape continuation after target loss. These dependencies have been restored while retaining trajectory and motion prediction. Rocket, grenade, and bombardment self-blast prediction remains removed, with terrain-support checks retained. Additional grenade scheduling, attack-position replanning, and warmup settings have been left out. Native warmup remains 0.5 seconds.

- The offline regression passed 420 controlled behavior checks. These use substitutes and cannot independently validate combat behavior.
- A map-spawned GR666 passed 11 controlled checks with actual Unity rays and native `UseFire`. A valid lane generated 8 rockets. Target-side changes, leaving the trajectory, terrain occlusion, missing observations, and empty player slots generated zero rockets. Position, observation, and grounded-state caches were controlled and restored, and generated objects were cleaned up.
- A normal-Update stationary sample generated 2 rockets and recorded 2 player damage events from GR666. A separate sample injected four small damage events through the native damage entry point and triggered an actual forced super jump, rising about 168 pixels. Firing input remained active for 304 of 316 super-jump frames. The whole encounter generated 3 rockets and 4 player damage events while the player moved about 81 pixels horizontally. Enemy motion was advanced by normal Update.
- Failed and unverified limits remain. An earlier moving sample generated 4 rockets without recorded player damage. Another short movement sample had 26 native attempts and zero generated rockets. Its combat record shows that the player had fallen from height 344 to 328 while GR666 stayed at 344 with its muzzle around 359. The recorder did not retain the rejection branch, so this cannot establish a specific trajectory or support result, or validate movement at equal height. No sample established actual airborne rocket creation or airborne hits. These observations do not validate every moving target, a full match, or multiplayer.

## 0.23.24 reduced integration and failed gameplay report

The 0.23.24 reduced integration was based on `33612587` (0.23.16) and reported 403 passing offline checks. The user subsequently reported failed gameplay, including continued firing after the player had left the old position. That build was not accepted. Earlier improved gameplay feedback applied to the complete uncommitted 0.23.23 build and cannot validate the reduced integration.

## Implemented menu coverage

The checked Utility Mod “Spawn Enemy” menu has 66 entries. EAI enhances AI for 59 entries, offers health scaling only for 3, and leaves 4 entries to native or externally controlled behavior. The 59 AI entries include 41 exact unit/`PolymorphicAI` combinations, four combat worm types covering six menu entries, and the Drill Carrier, which has no AI component.

| Menu group | AI-enhanced entries | Native or health-only exceptions |
| --- | --- | --- |
| Normal (24) | Mook, Riot Shield Mook, Grenadier Mook, Bazooka Mook, Suicide Mook, Bruiser, Suicide Bruiser, Strong Bruiser, Strong Mook, Scientist Mook, Mech, Brown Mech, Scout Mook, Treasure Mook, Ninja Mook, Jetpack Mook, Jetpack Bazooka Mook, Snake, Attack Dog, Skinned Mook, Elite Bruiser, Mook General, Alarmist | Satan: health only |
| Aliens (6) | Facehugger, Xenomorph, Xenomorph Brainbox, Brute, Screecher, Baneling | — |
| Hell (8) | Hellhound, Undead Mook, Undead Suicide Mook, Warlock, Boomer, Executioner, Lost Soul | Soul Catcher: health only |
| Worms (7) | Boneworm, Boneworm Behind, Alien Worm, Alien Facehugger Worm, Alien Facehugger Worm Behind, Large Alien Worm | Sand Worm: health only; native tunnel/arc path |
| Bosses (6) | Satan Miniboss, GR666, Stealth Tank, Terrorkopter, Terrorbot, Megacockter | — |
| Vehicles (11) | Mook Launcher Tank, Cannon Tank, Rocket Tank, Artillery Truck, Blimp, Turret, Drill Carrier, Mook Truck, Motorbike, Motorbike Nuclear, Dump Truck | — |
| Friendly (3) | — | Pig, Rotten Pig, Villager: native |
| Other (1) | — | Remote Control Car: externally controlled |

Features are saved per enemy and per applicable behavior. A category is a navigation and bulk-edit group, not a shared runtime switch. Health-only entries do not receive AI decision logic.

## Recorded 0.23.2 checks

The release DLL was byte-for-byte identical to the locally deployed DLL and the deployed DLL on the 5700G test machine. On both machines, eight checks covered first-install Terrorkopter defaults, isolation from other enemy defaults, preservation of existing XML settings, and unchanged setting bounds. Three checks on each machine covered English and Chinese Hull/Total boss-health labels and refreshing those labels after a language round trip with unchanged health. These main-menu checks used in-memory settings; they did not rewrite user settings or create combat objects.

In an offline in-memory map, the recorded controlled regression passed 56 skill-geometry and lifecycle checks, 40 existing Terrorkopter checks, 15 attack checks, 18 warm-up checks, six corner checks, six platform checks, seven existing-overlap escape checks, and five narrow-clearance checks. The 8-pixel vertical move succeeded when a 16-pixel descent was blocked. Destroyed blocks with stale burn timers were excluded; live burning blocks remained hazards. Ordinary dash timestamps were excluded while `specialAttackDashTime` and `airdashTime` countdowns remained active. Checks also covered `WhipUnits`, faction filtering, expiration, Predabro's 133-pixel damage circle, cleared or reused player slots, explosion completion, and exclusion of ordinary dead bodies.

Three normal-`Update` burst samples changed the player's height, moved the player across the aircraft, and introduced a temporary obstruction after firing began. `Projectile.Fire` counted six bullets in each sample, matching that instance's configured limit, for 18 bullets total. The aircraft continued to move during all three bursts. With a temporary 0.15-second warm-up and 0.35-second cooldown, the samples also recorded first-shot, later-shot, retraction, and next-burst timing. Separate warm-up checks covered 0, 0.25, 0.8, and 2 seconds and fallback after disabling the enhancement.

Normal-`Update` skill samples recorded actual movement for nine native Indiana `UseWhip` calls and an evasive move from a Predabro death countdown. The test clone was not registered as a network object; the final `SelfDestructRPC` was invoked by the controlled harness, which confirmed that the hazard ended after the explosion. This is not a full player-owned online detonation-chain test.

## Validation limits

The samples above were offline or controlled tests. They do not establish free-combat hit rate, successful evasion of every first hit, complete coverage of every custom skill or map, or full online behavior on both peers. Some online summon, contact-damage, and effect-playback paths in Workshop worlds depend on CustomMapMultiplayer. Historical multiplayer checks apply only to their recorded mod versions and scenarios; they are not a new full-matrix validation of 0.23.2.

No character project source or DLL was changed for the 0.23.2 skill-threat work. The identified public-query integrations preserve native query results and damage. A custom effect without a discoverable damage query or a specific adapter may remain outside automatic threat recognition.

The Chinese validation page retains the detailed release-by-release history: [historical verification record](VALIDATION.md#版本验收记录由新到旧).
