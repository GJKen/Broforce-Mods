# Jotabro mechanics and development

[简体中文](development.md)

[Gameplay](../README.en.md) · [Installation](../Release/README.en.md) · [Character artwork and slots](../aseprite-source/Readme.en.md) · [Stand artwork](../aseprite-source/05_替身_白金之星/Readme.en.md)

This guide covers the build process, code entry points, and implementation constraints. Controls are documented in the gameplay guide. Individual test procedures stay in local materials; existing coverage is summarized at the end of this page.

## Layout and dependencies

| Location | Purpose |
| --- | --- |
| `src/Character/` | Neo template, character input, voices, carrying, and knockback |
| `src/Combat/` | Damage-receiver routing, occlusion, hit deduplication, and damage submission |
| `src/Animation/` | Atlas composition, body/arm pairing, ziplines, carrying, and introduction artwork |
| `src/Stand/` | Barrage, pursuit, visibility, voices, damage forwarding, and dual portraits |
| `src/TimeStop/` | Movement permits, world freezing, material clocks, damage-frame bookkeeping, and level-end triggers |
| `src/TimeStop/Visuals/` | White rings, native distortion, color grading, player-color preservation, and recovery |
| `aseprite-source/` | Production Aseprite layered sources |
| `_Mod/` | Complete runtime folder, containing 29 files |
| `Release/` | Current archive, unpacked package, and installation instructions |
| `tools/` | Building, artwork export, version metadata, and shader generation; official tools use an allowlist, while other local scripts are ignored |

Dependencies are the .NET Framework 3.5 compiler, Aseprite, BroMakerLib 2.6.2, RocketLib 2.4.4, Harmony, and Unity Mod Manager. Game and framework assemblies come from the local installation and are not distributed with the character.

## Building and deployment

### Local configuration and building

Copy `LocalBroforcePath.props.example` to `LocalBroforcePath.props` and fill in the game Managed, UMM Core, BroMakerLib, and RocketLib paths. Do not commit this local configuration. From the project directory, run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build.ps1
```

The script exports the production artwork, compiles the source list from `Jotabro.csproj`, updates the unpacked release folder, and creates `Release/Jotabro.zip`. It uses the game's Unity modules and does not start or deploy the game. The DLL is optimized, has debugging information disabled, and uses 512-byte file alignment.

To export artwork separately with a specific Aseprite executable:

```powershell
.\tools\Export-Art.ps1 -AsepritePath 'Path\To\Aseprite.exe'
```

### Version and release files

`_Mod/gz.jotabro.mod.json` is the version source. `tools/Update-AssemblyInfo.ps1` generates the local `bin/AssemblyInfo.g.cs` before both the standard build and project compilation. The generated file is not committed. Version 1.0.7 maps to assembly/file version `1.0.7.0` and product version `1.0.7`.

Before deployment, terminate Broforce and confirm that it has exited, then directly copy the complete `_Mod/` folder to the active configuration's `UMM/BroMaker_Storage/GJKen-Jotabro/`. Update the DLL, JSON files, images, mappings, audio, and shaders together. See [package contents](../Release/README.en.md#package-contents).

Documentation-only changes do not require rebuilding the DLL or starting the game. When installation instructions change, update only `README.md` and `README.en.md` inside the ZIP.

### Jotabro rename and historical paths

Version 1.0.3 uses `JotabroMod.Jotabro` and updates the hero preset, character JSON, introduction heading, Harmony ID, artwork filenames, export tools, project and package together. The old name remains in upgrade instructions, original reference assets and historical records.

| Former path or identifier | Current path or identifier |
| --- | --- |
| `CustomBro/Jotaro/` | `CustomBro/Jotabro/`, retaining existing local work and materials |
| `Jotaro.csproj`, `Jotaro.dll`, `Jotaro.json`, `gz.jotaro.mod.json` | Corresponding `Jotabro.csproj`, `Jotabro.dll`, `Jotabro.json`, `gz.jotabro.mod.json` |
| Active animations named `jotaro_动作` or `白金之星_动作` | `english-action_中文动作`, without character names, such as `run_跑步.aseprite` and `barrage-upper-body_出拳上半身.aseprite`; pixels, layers and timing are unchanged |
| `Release/Jotaro.zip`, `GJKen-Jotaro/` | `Release/Jotabro.zip`, `GJKen-Jotabro/` |

Original contents and filenames in `archive/`, `materials/` and the local `docs/history.md` are retained under the new project root. Resolve historical absolute paths using the first mapping above. One-time tools still use the original names when reading archived artwork. Third-party reference assets under `角色参考/` retain their original names. Local exclusion rules follow the directory move without expanding the publication scope.

Per-version validation paragraphs formerly in `README.md` and `README.en.md`, together with historical build counts and rename checks from this guide, are retained locally in `materials/history/versions.md`. Public guides retain current behavior, necessary validation results, and unverified limits. Local exclusion rules keep the historical material out of commits.

Shader resources use `Jotabro/` names, `jotabro-clock-` bundle identifiers and the private constant buffer `JotabroClockCB`. The buffer binding retains the native name's length to preserve program offsets and instructions.

## Custom campaign

`_Mod/Jotabro's Vengeance.bfc` is the included three-level campaign, credited to Airmongsity. `Jotabro.json` uses `unlockConfig.method="UnlockLevel"` and a relative path to this file. BroMaker's character details menu displays and starts the campaign; the character needs no additional loading code.

