# Jotabro

[简体中文](README.md)

Assets provided by Discord user **@tongli0800**.

Current version **1.0.7**, updated 2026-12-17. Jotabro is based on the original Neo and retains running, jumping, dashing, rolling, wall climbing, ladders, ziplines, and ledge flips. His main abilities are punches, Star Platinum's barrage, and time stop.

[Installation and updates](Release/README.en.md) · [Mechanics and development](docs/development.en.md) · [Character artwork](aseprite-source/Readme.en.md) · [Star Platinum artwork](aseprite-source/05_替身_白金之星/Readme.en.md)

## Custom campaign and unlocking

The package includes **Jotabro's Vengeance**, a three-level campaign credited to **Airmongsity**. Open **CUSTOM BROS** from the main menu, select **Jotabro**, and choose **PLAY UNLOCK LEVEL**. All three levels use Jotabro. Completing the third level plays his introduction and unlocks him; the first two levels do not unlock him early. This version uses campaign completion rather than a rescue count. The campaign remains available for replay after unlocking.

Upgrading from an older Jotabro version that was immediately available locks the character again; complete this campaign to unlock him. This update changes the campaign filename and unlock path to `Jotabro's Vengeance.bfc`, so completed records tied to the previous path do not carry over. Later updates retain completed records while the unlock method and map path stay unchanged. For migration from the former Jotaro name, see [installation and updates](Release/README.en.md#installation-and-updates).

## Controls

Use the action bindings configured in the game.

| Input | Effect |
| --- | --- |
| Tap fire | Jotabro punches |
| Hold fire continuously for 0.25 seconds each time | Request Star Platinum's barrage; a hidden stand must also appear over 0.1 seconds |
| Release fire | Stop stand damage immediately; fade out after 5 seconds of inactivity |
| Melee / knife | Native melee and hold-to-throw behavior |
| Hold knife for more than 1.5 seconds | Toggle the stand once; continuing to hold enters high five on the native timer. Release knife to rearm |
| Special | Start time stop, consuming 1 charge; the default configuration is 3, with spawn ammo determined by the map and mode |
| Release and press special again while your own time-stop movement permit is valid | End the shared time stop early without consuming another charge |
| During your time-stop movement phase, press melee + flex near an eligible target | Pick up the enemy directly, in either button order, without waiting for the native throw hold |
| After pickup, release both buttons, then press melee alone | Put the enemy down; releasing both buttons alone keeps carrying it |

## Punches and melee

Jotabro's punch deals **5 base damage** to enemies; knife melee deals **4**. Solid walls block hits. Each hit evaluation damages at most one living unit, and the same punch or melee attack does not damage the same target twice. Independent boss parts retain their native rules. Punches and knives can knock intact corpses back; the stand's barrage supplies damage that can gib them.

Punch and knife hits retain a 45% chance to trigger the short Ora voice. Each character must wait at least **0.1 seconds** from the start of one playback before another can begin, measured in real time.

These are base values. Actual health loss still depends on game mode, armor, invulnerability, and weak-point rules.

Tapping fire on a zipline keeps Jotabro attached and plays a dedicated attack animation. Holding fire can still summon the stand. Melee, special actions, detaching, or incapacitation ends this attack.

Tapping melee and using flex alone retain their existing behavior. Switching to flex or another gesture during melee first ends melee, then starts the gesture, preventing a lingering melee state from leaving Jotabro suspended in the air. Holding melee near an enemy that the original game allows you to throw still throws it. Time-stop carrying uses the combination below.

## Star Platinum: summoning, pursuit, and barrage

Holding knife for more than 1.5 seconds manually summons or dismisses the stand. Holding flex at the same time or carrying an enemy resets this timer. Manual summoning retains the five-second idle fade. If fire is held during a toggle, release it before holding again to request another barrage.

Hold fire to summon the stand; it starts its barrage after fully appearing. Releasing fire while able to act, or an interruption by melee, special startup, carrying, or incapacitation, resets the hold timer. Starting another barrage requires a fresh continuous 0.25-second hold even when the stand is already visible. Pausing or freezing Jotabro also pauses the hold timer and normal appearance/fade timers; processing resumes with the current input state. Summoning during fade-out reverses into appearance from the current transition progress.

When not punching, the stand plays its advance animation based on Jotabro's actual movement. It idles when he stops or presses against a wall without moving.

| Property | Rule |
| --- | --- |
| Search range | Radius of 57.6 game units, centered 8 units above Jotabro's position |
| Target selection | Prefer living targets, then intact corpses; can turn to attack behind Jotabro |
| Doors and walls | Can pursue through them; the fist must still contact the target to hit |
| Hit damage | 2 base damage per hit, at most one living unit per evaluation, using native damage rules |
| No target | Punch in front of Jotabro; terrain and objects within fist reach can be destroyed |
| Stopping and hiding | Releasing fire stops damage immediately; after 5 seconds idle, fade out over 0.8 seconds |

A sustained barrage follows the active interval of each Ora voice loop. Brief gaps between syllables do not stop individual punches. During the pauses at the start and end of each loop, the stand remains visible and Jotabro does not insert his own punch. Releasing fire stops damage immediately while the Ora voice fades out over approximately 0.22 seconds. Dropped frames do not produce catch-up hits. An intact corpse leaves pursuit immediately when it reaches the native gib threshold.

### Missiles, saw blades, and damage

During time stop, the stand actively pursues destructible hostile missiles and saw blades. In normal time, these can only be hit by fist contact. Pursuit of these targets stops when time stop ends. Friendly or indestructible projectiles retain their native restrictions.

Destroying a missile immediately runs its native explosion and preserves its hostile team. Damage received by the stand is forwarded to Jotabro, including explosion damage at the stand's position. Summoning it grants no additional invulnerability; Jotabro's own invulnerability protection still applies.

The stand can receive damage while appearing, fully visible, or normally fading out. It leaves damage handling only when fully hidden. Death or vehicle entry removes its damage region immediately; the remaining fade is visual only.

The stand touching an acid pool can also cover Jotabro in acid, even when Jotabro never touches the pool.

After Jotabro dies, the stand stops attacking, fades out in place, and is cleaned up.

## Special ability: time stop

The default configuration is **3 charges**, with 1 consumed per successful activation. Spawn ammo follows the map and game mode: it may start at 0 or use an existing remaining count, and some modes adjust the default capacity. Refills use the original ammo rules. In normal time, pressing special first plays a startup animation using the throwing poses, followed by this default sequence:

| Phase | Duration | Players and world |
| --- | --- | --- |
| Activation effect | 1 second | All players and the world freeze while white rings, distortion, and color grading expand |
| Movement phase | 5 seconds | Characters with permission can move and attack; ordinary teammates and the world stay frozen |
| Recovery effect | 1 second | Everyone freezes again; the world resumes after the effect finishes |

A white line below the most recent Jotabro caster's special icon shows the shared time stop's remaining movement time. Individual multiplayer permits are described below. Pausing also pauses the ability sequence, progress line, and audio.

Time stop grants no additional invulnerability; native damage rules still apply. During time stop, Jotabro suppresses new knockback impulses from explosion, fire, and plasma damage while preserving his previous velocity if he survives. Enemies entering view for the first time complete their native ground-placement initialization, then remain frozen.

White rings and distortion require the game's screen effects to be enabled. Activation voices and sound effects play independently and do not extend the activation phase.

Entering certain level-end or level-switch areas during time stop is recorded. Once the world resumes, if the character is still alive and the trigger is still valid, that trigger's whole action group runs under native rules, including any other actions in it. Ordinary map triggers remain frozen during time stop.

### Ending early and multiplayer responses

After casting time stop, release and press special again while your own movement permit is still valid to begin recovery early. This also works with 0 charges remaining. Holding the original activation press does not immediately cancel it, and early ending is unavailable during activation or recovery. Once your permit expires, another special press follows the joining rules below. Ending early plays the designated counter voice instead of the natural recovery sound, and also works during pickup or carrying.

In the current implementation, a Jotabro or TimeBro with no movement permit, or an expired permit, can press special again during the shared movement phase and spend a charge to join. Jotabro joining plays another 1-second activation effect: everyone freezes and existing permit timers pause. Afterward, the new caster receives an independent 5 seconds. TimeBro receives a 2.3-second permit directly, without a new activation effect.

Natural ending follows the last valid Jotabro permit; TimeBro does not sustain world time stop by himself. Jotabro's death or destruction revokes his own permit; shared time stop continues while another Jotabro still has one. Ending early clears all other permits for this shared time stop. These multiplayer rules have not completed systematic testing across two real clients.

## Carrying Mooks during time stop

During a time-stop phase in which you can move, approach a living enemy that is not impaled and meets the native throw eligibility rules, then press **melee + flex**. The buttons can be pressed together or in either order. The combination picks the enemy up directly and lifts it overhead in approximately **0.15 seconds**. Active horizontal movement and facing are briefly locked during startup and resume when the overhead pose is reached.

Eligible targets include ordinary light soldiers, dogs, undead enemies, and warlocks. Selection skips corpses, heavy enemies, and other invalid targets before looking for a nearby eligible enemy. A Skinned Mook attached to Jotabro's back takes priority. The 20 individually tested menu presets are listed in the [development guide](docs/development.en.md#time-stop-carrying).

You can release the combination after pickup. The enemy retains its frozen pose and moves with Jotabro. Both Jotabro and the stand stop attacking while carrying. In multiplayer, expiry of your own movement permit freezes Jotabro and his carrying state together; it does not automatically end carrying until shared time-stop recovery finishes.

To put the enemy down, first release both buttons, then press melee alone. If both buttons remain held after release, Jotabro keeps trying to pick up a nearby eligible target. Putting down only ends following; it does not move the enemy to the ground. While shared time stop is still active, the enemy stays frozen at its release position.

| State or action | Result |
| --- | --- |
| Running, ground dashing, crouch walking, or facing forward on a ladder | Keep carrying; the enemy and arms follow the movement |
| Stopping or a normal jump | Keep the overhead carry |
| Release both buttons, then press melee alone | Put the enemy down |
| Shared recovery finishes, Jotabro dies or is incapacitated, or the enemy dies or is destroyed | End carrying |
| Wall sliding, wall climbing, ledge flips, hanging, or ziplines | End carrying and return to the corresponding native animation |

## Display and settings

Star Platinum's portrait appears next to Jotabro's, switching between normal and attacking expressions. It dims when the stand is fully hidden. Lives, the player name, and the vehicle fuel bar sit outside both portraits.

The introduction uses the title `Jotabro` and subtitle `Yare Yare DAZE`. Jotabro stays in the foreground while Star Platinum fades in behind him and moves left. The **CUSTOM BROS** details page directly shows the complete portrait of both characters. The introduction plays automatically on the first unlocked spawn and can be replayed from the character's details menu. The character package includes compatibility for BroMaker 2.6.2's first-spawn introduction.

Set `beforeAwake.releaseEffectSpeed` in `Jotabro.json` to adjust time-stop recovery speed. The default is `1`, clamped to `0.25`–`4`. This changes both the recovery effect and the frozen recovery duration (0.25–4 seconds), without changing the 5-second movement phase or audio speed. Texture, layout, and configuration details are in the [development guide](docs/development.en.md#animation-portraits-and-hud).

## Validation scope and known issues

The current package has passed compilation, packaging, native campaign parsing and compression round trips, comparison of all three levels, menu portrait pixel composition, and consistency checks for all 29 runtime files. The custom campaign and menu portrait have not been tested in game; character spawning, level transitions, unlocking, replay, and upgrades still need gameplay testing.

Earlier controlled gameplay samples cover the first-spawn introduction, carrying and some movement states for 20 enemy types, and time-stop recovery for native walls and GR666 large grenades. See the development guide's [validation scope](docs/development.en.md#validation-scope) for coverage and limits.

Full levels, bosses, two-client multiplayer, late joining, abnormal network conditions, and resummoning after vehicle exit still need gameplay testing. Reported early GR666 grenade explosions were not reproduced, and the introduction portrait replaying on rescue has no confirmed cause yet.
