# Enemy AI Enhancement

> [中文](README.md)

Version 0.24.01 reduces temporary objects in frequent lookups with a typed enemy-ID comparer, indexed settings traversal, and cached variant names cleared on unit destruction or plugin reset.

GR666's attack enhancement provides a rocket launcher warmup setting from 0 to 2 seconds, with a default of 0.2 seconds and a 0.05-second step. It controls the first-shot wait after deployment and preserves the deployment animation and subsequent fire rate. Disabling attack enhancement restores the native 0.5 seconds. Saved values are retained, and resetting this enemy's values restores 0.2 seconds.

During sustained attacks, GR666 compares native walking stops with checked jump landings. When direct escape is blocked, it checks supported intermediate stops in bounded batches and follows them with a normal or high-ground jump. The intermediate stop may remain threatened; the final landing must leave melee reach and reduce risk. It rechecks the route and searches again after blockage, premature stops or failed jumps, logging when a search slice finds no exit. At low health, corpse sliding space ranks retreat options while route and support checks continue to constrain movement. Player death or an idle state ends previous combat inputs. Checked movement bypasses native ledge hops, and planned jumps require route and landing checks. Landing and crushing damage preserve support height. During forced evasion and super jumps, GR666 keeps firing while its target remains visible and the shot lane is valid. Shot checks retain muzzle, trajectory and post-explosion support checks without predicting damage to GR666 itself.

Enemy AI Enhancement is a Broforce mod, version **0.24.01**. It improves enemy target memory, pursuit, positioning, and attack opportunities, with settings saved independently for each supported enemy. Enhanced decisions run on the side that owns the enemy. Movement, weapons, attack phases, and damage continue through native game logic.

The checked Utility Mod “Spawn Enemy” menu has 66 entries: 59 receive AI enhancements, 3 receive health scaling only, and 4 retain native or externally controlled behavior. See [validation notes](docs/VALIDATION.en.md) for the exact implementation scope and evidence limits.

### GR666 tuning

| Setting | GR666 default | Range | Native reference |
| --- | --- | --- | --- |
| Rocket launcher warmup | 0.2 s | 0–2 s | 0.5 s assigned to `fireDelay` after deployment |
| Movement speed multiplier | 2.2× | 0.5–5× | Prefab `speed` is 95, giving a scaled movement parameter of 209 |
| Target memory | 20 s | 0–60 s | Enhanced memory has no directly equivalent native slider |
| Pursuit step while sight is blocked | 39 tiles | 0–128 tiles | Maximum step toward the last observed position, 624 px at 39 tiles |
| Maximum prediction lead | 12 px | 0–128 px | Native AI has no setting for this prediction cap |
| Current target distance preference | 15% | 0–100% | Reduces the current target's distance score during enhanced selection |
| Dynamic response delay | 0 s | 0–3 s | Adds time to enhanced sampling, native timing depends on actions and state |
| Health multiplier | 1× | 0.25–100× | Prefab initial health is 110, revival health is `90 + 30 × player count` |

Resetting GR666 restores these defaults. Saved values and switches are preserved. Pursuit describes a single step while sight is blocked and does not set a boundary around the spawn point. Native resource values were read from the loaded `DolfLundgrenSoldier` network prefab and checked against `DolphLundrenSoldier` and `DolfLundgrenAI`. Current health on an injured instance was excluded. Warmup covers the wait after deployment, and the first actual shot also depends on deployment animation, the firing counter, and a valid shot lane. Native hard mode accelerates the grounded character's internal clock, so movement parameters and firing thresholds do not guarantee an observed speed or shot interval in every state.

The implementation also has values that could be exposed as controls. This release keeps them unchanged.