BroMaker 2.6.2 recreates a character's unlock state when its unlock method or relative map path changes. Upgrading from an older version that was immediately available to campaign unlocking locks the character again and requires campaign completion. Versions already using the same unlock method and path retain completed unlock records. Records under the former Jotaro character ID do not migrate to Jotabro automatically.

Each level adds a `BroMaker - Force Custom Bro` action with `ForcedBros=["Jotabro"]`, `EnableForced=true`, and `RunAtLevelStart=true`. Only the third level adds a `LevelSuccess` trigger, executing `BroMaker - Play Custom Bro Cutscene` with `broName="Jotabro"` and a native `LevelEndSuccess` action. This supports both first-time unlocking and exiting replays after unlocking. The first two levels contain no unlock action.

RocketLib saves custom actions through its `WeatherActionInfo` encoding. Update the map when changing action names or the character ID. Terrain, enemies, objects, existing level settings and triggers retain their original contents. The build script packages the `.bfc` with the other runtime files without overwriting the separate original campaign.

## Normal attacks, ziplines, and carrying

### Punches and ziplines

| Entry point | Implementation |
| --- | --- |
| `Jotabro.FireWeapon()` | 5 base punch damage to enemies; ordinary terrain uses a separate 9-point hit so bosses and vehicles do not also receive terrain damage |
| Knife and `TryMeleeTerrain()` | 4 points of `Knifed` damage to enemies, 3 to nearby objects, and the native melee terrain entry point |
| `ZiplineAttackState` | Bypasses Neo's zipline detachment and air dash; plays 6 frames at 0.033 seconds each, totaling 0.198 seconds; repeated starts do not reset its clock |

Normal attacks preserve wall occlusion, native armor, and invulnerability rules. The zipline attack ends on detachment, melee, special ability use, carrying, or incapacitation. Complete source frame 1 supplies idle body slots 119–124, and frames 2–7 supply attack body slots 256–261. Both include the body, gripping hand, right hand, and chain. Runtime hides the separate arms to preserve source layer occlusion.

Knife melee on a zipline or ceiling hang uses body slots 262–268, compositing a shoulder-corrected right arm and knife over a fixed rope body. `AnimateKnifeMelee()` calls the native method for damage, holds, follow-ups and throwing interactions, then replaces the rope pose; other knife poses retain native selection. The hanging entry advances melee or throwing animation and restores the hanging state after knife cancellation. The sprite offset stays at 0 on ziplines and -2 on ceiling hangs. This change has static validation only; in-game presentation remains for user testing.

