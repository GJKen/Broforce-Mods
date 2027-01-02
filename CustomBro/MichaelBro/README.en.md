# MichaelBro (Michael Myers)

[简体中文](README.md)

Version **1.0.0**. Michael Myers from *Halloween*, registered as the independent character **MichaelBro**. Available immediately in **CUSTOM BROS**. Based on Jotabro's Neo foundation and contact routing; compiled independently without requiring or replacing Jotabro.

The supplied reference artwork is in `../角色参考/sprites/`. Artist attribution is not yet confirmed. Editable production artwork lives in `aseprite-source/`.

[Installation and updates](Release/README.en.md) · [Mechanics and development](docs/development.en.md) · [Artwork and slots](aseprite-source/Readme.en.md) · [Local materials (Chinese)](docs/MATERIALS.md)

## Controls

| Input | Effect |
| --- | --- |
| Fire / hold | An initial 0.36-second slash, then looping combos; four sweeps per combo, each dealing 8 base damage to at most three enemies |
| Melee / knife | Throw a chef knife for 6 base damage; animal platforms such as pigs use native knife animation and hits |
| Hold melee / knife for more than 1.5 seconds | Enter the native high-five hold after the current melee action finishes; release to lower the hand |
| Special | Spend one charge for six seconds of Slaughter, marking and panicking enemies currently on screen; default capacity is three charges |
| During Slaughter | The hero remains normally visible and detectable, with a dark blood-red outer silhouette, pulsing on cast and flashing for about 0.45 seconds per marked kill; swings deal 8, thrown knives 6, movement is 35% faster and attacks 50% faster (about 0.24 seconds per swing), knockback is reduced; each marked kill adds 1 second |

## Attacks and melee

Damage values are base values; native armour, invulnerability and boss phases still apply. Each sweep damages at most three distinct units and checks wall obstruction, with separate target records for each of the combo's four sweeps. Releasing fire finishes the current action and stops the loop. During Slaughter, slashes and thrown knives launch ordinary enemies forward and upward into a free fall. Heavy enemies and bosses retain their native receiver rules. Terrain and scenery receive separate, lower damage. Native movement, ground dashing, rolling, climbing and ziplines remain available. Neo's air dash is disabled; Stand, time stop and bullet reflection are absent.

Ordinary ground, airborne and rope melee throws a chef knife. On pigs and other animal platforms, melee uses the native knife animation and hit lifecycle, including dead pigs' native knife reaction. This animal branch has passed offline regressions; the live reaction remains unverified.

## Slaughter

Slaughter grants no extra health or invulnerability. Some explosions after killing a suicide mook follow native friendly-damage rules; surviving inside the visual blast does not establish hero invulnerability. See the [native explosion notes](docs/development.en.md#damage-and-native-explosions).

Pressing special while Slaughter is active does not spend a charge or refresh the timer. A dark blood-red outer silhouette inspired by Predabro fades in and out over about 0.9 seconds on casting. Each credited marked kill during Slaughter triggers a quick 0.45-second fade in and out, then the outline hides again. It fades through three soft pulses over the final three seconds. The body and arms are composited before tracing, excluding internal seams and enclosed cavities. No numeric countdown is displayed. Enemy marks play their thirteen reference frames left to right and hold the last frame until death, including after the skill expires. Only this character's credited marked kills during Slaughter extend the timer, once per target, with no six-second cap. Late kills cannot reactivate the skill. Death, piloting and character destruction clean up its effects and marks.

The casting pulse and kill flashes have separate clocks; the middle of the skill has no persistent outline. Dark, middle and bright reds sampled from ground blood blend through the effect. The final three seconds always show one flash per second, fading up and down with a clear dark gap, even without a marked kill. Rapid kills smoothly retrigger the short flash, while kill extensions move the three expiry pulses to the new final three seconds.

During Slaughter, native panic away from the hero refreshes every 0.5 seconds for enemies currently on screen, passing a two-second duration. Unmarked enemies entering view are affected without adding marks. Native immunity and special-state restrictions still apply. The hero remains detectable. Running arms follow the body phase as Broctor Death does; crouching and crouch walking use separate arm poses.

Spawn audio plays once per character appearance. Skill audio follows intro → middle loop → ending, extending the loop with kill rewards. A reward during the ending crossfades back to the loop before resuming the remaining ending. Pitch and playback speed stay unchanged; pause also pauses audio, and death or piloting stops it.

## Installation and updates

Install BroMaker **2.6.2** and its dependencies. Exit the game and extract `Release/MichaelBro.zip` into the active mod profile, placing the runtime files in `UMM/BroMaker_Storage/GJKen-MichaelBro/`. Keep `GJKen-Jotabro/` untouched. The menu supports the supplied portrait and manual intro playback; automatic first-spawn intros are disabled for the Neo-derived loading path in BroMaker 2.6.2.

## Source and artwork

The project follows Jotabro's directory and partial-class conventions. Character-specific Slaughter code lives under `src/Slaughter/`. Saved Aseprite action files drive the artwork build, and version metadata comes from the runtime manifest. See the [development guide](docs/development.en.md) for build instructions and code entry points. Stand, time stop, carrying and dual portraits are absent from this character's source and package.

See the [artwork guide](aseprite-source/Readme.en.md) for editing conventions and action slots. Identical body and arm poses share compact atlases and mapping tables; builds read saved Aseprite sources. The complete runtime file list is documented under [package contents](Release/README.en.md#package-contents).

## Validation scope and known issues

Compilation, artwork dimensions, action cells, swing timing and Slaughter state tests have passed. Tests cover held combos, contact stages, dropped frames, interruptions, pause, active recasts, expiry and cleanup. Character selection, actual rendering, full levels, bosses and two-client multiplayer still require live-game validation.
