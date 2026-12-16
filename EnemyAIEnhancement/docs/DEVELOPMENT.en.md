# Development and synchronization

> [中文](DEVELOPMENT.md)

This guide describes the 0.24.00 implementation. Installation and build commands are in the [user guide](../README.en.md); supported entries and evidence limits are in [validation notes](VALIDATION.en.md).

## Reading order

- Per-enemy settings and migration
- Ownership, eligibility, and target selection
- Native actions, Terrorkopter decisions, and skill threats
- Synchronization, lifecycle, and native phases
- Health, Boss HUD, and source map

## Per-enemy settings

`EnemyOptions.cs` registers 59 supported AI enemy IDs and the enhancements applicable to each. `Settings.Enemies` stores disabled feature bits, health multipliers, and tuning values by enemy ID. Category tabs are for navigation and bulk editing; variants that share an AI class retain separate settings. Runtime identification checks the expected unit, AI, and variant before applying a feature. Turning off all applicable enhancements returns later decisions to native AI.

Older category-wide and generic switches are migrated only when `EnemySettingsVersion` indicates an old settings file. After migration, the versioned per-enemy entries are authoritative, and initialization does not turn previously disabled features back on. Health scaling is separate from AI switches. Tuning defaults, ranges, and steps are centralized in `EnemyTuning`; unsaved values use the current default. Movement speed scales native autonomous movement and does not alter projectile speed or weapon cooldowns.

The UMM screen builds each enemy page from its applicable feature set. Category bulk values update the applicable enemies while preserving individual enable/disable states. Numeric fields accept decimal values within the declared limits. Changes save after interaction completes and reset the local enhanced plan; a committed native attack or cooldown remains in its existing phase.

## Ownership and eligibility

Ground AI enhancements require a supported unit/AI pairing and the local side to own both the unit and relevant AI. Bosses and armed vehicles also check ownership of the weapon component they are about to use. Player-controlled units, scripted phases, editors, dead units, level transitions, and protected native phases are left to their native handlers. An unsupported subclass is not treated as an infantry unit merely because it inherits from a shared type.

Target selection validates that a player character exists, is active and alive, is hostile, and is not hidden before checking range, facing, and line of sight. An empty character slot during rescue or server assignment is not a valid combat target. When an enemy instead selects a valid NPC through its native query, EAI leaves that target and its native combat behavior intact.

## Observation, actions, and network behavior

Most enemies use periodic sensing and retain only the last position they actually observed. Applicable commanders can share limited direct observations with same-owner allies; relayed information does not refresh its age or propagate again. Pursuit uses native action queues and the enemy's existing path agent. Partial or dynamically fabricated paths are not treated as valid routes.

Enhanced decisions run on the owning side. Ground movement and attacks are submitted through native actions, then synchronized through the game's existing action and state flow. Worms, vehicles, and bosses use narrow, feature-specific messages for selected observations or targets when their native phase allows them. Mirrors continue to run native AI and consume the supported synchronized state; they do not independently create an enhanced plan.

EAI does not provide host-authoritative configuration distribution or a complete version handshake. Online peers should install the same EAI version and use consistent settings. Some Workshop-world summons, contact effects, and effect playback depend on separate CustomMapMultiplayer fixes. The mod does not promise compatibility for every mixture of old, new, or missing clients.

## Terrorkopter control

`Kopter.cs` plans pursuit, firing positions, obstacle routes, and evasions for the supported Terrorkopter. After its configured discovery condition finds a living hostile player, it can keep updating that target through occlusion, off-screen movement, and the normal memory timeout. It releases a dead, invalid, or cloaked target. Its own update can remain awake off-screen while an eligible threat or target requires control.

The planner checks a candidate route against the aircraft's individual body colliders, ground probes, and map bounds. It can leave an existing wall-corner overlap only along a segment that reduces that overlap; it still rejects new collisions, deeper overlap, and map exits. Ground clearance is sampled along the route so the aircraft can move off a platform before descending. Native movement and collision checks remain active.

The horizontal gun's shot direction and weapon settings remain native. The planner estimates an intercept using remaining warm-up, projectile travel, and body response; it can warm up near a valid firing position and adjust height during a burst. Once a native burst begins, EAI does not advance the weapon's shot index or force the burst to end because aim, visibility, distance, or target side changes. Native firing emits the configured number of bullets and runs the retract animation. The aircraft keeps moving during this sequence. The added post-burst cooldown starts after native retraction completes; a value of zero does not turn off attacks.

