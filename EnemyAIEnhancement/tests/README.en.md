# Controlled regression scripts

> [中文](README.md)

`cr666-shot-window-live.cs` checks native rocket generation against live-player transitions on a map-spawned GR666 and restores positions, observations, ground caches, and generated objects. Its optional `mode=scan` reads terrain and `mode=setup` leaves an explicitly controlled combat position for observation. `cr666-live-combat.cs` observes normal Update, actual rockets, player damage, forced escape, and super-jump input. `damage=true` injects four small damage events through the native damage entry point. Both require an offline game, a living player, and a map-spawned GR666. Unload the probes after use and consult the validation notes for limits.

Scripts in this directory run through the Unity Inspector C# execution entry point. They require a running game, a loaded EnemyAIEnhancement build and Harmony, and the execution environment's ScriptContext. They are controlled checks for specific entry points, not unit tests that can be launched with dotnet test.

## Script index

`settings-tuning-regression` with `mode=defaults` checks GR666 and Terrorkopter defaults, saved XML values and switches, resetting GR666, pursuit text, isolation of other enemies, and unchanged limits. It creates no scene objects and writes no user settings.

For `kopter-regression`, `mode=stuck` runs 10 checks for embedded flight, native movement and attacks, stopping residual velocity when a target becomes obstructed, and rejecting deeper penetration or new walls. `mode=stuck-natural` checks escape and actual native projectile firing over 10 seconds of normal Update, and reports whether the aircraft and AI remain enabled. Create the empty map with `mode=fixture`, then join and wait until the hero has left the transport helicopter and its component is enabled. Both stuck modes reject a hero still in transport or disabled before the test. Read the result with `mode=status`, then clean up and unload the script.

| Area | Scripts | Main checks |
| --- | --- | --- |
| Settings and health | [feature-switch-regression.cs](feature-switch-regression.cs), [health-regression.cs](health-regression.cs), [settings-tuning-regression.cs](settings-tuning-regression.cs) | Exact unit identification, independent switches, legacy migration, health application, tuning defaults and ranges |
| Settings UI | [settings-ui-regression.cs](settings-ui-regression.cs) | English and Chinese pages, bulk editing, numeric input, and Boss HUD layout |
| Boss HUD | [boss-health-display-regression.cs](boss-health-display-regression.cs), [boss-color-input-regression.cs](boss-color-input-regression.cs) | Display timers, count and position, layout preview, color controls, and input |
| Terrorkopter | [kopter-regression.cs](kopter-regression.cs) | Pursuit, routes, attacks, full bursts, warm-up, cooldown, evasion, rotor trap, and narrow clearance |
| Skill threats | [skill-geometry-regression.cs](skill-geometry-regression.cs), [player-skill-threat-regression.cs](player-skill-threat-regression.cs) | Actual damage areas, sustained effects, faction filtering, dashes, WhipUnits, Predabro, and Aquabro skills |
| Attack opportunities | [aggression-opportunity-regression.cs](aggression-opportunity-regression.cs), [reaction-detonation-regression.cs](reaction-detonation-regression.cs) | Ranged, melee, jetpack, vehicle, and suicide-unit attack entry points and independent switches |
| Targets and routes | [scope-authority-regression.cs](scope-authority-regression.cs), [target-lifecycle-regression.cs](target-lifecycle-regression.cs), [target-lifecycle-online.cs](target-lifecycle-online.cs) | Supported scope, ownership, routes, target memory, NPC handoff, and controlled two-peer observations |
| Vehicles and bosses | [transport-regression.cs](transport-regression.cs), [boss-fallback-regression.cs](boss-fallback-regression.cs) | Vehicle observation and deployment, native boss-query fallback, and target selection |

## Before and after a run

Read the selected script's opening notes for its modes, scene, objects, and assertion requirements. Some checks require an empty map, a living player, a specific unit, or a level restart. Confirm the scene is ready, and do not operate the settings UI while a UI check is running.

Scripts may create temporary objects, change player or ownership state, install probes, or require a restart after a suicide-unit sample. When finished, unload the script and confirm that settings, players, patches, and scene objects have been restored. Do not present a controlled call, one shared-type sample, or projectile count as complete natural-combat or online validation.

See [validation notes](../docs/VALIDATION.en.md) for current release samples and limits.
