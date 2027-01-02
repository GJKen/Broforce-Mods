# MichaelBro development guide

[简体中文](development.md)

[Gameplay](../README.en.md) · [Installation](../Release/README.en.md) · [Artwork](../aseprite-source/Readme.en.md) · [Local materials (Chinese)](MATERIALS.md)

This guide covers build commands, code responsibilities and validation limits. Controls are documented in the gameplay guide. The common directory layout and partial classes follow Jotabro. Character-specific Slaughter code lives independently under `src/Slaughter/`.

## Layout and dependencies

High-five hold displays source frames 1–2; release displays frames 3–6. Native bubble timing and high-five checks remain active, and a successful check keeps the native release pose. Body/arm editor previews use the runtime layers and offsets but are excluded from export. Inspect both previews and runtime assets instead of inferring a complete character from the body frame alone. Compilation, controlled pose tests and source-to-atlas pixel checks for all 328 body/arm mappings passed; in-game behavior remains for the user to verify.

`PressHighFiveMelee` handles the native forced high-five request after a hold longer than 1.5 seconds, avoiding Neo's discarded flag and repeated knife throws. Short presses retain the existing melee path. The request waits for an active melee to finish and respects death, native action restrictions and dash state. `StartHighFive` resets the animation clock and offsets the `t` added later in the same update, preventing idle timing from replacing the first raising pose before the frame ends. Controlled input regressions cover short presses, a six-second hold and the blocked states. Live state sampling reproduced the skipped pose; temporarily applying the same timing correction showed body slot 17 followed by held slot 18, with no release slots during the hold. This verifies input, state and slot data; visual acceptance remains with the user.

Pressing melee during high-five recovery previously left `releasingHighFive` active in the new knife throw. When `CancelMelee` finished the throw, the character replayed the old recovery starting at body slot 19. Earlier single-hold and raising-pose tests did not cover this interruption path. `StartMelee` now clears the held and releasing high-five states before native dispatch selects a thrown knife or an animal-platform stab. After restarting with the built DLL, live regressions at the normal frame rate and 30 FPS each completed two throws and two held high fives. The second throw returned directly to idle, with no stale recovery calls or invalid slots while holding the key. These checks used input, action calls and sprite-slot data.

| Location | Responsibility |
| --- | --- |
| `src/Character/` | Lifecycle, Neo settings, knife attacks and knockback |
| `src/Animation/` | Body/arm selection, materials, attack timing and full-body poses |
| `src/Combat/` | Obstruction, hit deduplication and native boss receivers |
| `src/Slaughter/` and `Visuals/` | Six-second Slaughter, activation panic, RPC, kill extensions, persistent enemy marks and muted outlines |
| `aseprite-source/` | Saved, editable action files |
| `_Mod/` | Sixteen runtime files, including four WAV files in `sounds/` |
| `Release/` | Current archive, extracted package and installation guides |
| `tools/` | Five production build, export and version scripts |
| `tests/`, `bin/`, `obj/`, `materials/` | Local tests, generated output and reference material |

Build requirements are Windows PowerShell, the .NET Framework 3.5 C# compiler, Aseprite, BroMakerLib 2.6.2, RocketLib and Unity Mod Manager. Runtime assemblies are referenced from the local game installation. Python and Pillow are no longer build dependencies.

## Building and deployment