After a punch or knife hit, the owner's `TryPlayHitVoice()` has a 45% chance to request the short Ora voice through `PlayHitVoiceRPC()`. On each peer, `StandVoice.PlayHit()` maintains `nextHitTime` independently for each character using `Time.unscaledTime`. After `PlayOneShot()` starts playback, the next allowed time is set to the current time plus 0.1 seconds. Requests during the interval are discarded without being queued or extending it. Compilation, packaging, and deployed-file consistency checks have passed. In-game listening remains unverified.

`JotabroCarry.SetGestureAnimation()` first suppresses flex requests during carrying or when consumed by the pickup combination. If `doingMelee` is true and the new gesture is not `None`, it then calls `CancelMelee()` before entering the native gesture method. This follows MichaelBro's ordering and prevents a gesture from resetting the shared animation frame while leaving melee active, which can keep the native melee movement branch suppressing vertical speed. A `None` request to clear a gesture preserves the existing melee flow. This fix has compilation and static checks only. Holding flex after melee and the carrying combination still require gameplay verification.

### Time-stop carrying

`JotabroCarry` coordinates input, RPCs, targets, and animation. Three helpers divide the remaining work:

| Class | Responsibility |
| --- | --- |
| `MookPickupInput` | Samples melee and flex in either order; a new release-and-press of melee is required for a put-down input |
| `MookPickupTargets` | Filters invalid targets before selecting the nearest using native distance rules |
| `MookPickupState` | Fits the first 6 source frames proportionally into 0.15 seconds, holds frame 7, and provides body, arm, and enemy offsets |

After sampling both buttons, `CheckInput` directly selects and picks up a target when a time-stop movement permit is available. It does not wait for the native throw hold, preventing flex-first gesture locking from blocking melee. The pickup frame does not treat that same melee press as a put-down input. Melee alone and actions outside time stop continue through the native path.

During the first 0.15 seconds, `CalculateMovement()` sets horizontal velocity `xI` to 0 and `CheckFacingDirection()` preserves the startup facing. Native movement and turning resume at the seventh, overhead-hold frame. Startup does not additionally lock vertical velocity.

Targets must be alive, active, hostile, not destroyed, and return true from `CanBeThrown()`. Search follows the native throwing direction and distance rules:

- The origin is `(X - Direction × 12, Y)`, offset 12 units opposite Jotabro's facing.
- Absolute horizontal and vertical distances from that origin must not exceed 30 and 12 respectively; the horizontal direction must match his facing.
- The sum of the absolute horizontal and vertical distances must be less than 31; the nearest target is chosen by this sum. This is not a symmetric rectangle centered on Jotabro.

Filtering before selection prevents corpses, heavy enemies, or impaled targets from masking eligible enemies. Search adds no wall line-of-sight test. After selection, if the owner finds that another Jotabro already carries the target, it rejects this pickup without selecting a replacement in the same search. That occupancy check runs before sending the RPC; the receiving RPC checks basic target eligibility again.

A Skinned Mook currently attached to Jotabro's back takes priority. Only that attached reference is accepted with its native team number 5. Pickup calls `StopAllHangingStuff()` to clear the attachment and restore its hostile team. The target retains an independent hierarchy and remains world-frozen, rather than inheriting a movement permit through Jotabro's hierarchy.

Carrying supports running, dashing, crouch walking, and forward-facing ladder movement. Releasing and pressing melee again puts the target down. If flex is still held, the combination keeps trying to pick up a nearby eligible target on later frames; this is why the controls require releasing both buttons before pressing melee alone.