| Parameter | Current implementation | Native reference |
| --- | --- | --- |
| Rocket firing threshold | Prefab `fireRate` of 0.33 s | `RunFiring` attempts a shot when the counter reaches `fireRate` |
| Retreat and approach distances | Retreat below 176 px, approach above 256 px when vertical separation is below 48 px | Native proximity check is 36×36 px, with randomized movement |
| Minimum interval between bombardment plans | 8 s | Native action branches have no uniform 8 s cooldown |
| Bombardment shell interval and spacing | 1 s, 48 px, 11 positions | Native `RunBombardment` and `StartBombardment` values |
| Forced evasion after sustained damage | At least two health drops, at least 0.45 s since the first, latest within 0.6 s, movement span below 24 px on both axes | Enhancement-specific rule with no directly equivalent native number |

Spacing bounds require joint validation. Trajectory time steps, wobble sample counts, and terrain support thresholds remain implementation details. The current enhanced attack queue has no timed grenade branch, so a grenade cooldown control would also require a throw decision to consume it.

## Gameplay

| Enemy group | Main changes |
| --- | --- |
| Infantry and commanders | Remember the last observed position, pursue and search along reachable routes, and adjust firing positions. Applicable commanders can share direct observations and coordinate positions. |
| Ranged, shield, and explosive units | Improve firing positions, discovery response, and grenade escape routes. Suicide units submit a native detonation when a visible player enters the native damage radius. |
| Scouts, melee units, and aliens | Choose reachable escape points, check body clearance and landing space, and predict some pounces and charges from visible player movement. |
| Hell units, worms, vehicles, and bosses | Improve target selection, attack opportunities, deployment, and movement within each unit's native phases. Fixed routes and specialized phases remain native. |
| Terrorkopter | Tracks a discovered valid player, routes around obstacles, returns to an attack position, aims its horizontal gun by changing height, and bombs only when the predicted landing point is valid. It can plan evasions for recognized projectile and skill threats. |

Except for a Terrorkopter with continuous pursuit enabled, enemies use only their last observed position after losing sight; they do not read a hidden player's new position. Ground pursuit uses native pathfinding and falls back to native behavior when no complete route is available.

Once a Terrorkopter machine-gun burst starts, it completes the number of shots configured on that weapon. Temporary loss of aim, an obstruction, a distance change, or the player crossing to the other side does not end the burst early. The aircraft can continue rising, descending, strafing, or flying backward. Route checks include the body, terrain, and map bounds; narrow clearance may allow an 8-pixel vertical step. When embedded in terrain with no exit at the regular step size, it searches fine offsets for a route that reduces the existing overlap. Every movement still checks collisions and rejects deeper or new overlap.

Threat recognition covers damage queries, projectiles, dangerous devices, fire walls, melee dashes, return zones and sustained effects. Updated versions of MichaelBro, Jotabro and Aquabro report slash ranges, punches, detached fists and the four water skills directly. Older character packages use generic detection, which can miss independently resolved skills. Recognition does not guarantee an enemy can dodge the first hit.

## Settings

### Independent settings per enemy

Each of the 59 AI enemies stores its own feature switches and tuning values; variants remain separate. Category pages can bulk-edit applicable values while preserving individual switches. When all enhancements for one enemy are disabled, later decisions return to native AI. A native attack or cooldown already in progress continues.

Health ranges from **0.25× to 100×** and defaults to **1×**. It applies to newly spawned enemies and eligible damageable parts. It is independent of AI switches, does not refill a damaged unit, and is applied only once. Mobile enemies can use a **0.5×–5×** movement multiplier. Fixed-route enemies, stationary turrets, and the non-moving Drill Carrier do not offer this setting. Movement scaling does not change projectile speed or weapon cooldowns.