Copy `LocalBroforcePath.props.example` to `LocalBroforcePath.props`, set the local dependency paths, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build.ps1
```

The build generates local `bin/AssemblyInfo.g.cs` from `_Mod/gz.michaelbro.mod.json`, exports the saved Aseprite actions, compiles the project file list and recursively packages the runtime files and `sounds/` directory into the current release. It never regenerates saved sources, deploys or starts the game. Product version remains `1.0.0`; assembly/file version is `1.0.0.0`.

For a different Aseprite installation:

```powershell
.\tools\Export-Art.ps1 -AsepritePath 'path to Aseprite.exe'
```

Exit Broforce before directly copying all `_Mod/` files to the active profile's `UMM/BroMaker_Storage/GJKen-MichaelBro/`. Keep `GJKen-Jotabro/` untouched.

## Code entry points

| File under `src/` | Responsibility |
| --- | --- |
| `Character/MichaelBro.cs` | Lifecycle, native movement settings and cleanup |
| `Character/MichaelBroCombat.cs` | Slash/throw input, release timing, follow-ups and per-sweep target records |
| `Character/MichaelBroKnockback.cs` | Reduced knockback and bypassing Blade's directional parry while preserving health damage |
| `Animation/MichaelBroAnimation.cs` | Body/arm selection, ladders, throws and skill startup |
| `Animation/MichaelBroArtwork.cs` | Shared atlases, native slot reconstruction and materials |
| `Animation/KnifeSwing.cs` | Slash/combo timing and contact events, including dropped frames |
| `Combat/KnifeCombat.cs`, `CollisionDamageTarget.cs` | Obstruction, scenery, unit and Boss receivers |
| `Combat/KitchenKnife.cs` | Native knife spawning, damage, artwork and embedded handles |
| `Slaughter/SlaughterAudio.cs` | Spawn audio, three skill segments, extensions, pause and cleanup |
| `Slaughter/MichaelBroSlaughter.cs`, `SlaughterState.cs` | Skill duration, multipliers, RPC, marks and one reward per marked target |
| `Slaughter/Visuals/SlaughterVisual.cs` | Casting pulse, marked-kill flashes and expiry pulses |
| `Slaughter/Visuals/SlaughterSprite.cs`, `SlaughterMark.cs` | Native-depth enemy stamps and their thirteen-frame animation |
| `Slaughter/Visuals/SlaughterOutline.cs` | Composited outer silhouette excluding seams and enclosed cavities |

`KnifeSwing` drives the 0.36-second normal attack, accelerated to about 0.24 seconds during Slaughter; damage is resolved on the same update that advances the displayed arm from the raised pose to logical frame 3, the downstroke contact pose. Six saved arm poses map to eight logical frames via `1,2,2,3,4,5,6,1`. The melee key uses `MeleeType.ThrowingKnife`; ground and airborne throws use seven complete body poses at slots 281–287 and release one chef knife on pose 4. `KitchenKnife` applies custom pixels and normal/Slaughter damage of 6/6 before the native projectile's `Fire`, including immediate spawn hits. Slaughter accelerates throw poses, the initial hold and native follow-up holds. Travel and kill attribution retain the native Blade/Bride behavior; unit collision uses the visible 8×4 blade bounds and terrain collision size changes from 8 to 4; speed is horizontal character velocity plus facing direction times 250. Early repeat presses queue without resetting the release guard. Independent arms are hidden during ground and airborne throws; previous stab slots remain as compatibility artwork. `KnifeCombat` and `CollisionDamageTarget` retain native receiver rules. `SlaughterState` owns the six-second duration, stacking 1-second kill extensions and prevention of refreshes while active. Its damage, horizontal movement and attack multipliers are 1, 1.35 and 1.5 while active, reverting to 1 on expiry or cancellation; slash damage is 8/8. Skill duration and reward animation clocks remain unscaled, and native respawn invulnerability remains intact.

Rope throws retain body slot 119–124 from the start of the action and animate arm slots 49–55; a two-hand traversal pose first selects one-hand grip slot 119. The head, torso, legs and left-hand grip remain unchanged. The first two stages now use the right-hand/knife pixels from ground throw poses 1 and 2, without importing the ground body; the separated arm layers then continue the rope throw. Slots 119 and 124 have one deleted preparation pose in the complete editing source and skip that pose at runtime, while slots 120–123 play all seven stages. Release stays on pose 4. Follow-ups and Slaughter use the existing clock. Detaching restores complete-body throws; ceiling hangs retain their state after recovery. Offline regressions cover six bodies, ziplines and ceiling hangs, normal/empowered speed, follow-ups, dropped frames, detaching and interruption. This update has not received live acceptance.

Animal platforms retain the native `BroBase.StartMelee` rule that selects `Knife`. `StartKnifeMelee` cancels the independent slash and enters the native knife lifecycle; `AnimateKnifeMelee` retains native poses and contact. When no living target is available, the native non-gibbing zero-damage corpse hit preserves dead pigs' knife reaction. Ordinary ground, airborne and rope throws continue through the custom `ThrowingKnife` path. Offline target-selection and animation regressions pass; the live reaction remains unverified.

`NebroM` is the BroMaker Neo foundation. No Jotabro DLL, Stand, time stop, carrying, dual portrait or Ora resources are compiled or packaged. Source actions map to slots through `art_actions.lua`; `export_art.lua` reads them without modifying them. Unused knife rows have been removed from production exports.

## Artwork and cleanup

The previous PNG inputs and Python exporter are local historical material. Path mappings are recorded in [MATERIALS.md](MATERIALS.md).

Rope knife throws export directly from `aseprite-source/03_绳索动作/03_完整动作编辑/rope-knife-throw-full_绳索小刀完整动作.aseprite`. The `layers` selection exports torso/left grip to body slots 119–124 and right arm/knife to slots 49–55, shifting the latter down one pixel to compensate for the runtime offset. The duplicate standalone rope-throw arm source has been removed.

`frames` mappings reuse source poses for repeated logical slots. The 768×320 `sprite-patch.png` supplies 251 body slots from 220 unique poses; the 416×160 `gun-patch.png` supplies 77 arm slots from 49 poses, including run slots 32–39, crouch-walk slots 40–47, crouch-idle slot 48, rope-throw slots 49–55, rope-combo slots 104–121 and rope-idle slot 122. Run and crouch arms have independent layered Aseprite sources; the old crossed-knives source is retained but no longer exported. `SyncArms` follows Broctor Death's native running and crouch-walking selection by synchronizing the arm cell with the displayed body phase; attacks retain priority. Long actions are placed first; short actions fill earlier row tails with a one-cell separator. Each `*-parts.txt` row is `runtimeSlot,sharedCell`; shared IDs use a logical 32-column stride while pixel rows use the PNG width. `MichaelBroArtwork` reconstructs the original 1024×512 body and 1024×128 arm layouts in memory. The package contains sixteen runtime files, including four WAV files in `sounds/`; sparse full atlases are no longer shipped. Moving-melee compatibility slots reuse their native source instead of a duplicate file.

Spawned knives disable the native six-frame `AnimatedTexture` and keep the complete flight pose in the first cell of `throwing-knife.png`. The second cell is reserved for the separate embedded hilt, preventing flight animation from selecting the hilt or reading outside the atlas. Exact edge contact between the 8×4 blade and a unit hitbox counts as a hit; invulnerability, team, living-target and deduplication rules retain their existing paths. Native lifetime expiry also creates a white end effect, which alone does not confirm unit damage.

After the first slash, holding fire for at least 0.2 seconds switches the next action into a looping 18-pose combo at arm slots 64–81, exactly matching reference gun-atlas row 3. Thirteen new saved poses reuse five ordinary-slash poses. Sweeps resolve on poses 3, 7, 11 and 15, including every crossed event during a dropped frame. Source frames 4–5, 8–9 and 12–13 in `hold-slash_长按连斩` map to full-action poses 7–8, 11–12 and 15–16. Each downstroke plays one swing sound even when it misses; follow-through poses do not repeat it, and successful hits also play the impact sound. Ordinary swings use volume 1.0; combo swings and impacts use 0.8 to make the swing sounds easier to hear. Release finishes the current action; the next press starts with an ordinary slash. Each sweep accepts at most three distinct units, sharing keys across receiver colliders; scenery does not consume a unit slot.

Rope body slots 119–124 now grip with the left hand and wield the knife with the right. A separate `左手抓绳` body layer retains the original rope legs and facing direction while neutral shoulders align with the original right-hand weapon; other hanging slots remain unchanged. Rope idle slot 122, ordinary slots 96–103 and combo slots 104–121 reuse frames from `slash_普通挥刀` and `hold-slash_长按连斩`. Those sources separate the idle left forearm into `左臂待机`; `hideLayers` excludes it for rope slots while retaining it on the ground. Right-hand and blade pixels remain unchanged. Game-coordinate offsets are `(-1,+1)` at rest and `(0,+1)` during attacks. Old rope weapons and user composites remain as references outside the export plan. Timing, damage, sounds and Slaughter speed share the existing clock. Offline checks cover 162 idle, slash and combo composites across six bodies, normal/empowered speed, detaching and recovery; live acceptance of the left-hand grip remains pending.

During Slaughter, ordinary targets receive a native Knock RPC with facing times 320 horizontal impulse, 180 upward impulse and forced tumble. A prefix on native ThrowingKnife.HitUnits captures the same target, and a postfix applies that launch after native damage; only the owning hero sends the RPC. This preserves native damage, kill credit and embedded-handle rendering. The launch uses free physics without Impale, Stick or enemy parenting, and heavy units retain native rules.

Jotabro's punch cells contain the head and upper body, so its per-pose pixel masks hide the original upper body. Michael's supplied weapon cells contain only arms and a knife. His body retains the original head, torso and sleeves and is shared between resting and attacking states. `SyncArms` overlays the resting or current knife pose without rectangular body erasure. Complete melee and traversal poses hide the independent arms. Standing stab legs come from the idle body layer alone so the idle knife is not copied beside the feet.

During respawn invulnerability, the original `InvulnerabilityFlash` changes `_TintColor` on the body and knife-arm renderers. The base `materialArmless` uses `Unlit/Depth Cutout With Image`; the body's `Unlit/Depth Cutout With ColouredImage` shader renders that tint change. MichaelBro now creates and uses one body material, with `materialArmless` pointing to the same material. Animation no longer switches the body renderer's material, so it cannot replace the per-renderer instance that `InvulnerabilityFlash` modifies. The knife arms keep their own material.

## Skill state, marks and panic

Slaughter spends one charge for six seconds, with damage, horizontal movement and attack multipliers of 1, 1.35 and 1.5. It does not increase damage per hit: slashes deal 8 and thrown knives deal 6. Credited marked kills add one second without a six-second cap, once per target. Active recasts do not refresh or spend charges, and late kills cannot restart the skill. Death, piloting and destruction clear the owner's state and marks.

`MichaelBroSlaughter` shares the caster's on-screen enemy snapshot through RPC. During Slaughter, it reselects visible enemies every 0.5 seconds and calls `PanicSlaughterEnemiesRPC`, applying native `Panic(direction, 2f, false)` independently of marks. Newly visible enemies panic without receiving new marks; native immunity rules apply. Each initially selected enemy receives the thirteen-frame `specialAnim.png` stamp, playing left to right at 30 ms per frame and holding the final frame until death, including after skill expiry. The mark center is at least 12 pixels above the target's feet, keeping its lowest visible edge at least two pixels above them with this atlas's bottommost occupied row at 26. Credited kills during an active skill extend it once per marked enemy; duplicate callbacks and RPCs cannot grant repeated rewards, and late kills cannot restart an expired skill. Death, piloting and character destruction clear this character's marks. `SlaughterOutline` composites the current body and arm masks with their actual sprite positions in a 64×64 buffer, traces only the exterior boundary and excludes enclosed cavities. It rebuilds on pose or offset changes and uses alpha blending for smooth fades; the original renderers retain normal visibility and tint. `SlaughterVisual` handles the casting pulse, short marked-kill flashes and three soft expiry pulses; `SlaughterSprite` draws enemy stamps. No numeric countdown is displayed.

Mark snapshots and panic targets are separate. A new cast also makes surviving earlier marks eligible for rewards again. Enemies entering view during a cast panic without receiving marks. Kill processing validates cast number, active state, living owner and remaining target credit before notifying the visual and audio controllers. Credit survives visual mark removal, so a death message arriving first does not lose the reward. Duplicate kill messages cannot repeat extensions, flashes or audio delays.

## Blood outline

| Phase | Duration | Display |
| --- | --- | --- |
| Casting | 0.9 seconds | Separate sine fade in and out |
| Marked kill | 0.45 seconds total per kill | Rise for 0.09 seconds, fade for 0.36, then hide |
| Middle without another kill | No persistent display | No latched or breathing outline after the first kill |
| Expiry warning | Final three seconds | One fading flash per second, three in total with dark gaps, independent of kills |

`SlaughterVisual.Begin()` resets the visuals for a separate 0.9-second casting pulse with a sine fade. The palette blends native ground-blood samples: dark `#3F0908`, middle `#790B09` and bright `#A90B04`. Casting, kill and warning pulses brighten on fade-in and darken on fade-out. After a credited marked kill, `RewardSlaughterKillRPC` calls `SlaughterVisual.Reward()` to trigger a 0.45-second flash: a 0.09-second rise followed by a 0.36-second fade. The skill middle has no persistent outline. Unmarked and late kills do not trigger a flash. The final three seconds independently show three soft flashes with dark gaps even without a marked kill; rapid kills smoothly retrigger from current opacity, extensions postpone the warning, pause freezes the animation, and death or cancellation clears it. `SlaughterOutline` traces the exterior of the combined body/arm mask and uses `Particles/Alpha Blended` for fractional opacity, replacing separate part borders and the native cutout material.