An existing carry lasts until shared time-stop recovery finishes or a cleanup condition occurs, such as Jotabro's death/incapacitation or the enemy's death. Expiry of the carrier's own multiplayer permit freezes the carrier without immediately putting the enemy down. Wall sliding, wall climbing, ledge flips, hanging, and ziplines end carrying and return pose selection to the native path. Body and foreground arms use source mappings; the enemy follows shoulder offsets. Release restores only its original depth and ends following, without resetting its horizontal/vertical coordinates or velocity. If shared time stop continues, the enemy remains frozen at the release position.

The following 20 Utility Mod menu presets have been tested individually. This table describes validation coverage; the code does not use a preset whitelist.

| Group | Menu presets |
| --- | --- |
| Standard armed enemies | Mook, Riot Shield Mook, Grenadier Mook, Bazooka Mook, Suicide Mook |
| Special soldiers | Strong Mook, Scientist Mook, Scout Mook, Treasure Mook, Ninja Mook |
| Flight and command | Jetpack Mook, Jetpack Bazooka Mook, Skinned Mook, Mook General, Alarmist |
| Dogs and hell enemies | Attack Dog, Hellhound, Undead Mook, Undead Suicide Mook, Warlock |

These presets share the Mook inheritance chain and remain subject to native light-weight and non-impaled requirements. Similar names do not make large variants eligible. Xenomorphs and their brain-controlled variants retain their native non-throwable restrictions.

## Stand pursuit, damage, and vehicles

### State and hits

`StandAttackState` controls the hold threshold, barrage frames, and hit rhythm; `StarPlatinum` coordinates pursuit; `StandVisibilityState` controls appearance and fading. The hold threshold is 0.25 seconds, appearance takes 0.1 seconds, and 5 idle seconds lead to a 0.8-second fade. Search uses `(owner.X, owner.Y + 8)` and a radius of 57.6 game units, measuring the closest point in each target's hit region. Living enemies take priority over intact corpses. Unit, damage-receiver, and projectile search/hits ignore doors and walls; terrain and ordinary objects retain occlusion checks. The fist must contact the target's hit region.

`UpdateHold()` clears the hold timer when it samples a released button or `allowed=false`. Each new barrage still requires a continuous 0.25-second hold when the stand is already visible. `Jotabro.Update()` allows barrage only when alive, not using a special, not performing melee, not carrying, and not incapacitated. While paused, at `timeScale <= 0`, or unable to act during time stop, it does not call `StarPlatinum.Step()`: hold, normal visibility, and pursuit timers are retained, then advance or reset according to current input when updates resume. Resummoning during fade-out converts the remaining fade-out proportion into appearance progress instead of restarting from full transparency.

Barrage loops through source frames 3–13 at 0.02 seconds per frame, applying 2 base damage on frames 3, 6, 9, and 12. Dropped frames do not generate catch-up hits. `StandBarrageTiming` uses a -50 dBFS threshold to find the first and last active samples of each voice loop, then moves the end boundary 0.2 seconds earlier. Punch requests stay active throughout this continuous interval; short syllable gaps do not stop them. The current loop is approximately 4.023 seconds, with about 266 milliseconds of combined leading/trailing pauses.

`PunchCombat` traverses native units, damage receivers, and `Map.damageableProjectiles`, preserving team, range, invulnerability, active-state, intact-corpse, and per-punch deduplication checks. Gibbed `destroyed` objects leave pursuit immediately. Missiles and saw blades are pursued automatically only during time stop; their cached targets are cleared afterward. Fist contact can still hit them in normal time.

Each normal-punch or stand `Hit()` evaluation damages at most one living `Unit`. Knife uses the `single` branch, preferring living targets and then selecting the nearest within that category. Corpses, projectiles, and independent damage receivers without a `Unit` follow their own hit/deduplication rules. Overlapping ranges do not mean all living units are damaged together. Punch and stand damage pass through `ValueOrchestrator.GetModifiedDamage()` for native damage multipliers. The knife's `Knifed` path submits its base 4 points directly, then native receiving rules apply. Normal punches and knives submit only a 0-damage knockback to intact corpses; the stand submits damage that can gib them.