The stand-off distance controls the desired machine-gun position. Close-range retreat is a separate optional pursuit behavior. Warm-up affects time to the first shot, while native shot count, later shot spacing, spread, and retraction remain unchanged. `ResponseTime` adds delay to enhanced planning and observation; it does not represent a universal native reaction time. A detected urgent projectile can prompt an earlier replan.

Threat scores consider incoming projectile paths, grenades, native damage areas, and supported sustained effects. Real grenades retain their native damage radius; prediction rays are weighted below already existing projectiles. Evasion chooses a body-clear route and does not itself deal damage. Effective firing and bombing opportunities can remain active while the aircraft evades.

GR666 movement is implemented in `CR666Tactics.cs` and `CR666Terrain.cs`. Direct walking and jump candidates use the native Move stop tolerance and checked landing. When those fail, `QueueLaunchMove` rotates through supported stops on both sides, one per search slice, and checks normal and high-ground jumps from the predicted stop and nearby arrival positions. The intermediate point may remain threatened, but the final landing must leave melee reach and reduce risk. This proactive route handles an overhang before the repeated-damage trigger; the forced escape flow remains available when ordinary threat scoring misses sustained damage. Both paths share the checked native super-jump execution. Approach and landing are rechecked against current terrain and threats. Stalled or prematurely removed moves, failed takeoff and unexpected landings trigger a short directional failure memory and replanning. The local search has a fixed candidate budget and repeats while danger persists; a rejection describes the checked slice, not proof that the map has no route. The jump simulation approximates native motion, so offline substitutes and read-only checks against paused terrain do not establish actual movement or landing acceptance.

GR666 validates its current live player and muzzle sight again at the actual rocket spawn boundary. Missing, hidden, inactive, or NPC observations cannot authorize a shot. Trajectory prediction uses the player's current character or occupied vehicle, excluding same-faction damage proxies. Native rocket randomness and the bounded motion and wobble simulation remain unchanged. A valid combat wait keeps the launcher active, and a gap of up to 0.2 seconds can preserve deployment without spawning a rocket. Super-jump charging retains target-facing logic while native jump and landing code control movement. Losing a player target stops shooting while an already forced escape continues. Rocket launcher warmup ranges from 0 to 2 seconds, defaults to 0.2 seconds, and uses a 0.05-second step. Disabling attack enhancement restores the native 0.5 seconds. Only the constant written to `fireDelay` in `RunFiring` is replaced, preserving deployment animation, sound parameters, and subsequent fire rate. The enemy menu and Boss HUD show GR666 while internal `EnemyId.CR666` and `CR666RocketWarmup` keys retain settings compatibility.

## Skill-threat collection

`SkillThreats.cs` observes native damage-range queries and retains their real queried bounds briefly for the next plan. It also reads supported spread grids, return zones, live burning blocks, dangerous devices, and timed melee movement. It excludes destroyed blocks whose native burn logic has stopped, and reads actual countdown fields such as `specialAttackDashTime` and `airdashTime` instead of treating a `dashTime` start timestamp as a continuing attack.

Predabro's self-destruct is tracked after death, even when the player slot is cleared or reused. The damage radius is 133 pixels. The outer 150-pixel range only causes knockback. The hazard ends when the explosion completes or the source is removed.

A custom hero can expose `public void CollectAttackThreats(float horizon, List<Bounds> melee, List<Bounds> skills)`. Append world-space `UnityEngine.Bounds` at Z = 0 for the next `horizon` seconds (currently 0.3). Do not clear or retain the lists or trigger damage. A prediction does not confirm a shot or hit. `AttackProviders` binds once per character instance in each player slot without cross-referencing DLLs. MichaelBro supplies swing predictions, Jotabro supplies punch and stand positions, and Aquabro supplies bounds from four skill masks. The AI filters factions, distance and skill visibility. Native melee, dashes and projectiles remain available. Heroes without the method use generic helper discovery.

The shared collector preserves native query results, damage, and ownership. Some custom attacks expose a readable rectangle; others are observed through their actual native overlap query. A public query cannot expose an area before the game calls it, so recognition is not a guarantee against a skill's first hit. Ground enemies use their existing retreat entry points, while the Terrorkopter uses its own route scoring.