Rapid kills restart the 0.45-second envelope from current opacity. After the last kill, its pulse fully returns to zero. Casting, kill and warning clocks are independent; overlapping effects use the strongest opacity, capped at 0.9. The warning follows current remaining time, so each one-second reward postpones the final window.

A 64×64 buffer composites body and arms using their current poses, offsets and transforms. Flood fill from outside the canvas traces only the external one-pixel contour, excluding overlapping parts, internal seams and enclosed cavities. The three blood colours interpolate with envelope brightness; normal body and arm colours are preserved. The particle shader doubles its tint, so the material supplies half RGB and alpha to preserve the intended values.

## Segmented audio

| Runtime file | Supplied source | Original length | Playback |
| --- | --- | --- | --- |
| `spawn.wav` | 迈尔斯出场音频.wav | 4.434671 seconds | Once per character `Start` |
| `slaughter-intro.wav` | Revised / 01_开头.wav | 0.795964 seconds | Once per cast |
| `slaughter-loop.wav` | Revised / 02_中间循环.wav | 2.358685 seconds | Original-speed middle loop, extended by rewards |
| `slaughter-outro.wav` | Revised / 03_结尾.wav | 2.956848 seconds | Starts within its remaining-time window and ends with the skill |

`_Mod/sounds/` stores the four original WAV files, using the supplied revised segment set. `SlaughterAudio` runs on a separate object tagged `Unpausable`, allowing it to pause sources when native pause disables the hero. Transitions crossfade over 0.08 seconds with original pitch and speed. Casting fades out unfinished spawn audio.