`CollisionDamageTarget` deduplicates the same receiver and `BossPiece.connectedPieces` within one punch. Time stop skips native `Update()` resets, so `FrozenDamageFrames` clears the previous `DamageRelay` record on the first damage call of a new rendered frame and resets `BossPiece.damagedThisFrame` per piece. Same-frame deduplication remains intact; each collider hit does not reset it again.

`StandVoice` pauses character voices when the character lacks a movement permit. `StandVoiceEnvelope` fades the barrage voice in over 0.04 seconds and out over 0.22 seconds. Releasing fire immediately ends punch requests; the audio fade causes no further damage.

### Explosions and damage forwarding

`StandHitProjectileRPC()` passes the projectile's own `playerNum` to `Map.DamageProjectile()`, invoking native death/explosion handling with zero delay. `Rocket.Damage()` uses this number to set the explosion team; preserving the hostile number lets native rules damage Jotabro or the stand.

`StandDamageProxy` forwards stand damage to Jotabro, uses Jotabro's invulnerability protection, and creates no independent networked health. Registration follows `StandVisibilityState.Visible`: `Appearing`, `Visible`, and normal `Disappearing` all receive damage, while `Hidden` does not. Transparency does not determine hit-region validity. Death or vehicle entry calls `StarPlatinumVisual.Die()`, immediately applies `Refresh(false)`, and leaves only a visual exit animation.

The proxy's `Update()` checks acid-pool contact separately. On the owning client, while Jotabro is alive, vulnerable, not already covered in acid, unpaused, and able to act, it queries the nearest acid pool within 2 units of `(X, Y + 8)`. At `fullness > 0.2`, it forwards `Damage(0, DamageType.Acid, ...)`. A value of 0 does not suppress the acid effect: native `TestVanDammeAnim.Damage()` still enters the acid branch, so Jotabro can be covered without touching the pool himself.

`JotabroKnockback` intercepts `Knock()` for `Explosion`, `Fire`, and `Plasma` while shared time stop is active. `Damage()` still runs native damage handling, then restores the previous `xI`, `xIBlast`, and `yI` if Jotabro survives. This suppresses added impulses while preserving existing velocity; it grants no extra damage immunity.

### Death and vehicles

Death or vehicle entry stops barrage, unregisters the damage proxy, and lets an independent `StandDeathFade` finish the exit. Exit preserves the current visibility-transition progress. A full fade is 0.8 seconds; an existing fade or incomplete appearance does not guarantee another full 0.8 seconds. `StartPilotingUnit()` also ends carrying, and exit animation can finish after the pilot is disabled. `DischargePilotingUnit()` creates a new hidden stand. Resummoning after vehicle exit has not completed gameplay validation.

## Time stop and multiplayer interfaces

### Timing and world freezing

`TimeStopController` uses `HarmonyPrepare` to install time-stop frame callbacks and damage hooks when BroMaker loads the character package and runs `PatchAll()`. Its `HarmonyPrefix` retains TimeBro's time-stop response hook. `Jotabro.Awake()` no longer performs this bulk installation on the first spawn, moving that synchronous cost out of random selection and Swap Bros changes. The current dependency assemblies contain 889 eligible game frame callbacks and 4 BroMaker callbacks. World scans still add custom callbacks for the actual character types. Installation time moves to package loading, while texture and audio loading retain their existing behavior. This change has compilation and static checks only. Frame times for the first switch after a fresh game launch have not been measured.

`TimeStopController` coordinates activation, movement, and recovery. `TimeStopWave.EffectDuration` supplies the 1-second activation duration; `TimeStopState` manages phases and movement permits (5 seconds for Jotabro, 2.3 for TimeBro). `TimeStopVisual` times the recovery effect, and the controller resumes the world upon `RecoveryComplete`. Default recovery is 1 second.