| Setting | Default | Range or limit |
| --- | ---: | ---: |
| Discovery response | Reduce native wait by 100% | 0–100%; 50% keeps half the wait |
| Target memory | 12 s, GR666 20 s, Terrorkopter 19 s | Up to 60 s |
| Pursuit distance | 16 grid cells from spawn, GR666 uses a 39-tile step while sight is blocked | Up to 128 cells |
| Grenade escape lead | 1.5 s | Up to 10 s |
| Commander intel distance | 8 horizontal cells | Up to 64 horizontal cells; vertical distance is halved |
| Attack, pursuit, and aim prediction | Usually 24 px, GR666 aim lead 12 px | Up to 128 px, some enemies have individual defaults |
| Enhanced response delay | 0 s; Terrorkopter 0.15 s | Up to 3 s |
| Jetpack hover offset | ±48 px | ±256 px |
| Visible target priority | 15% | Up to 100% |
| Autonomous movement speed | 1×, GR666 2.2×, Terrorkopter 1.5× | 0.5×–5× |
| GR666 rocket launcher warmup | 0.2 s | 0–2 s |

Numeric fields next to sliders accept decimal input within each feature's range. Only applicable controls appear for an enemy. Resetting a value or disabling a feature leaves other enemies' settings intact. The language page supports system language, English, and Chinese.

### Terrorkopter settings

| Setting | Default | Range |
| --- | ---: | ---: |
| Machine-gun stand-off distance | 56 px | 32–280 px |
| Close-range retreat radius | Off (0 px) | 0–512 px |
| First-shot warm-up | 0.5 s | 0–10 s |
| Additional cooldown after retraction | 0.35 s | 0–30 s |

Warm-up changes only the time to the first shot; native shot count, later shot interval, spread, and retract animation remain unchanged. The added cooldown starts after native retraction completes. A value of zero does not disable attacks. First-install defaults and “Reset this enemy's values” use the defaults above; existing saved values are preserved.

The aircraft can pull a player standing on its actual support surface toward the top rotor. Contact uses native Crush damage and still respects invulnerability. The pull stops when the player leaves the support area or terrain blocks the route. The trap is handled by the player's owning side and does not change the aircraft's pursuit target.

### Boss HUD

The **Boss HUD** page changes only the local display. Choose Automatic, Always, or Hidden. Automatic mode can react separately to a boss spawning, taking damage, or healing, with timing tracked from each boss's last trigger. Set the visible count (zero means unlimited, up to 20), bars per row, last-row stretching, screen position, size, borders, text, outline, shadow, and six colors. The preview uses the same layout calculations as the game. Changes save automatically and can be reset.

## Install and update

Requires the Steam version of Broforce and Unity Mod Manager (UMM). Download the [package](Release/EnemyAIEnhancement.zip?raw=1), select the Broforce profile in r2modman, use **Settings → Profile → Import local mod**, and launch with **Start modded**.

For manual installation, exit the game and copy the entire UMM/Mods/EnemyAIEnhancement directory from the ZIP into the profile's UMM/Mods/ directory. Keep the DLL and Info.json together. Preserve Settings.xml when updating. To upgrade from the former EnemyAIMultiplayer name, remove its old DLL and enable only one plugin with Id EnemyAIEnhancement.

## Online play and compatibility

Every peer should install the same version and use matching AI settings. EAI does not distribute a host-authoritative settings set or provide a complete version handshake. Some special summons, contact damage, and effect playback in Workshop maps also depend on [CustomMapMultiplayer](../CustomMapMultiplayer/README.md), which is not included in this mod's ZIP.

## Build and maintenance

Copy LocalBroforcePath.props.example to LocalBroforcePath.props and set the Broforce Managed and UMM Core paths. Building requires the Windows .NET Framework 3.5 compiler and local game assemblies; these dependencies are not distributed. [BuildAndDeploy.ps1](BuildAndDeploy.ps1) provides build, package, and optional deployment steps. Run [Package.ps1](Package.ps1) to update the ZIP from an existing DLL.

See [development notes](docs/DEVELOPMENT.en.md) for implementation details, [validation notes](docs/VALIDATION.en.md) for scope and evidence limits, and [test instructions](tests/README.en.md) for the regression-script entry point.