Audio follows `SlaughterState.Elapsed/Remaining` rather than a fixed independent six-second timer. With no rewards, the nominal middle interval is `6 - 0.795964 - 2.956848 = 2.247188` seconds, with overlaps during crossfades. Rewards in the normal middle postpone the ending without restarting the intro. Rewards during the ending or its return-to-loop delay add one second each to `loopDelay`, crossfade back to the loop while preserving its phase, then resume the unplayed ending at the position matching actual remaining time. Repeated rewards stack.

Pause or zero time scale pauses every source and freezes the reward loop delay. Expiry stops only the skill segments; death and piloting stop all relevant sources, and character destruction or a missing owner destroys the audio object. Packaging and deployment must recursively copy `sounds/`; the complete runtime package has sixteen files.

## Damage and native explosions

Slaughter reduces new knockback to one quarter while preserving normal health damage. During `receivingDamage`, it bypasses Blade's inherited frontal melee parry while retaining native respawn invulnerability. Body and arms remain visible and detectable; no stealth sight or alert patches are installed.

Native [MookSuicide.Gib](../../../Broforce_src/Broforce-Source/MookSuicide.cs) temporarily changes `playerNum` to `10` before `MakeEffects()`, then restores `-1`. The explosion passes that team number to damage checks. In Campaign, [GameModeController.DoesPlayerNumDamage](../../../Broforce_src/Broforce-Source/GameModeController.cs) prevents team `10` from damaging player numbers. A suicide mook killed through this gib branch can therefore explode around a hero without hurting them. This depends on the enemy's death path and grants no MichaelBro-specific immunity; active suicide and other explosion paths retain their own native rules. The character does not change this native explosion process.