In normal time, `AnimateSpecial()` starts with 8 throwing poses. The fifth frame (`frame == 4`) calls `UseSpecial()`, consuming ammo and starting the 1-second activation phase. A response inside an existing time stop calls the ability entry point directly from the controller, without waiting for those throwing poses. If the owner detects missing activation voices or the activation sound effect, it neither consumes ammo nor activates the ability.

`beforeAwake.originalSpecialAmmo` defaults to 3, followed by inherited `TestVanDammeAnim.Awake()` and `Start()` logic. Native `ProcGenGameMode.UseProcGenRules` can change default capacity to 6. Spawn logic can also load existing ammo or choose full/0 ammo using `brosStartWithFullSpecials`. A configured value of 3 does not guarantee 3 charges at spawn in every map and mode.

Releasing and pressing special again while your own movement permit is valid begins shared recovery without consuming more ammo. Holding the original activation press does not cancel it. See [gameplay](../README.en.md#ending-early-and-multiplayer-responses) for multiplayer permit rules.

`TimeStopState.Advance()` pauses existing permit countdowns during a new Jotabro activation. TimeBro joins directly through `RespondAsTimeBro()`, without a new activation effect or a native `TimeBroBoostHeroes()` call that would unfreeze ordinary teammates. An expired permit can be renewed by spending a charge during the shared movement phase. On Jotabro's death or destruction, `EndOwnedBy()` revokes his permit. Recovery starts when no activation is pending and no valid Jotabro permit remains. The controller advances with `Time.unscaledDeltaTime` and stops while paused or at `timeScale <= 0`.

`TimeStopWorld` identifies objects whose frame callbacks must freeze. The controller intercepts those callbacks and freezes animations, particles, and rigidbodies; `TimeStopShaderClock` freezes the clocks of supported materials. Movement permits are managed separately. `DisableWhenOffCamera` can still wake a newly visible Mook so native `Start()` places it on the ground, while subsequent character and AI updates stay frozen. Legacy `ParticleEmitter` warning CS0618 is suppressed only in the compatibility code that needs it.

`WallOfGuns` does not inherit `BroforceObject`. It and its child controllers are explicitly included to pause opening delays, shaking, extension and retraction, then continue after recovery. GR666's large grenade uses the Boolean-returning `Grenade` and `Shrapnel` `Update()` methods; existing frame interception freezes both movement and the fuse.

Visuals use Neo's native distortion, two white rings, monochrome grading, and original colors for permitted characters. Rings expand beyond the screen before the final grading transition. Game screen effects must be enabled. Recovery duration is `TimeStopWave.EffectDuration / Clamp(releaseEffectSpeed, 0.25, 4)`, or 0.25–4 seconds. Everyone unfreezes after this effect finishes. The parameter comes from the most recent caster's `beforeAwake.releaseEffectSpeed` and changes neither the 5-second movement permit nor audio speed.

`TimeStopVisual.OnGUI()` draws the progress line below the most recent caster's special icon. It reads `TimeStopState.Remaining`, the maximum remaining duration among Jotabro permits, to display shared progress. TimeBro does not extend this line, and other players have no separate progress line.

`DeferredFinishTriggers` records living, permitted characters entering area triggers in `LateUpdate()`. A trigger is eligible if it contains at least one `LevelEndSuccess`, `LevelEndSuccessSilent`, `GoToLevelSilent`, or `SilentlyFinishWorldMapCampaign` action. After the world resumes, it calls `ExecuteTrigger_Networked()` if the recorded character is still alive and the trigger is valid under the same trigger manager; the character need not remain in the area. This entry point handles the whole trigger: all actions passing native host-ownership and Brotality checks enter the native queue, including actions unrelated to level switching. The four action types only select triggers. Other ordinary triggers freeze during time stop and resume normal condition evaluation afterward; crossings during the freeze are not recorded for them.

### Synchronization entry points

| Interface | Responsibility |
| --- | --- |
| `PublishStandPose()` → `StandPoseRPC()` | Synchronizes stand visibility, barrage requests, transition progress, offset, and facing; the owner submits damage |
| `StandHitProjectileRPC()` | Runs native projectile damage and explosions on each peer |
| `StartTimeStopRPC()`, `EndTimeStopRPC()` | Synchronizes movement permits and shared recovery |
| `MookPickupInputRPC()`, `BeginMookPickupRPC()`, `EndMookPickupRPC()` | Synchronizes combination input, the carried target, and release |

These are implementation entry points, not evidence that two-client multiplayer, late joining, or abnormal networks have passed validation.

## Animation, portraits, and HUD

### Atlases and animation mappings

| Resource | Format |
| --- | --- |
| `sprite-patch.png` | 244 logical body slots, deduplicated by action |
| `sprite-parts.txt` | Each line stores the original slot, shared pose slot, complete-body variant, and a 128-byte punch mask |
| `gun-patch.png` | Normal punches, carrying arms, and chain masks packed in 20 columns |
| `gun-parts.txt` | First 4 columns: runtime slot, shared cell, and enemy offsets; optional fifth column: native arm base for a gold-chain mask |
| `mook-pickup.txt` | Source-frame durations in seconds; the first 6 frames are proportionally compressed at runtime |

Shared cell numbers still use a logical stride of 32 columns. The [character artwork guide](../aseprite-source/Readme.en.md) covers per-action slots, body-part layers, and editing constraints; the [Star Platinum guide](../aseprite-source/05_替身_白金之星/Readme.en.md) covers the stand atlas. Verify atlas export and runtime reachability separately.

### Dual portraits and special icons

`StandPortrait` maintains dual portraits independently to avoid delayed initialization during helicopter entry. The stand portrait has normal/attacking cells in its top row and RGB at 20%, with unchanged alpha, in the bottom row. Fully hidden stands use the dark row. Portrait spacing is 24; lives, the player name, and fuel sit outside both portraits. The special-icon row translates as a group to align its first icon's inner mesh edge with Lives, retaining icon spacing. Local mesh bounds are transformed to world coordinates, including BroMaker offsets, even when zero ammo hides the icons. Layout handles parent transforms, scaling, and mirroring, and restores text, fuel and icon positions when characters change. Compilation and controlled coordinate tests passed; in-game behavior remains for the user to verify.

Both portrait sources have been shifted down 1 pixel. Lives and the player name leave a 2-pixel gap from the portrait's outer edge. Time-stop icons use a 16×16 canvas, 15-unit center spacing, and a horizontal offset of 16. The pause symbol is shifted up 1 pixel and its central cyan-blue pixel left 1 pixel. TestMod's local HUD scale is independent of the character's default configuration.

### Introduction artwork

The source is a single 192×224 frame with foreground and background layers exported as `intro-portrait.png` and `intro-stand.png`. After the native texture is bound, `IntroPortrait` copies Jotabro's material and creates its own mesh. Following a 0.35-second delay, the background fades in and moves left by 24 source pixels over 0.95 seconds.

The details page reads the transparent `intro-portrait.png` and `intro-stand.png` layers and composites them into a temporary menu texture in memory, with Jotabro in front of Star Platinum. The release package contains no duplicate composite PNG. The introduction keeps its separate layered animation mesh.

Jotabro remains in front. Both layers use the same sorting order, while the background's world Z stays at Jotabro's Z plus 0.001, preventing entrance tilt from reversing occlusion. Vertex alpha preserves native material blending and exit fading. Skipping, finishing, or cleaning up releases only the component's own objects, materials, and mesh.

`HasHarmonyPatch=true` lets BroMaker install hooks when loading the assembly. The introduction hook only targets Jotabro's dedicated texture, so menu replay works before a character instance has spawned. The compatibility entry point below handles first-spawn introductions. See [custom campaign](#custom-campaign) for unlock changes during upgrades.

When `StoredHero.LoadBro` returns Jotabro with `LoadHero.playCutscene` set, `FirstSpawnIntro` calls the native custom-introduction entry point for the current variant and consumes the flag before BroMaker 2.6.2's invalid `CustomHero` cast. This compatibility ships in the character package and leaves ordinary respawns and other characters alone. Remove it once the minimum framework version reads this variant through `ICustomHero`.

## Shader resources

Normal builds use the 4 asset bundles already in `_Mod/shaders/`. To regenerate them, install UnityPy 1.25.4 and run:

```powershell
python .\tools\Build-WorldShaders.py 'Path\To\Game\StreamingAssets'
```

The generator changes native shader clock bindings to private names, updating metadata and equal-length identifiers inside compressed programs while preserving instructions, properties, and rendering state.

## Validation scope

Compilation, static checks, controlled gameplay samples, and full acceptance are distinguished below. Unverified boundaries remain open.

| Area | Existing coverage | Limits |
| --- | --- | --- |
| Build and release | Current version 1.0.7 has passed compilation, packaging, version-attribute checks, and consistency checks for all 29 runtime files against the archive and deployment | Not gameplay acceptance |
| Custom campaign | Native XML deserialization and compression round trips pass; the three updated levels retain their original contents with only forced character selection and final unlock triggers added | Static validation; spawning, level transitions, unlocking, replay, and upgrades need gameplay testing |
| Menu portrait | Combined portrait matches the foreground/background pixel composition; verified the installed BroMaker menu entry point | Static validation; actual menu rendering needs gameplay testing |
| Wall time stop | Earlier offline checks and controlled local native-wall samples confirm that walls spawned before and during time stop retain their height and resume opening afterward | Full boss fights and two-client multiplayer not covered |
| GR666 large grenades | Earlier native `MechGrenadeHole.bigGrenade` prefab samples spawned before time stop and near the player during time stop retain their fuse and position, then explode after recovery; early explosions were not reproduced | Cause of the reported early explosion remains unconfirmed; attacks, chain reactions and multiplayer were not tested |
| First-spawn introduction compatibility | Offline regression covers the legacy cast failure, selected variant, flag consumption, ordinary respawns, and other characters; a temporary local offline first-use marker triggered one Jotabro introduction through normal spawning, with no repeat on ordinary respawn, a living character, and cleared spawn flags | Fresh-save unlocking and multiplayer untested; an extra P2 joined during simulated skipping and was removed, so that input is not single-player acceptance |
| Core carrying | 20 real local prefabs, individually driven through game input for living pickup, following, manual release, and time resumption | Controlled platform; does not replace full natural levels or two-client synchronization |
| Carrying movement and selection | Both input orders, running, dashing, low-ceiling crouch walking, forward-facing ladders, and release at natural ending; corpses and real heavy enemies nearby did not mask eligible targets | Representative movement/special-state samples, not every combination; impaled-target filtering checked offline |
| Special enemies | Shield/weapon layers and dog carrying; native jetpack takeoff followed by freeze/release; death-timer freeze and resumed explosions for both suicide variants after release; undead resurrection after release and death; Skinned Mook pickup/release through input after native attachment was preset; Warlock carrying with an existing summon portal and resumed summoning | Treasure Mook used a real prefab clone registered with a local ID; attachment and flight positions included scripted setup, not full natural-level or multiplayer acceptance |
| Other mechanics | Existing static and targeted gameplay samples cover some animation pairing, introduction artwork, missile pursuit, and explosion damage forwarding | Not acceptance for full levels, bosses, or all character states |

Full levels, bosses, two-client multiplayer, late joining, abnormal network conditions, and resummoning after vehicle exit still need gameplay testing. The reported introduction portrait replay on rescue has no confirmed cause yet.