Repeated health loss without actual travel now latches a forced super-jump escape at the GR666 input boundary. At least two health drops with no gap over 1.5 seconds, at least 0.45 seconds since the first hit, a hit within the last 0.6 seconds, and a movement range below 24 pixels on each axis trigger it. The flow precedes normal threat scores, target visibility and evasion cooldowns. It uses native UseSpecial2 and jump input after checking terrain and the landing, including the four-pixel steering stop window. A threatened intermediate launch point is permitted when a low roof requires an approach first. Two direct and two approach candidates per 0.1-second slice allow at most twelve complete flight simulations. Actual approach progress, lift-off, queue removal, remaining flight and landing are monitored; each failed direction has its own short retry delay. A changed airborne route stops forced ascent and checks alternative descents without changing gravity. With no safe super route, it logs the obstruction, continues bounded searches and permits a checked supported walk. When a visible target and clear lane remain, forced movement and super jumps retain firing input. Rocket self-blast prediction is disabled while post-explosion terrain support remains checked. Offline substitute checks do not establish frozen Unity collision, dynamic gameplay or full-match acceptance, and the bounded approximate search does not cover every terrain.

## Health and Boss HUD

The health patch applies a configured multiplier once, after the outermost native `Start` completes. It skips heroes and invalid/dead units, and supported destructible weapon parts inherit the parent enemy's setting. Existing damaged units are not healed or rescaled.

`BossHealthStyle` stores local appearance and visibility settings. `BossHealthDisplay` tracks each boss's spawn, damage, and healing triggers, then draws and lays out the bars using the current delay and visible-count limit. Settings support Automatic, Always, and Hidden modes; independent triggers; a 1–60-second duration; up to 20 visible bars; 1–4 bars per row; row stretching; screen offsets; dimensions; borders; text, outline, shadow, fill, and damage colors. The in-game HUD and settings preview share their layout calculations. Boss HUD settings are local and are saved independently from AI plan resets.

## Source map

| Files | Responsibility |
| --- | --- |
| [`Plugin.cs`](../src/Plugin.cs), [`Patches.cs`](../src/Patches.cs) | UMM lifecycle, Harmony setup, and action observation |
| [`EnemyOptions.cs`](../src/EnemyOptions.cs), [`EnemySettings.cs`](../src/EnemySettings.cs) | Enemy catalogue, feature applicability, values, and settings migration |
| [`Controller.cs`](../src/Controller.cs), [`Aggressive.cs`](../src/Aggressive.cs), [`Targets.cs`](../src/Targets.cs) | Unit identification, target eligibility, memory, sensing, and ground pursuit |
| [`Specialists.cs`](../src/Specialists.cs), [`ChargeAndBurst.cs`](../src/ChargeAndBurst.cs) | Ranged, shield, burst, and detonation behavior |
| [`Kopter.cs`](../src/Kopter.cs), [`KopterRider.cs`](../src/KopterRider.cs) | Terrorkopter routes, combat, threat response, and rotor trap |
| [`SkillThreats.cs`](../src/SkillThreats.cs), [`PlayerSkillThreats.cs`](../src/PlayerSkillThreats.cs) | Shared native threat geometry and supported custom skill masks |
| [`Health.cs`](../src/Health.cs) | Per-enemy health scaling and eligible child weapons |
| [`BossHealthStyle.cs`](../src/BossHealthStyle.cs), [`BossHealthDisplay.cs`](../src/BossHealthDisplay.cs), [`SettingsUI.BossHealth.cs`](../src/SettingsUI.BossHealth.cs) | Local boss bars, layout, preview, and appearance settings |
| [`SettingsUI.cs`](../src/SettingsUI.cs), [`SettingsUiText.cs`](../src/SettingsUiText.cs) | Enemy pages, bulk editing, numeric controls, and localization |
| [`Vehicles.cs`](../src/Vehicles.cs), [`Transports.cs`](../src/Transports.cs), [`Worms.cs`](../src/Worms.cs), [`Bosses.cs`](../src/Bosses.cs) | Native-phase-aware vehicle, transport, worm, and boss decisions |

After a change, run the smallest relevant regression and update the [validation record](VALIDATION.en.md) with the actual sample and its limits. A controlled call, native method count, or one shared-type sample should not be described as complete natural multiplayer coverage.