## Verification limits

Static compilation, timing/combat regressions and atlas pixel checks have passed. Outline timing tests cover the 0.45-second pulse boundary, hidden idle, smooth rapid-kill retriggers, three expiry flashes, extensions, pause and death cleanup. Controlled audio tests cover source WAV loading, spawn playback, segment transitions, extensions beyond six seconds, repeated late rewards, pause and cleanup. Offline native parry and animation stand-ins cover normal/empowered damage, buffs and expiry, release deduplication and mark clearance.

Live runtime data identified the old persistent-outline latch and confirmed all audio resources are readable. Controlled silhouette samples excluded internal overlap and enclosed cavities. User feedback guides fixes without establishing final acceptance. The subjective 0.45-second effect, panic, running/crouching arms, full levels, bosses and multiplayer still require live confirmation. The earlier knife and respawn observations below do not validate every new mechanism.

The build deployed eleven runtime files. In a `TimeScale=1` `Test Evan2` runtime sample, one MichaelBro slash reduced a nearby MookTrooper's health from 3 to -5. Damage now resolves when the arm enters logical frame 3, after that sprite frame is synchronized. Offline composites covered idle, running, jumping, crouch/crouch-walk, ground dash and hanging: idle slots 0–3 and 24 now share `x=-1`, and jump slots 64–75 use `x=-1`; the other groups showed no matching seam offset. All 251 body slots and 16 arm slots were reconstructed from shared mappings, and all 49 layered body poses preserve their torso/sleeve pixels without rectangular erasure. Full campaigns, bosses and two-client multiplayer remain unverified. In a `TimeScale=1` respawn sample, both body and arm used `Unlit/Depth Cutout With ColouredImage`; while `InvulnerabilityFlash.wasFlashing=True`, both `_TintColor` values measured `0.710`, and the captured frame showed the body and arm brightening together.
