# MichaelBro (Michael Myers)

[中文](README.md)

Version **1.0.0**. Michael Myers from *Halloween*, registered as the independent character **MichaelBro**. Available immediately in **CUSTOM BROS**. Based on Jotabro's Neo foundation and contact routing; compiled independently without requiring or replacing Jotabro.

The supplied reference artwork is in `../角色参考/sprites/`. Artist attribution is not yet confirmed. Editable production artwork lives in `aseprite-source/`.

[Installation](Release/README.en.md) · [Development](docs/development.en.md) · [Artwork](aseprite-source/Readme.en.md)

| Input | Effect |
| --- | --- |
| Fire / hold | An initial 0.36-second slash, then a looping 18-pose combo from row 3 of `gunSprite.png`; four sweeps per combo, each dealing 8 base damage to at most three enemies |
| Melee / knife | Throw a chef knife for 6 base damage, using the seven poses in the supplied atlas's sixth non-empty row from the bottom |
| Special | Spend one charge for six seconds of Slaughter, marking and panicking enemies currently on screen; default capacity is three charges |
| During Slaughter | The hero remains normally visible and detectable, with a dark blood-red outer silhouette, pulsing on cast and flashing for about 0.45 seconds per marked kill; swings deal 8, thrown knives 6, movement is 35% faster and attacks 50% faster (about 0.24 seconds per swing), knockback is reduced; each marked kill adds 1 second |

Pressing special while Slaughter is active does not spend a charge or refresh the timer. A dark blood-red outer silhouette inspired by Predabro fades in and out over about 0.9 seconds on casting. Each credited marked kill during Slaughter triggers a quick 0.45-second fade in and out, then the outline hides again. It fades through three soft pulses over the final three seconds. The body and arms are composited before tracing, excluding internal seams and enclosed cavities. No numeric countdown is displayed. Enemy marks play their thirteen reference frames left to right and hold the last frame until death, including after the skill expires. Only this character's credited marked kills during Slaughter extend the timer, once per target, with no six-second cap. Late kills cannot reactivate the skill. Death, piloting and character destruction clean up its effects and marks. Native armour, invulnerability and boss phases still apply. Each strike records targets to prevent repeated damage and checks wall obstruction. Terrain and scenery receive separate, lower damage. Slaughter grants no extra health or invulnerability. Some explosions after killing a suicide mook follow native friendly-damage rules; surviving inside the visual blast does not establish hero invulnerability. See the [native explosion notes](docs/development.en.md#damage-and-native-explosions).

The casting pulse and kill flashes have separate clocks; the middle of the skill has no persistent outline. Dark, middle and bright reds sampled from ground blood blend through the effect. The final three seconds always show one flash per second, fading up and down with a clear dark gap, even without a marked kill. Rapid kills smoothly retrigger the short flash, while kill extensions move the three expiry pulses to the new final three seconds.

Each sweep damages at most three distinct units, with separate target records for each of the combo's four sweeps. Releasing fire finishes the current action and stops the loop. During Slaughter, slashes and thrown knives launch ordinary enemies forward and upward into a free fall. Heavy enemies and bosses retain their native receiver rules.

Spawn audio plays once per character appearance. Skill audio follows intro → middle loop → ending, extending the loop with kill rewards. A reward during the ending crossfades back to the loop before resuming the remaining ending. Pitch and playback speed stay unchanged; pause also pauses audio, and death or piloting stops it.

During Slaughter, native panic away from the hero refreshes every 0.5 seconds for enemies currently on screen, passing a two-second duration. Unmarked enemies entering view are affected without adding marks. Native immunity and special-state restrictions still apply. The hero remains detectable. Running arms follow the body phase as Broctor Death does; crouching and crouch walking use separate arm poses.

Native movement, ground dashing, rolling, climbing and ziplines remain available. Neo's air dash is disabled. Stand, time stop, carrying and dual portraits are absent from this character's source and package.

Install BroMaker **2.6.2** and its dependencies. Exit the game and extract `Release/MichaelBro.zip` into the active mod profile, placing the runtime files in `UMM/BroMaker_Storage/GJKen-MichaelBro/`. Keep `GJKen-Jotabro/` untouched. The menu supports the supplied portrait and manual intro playback; automatic first-spawn intros are disabled for the Neo-derived loading path in BroMaker 2.6.2.

The project follows Jotabro's directory and partial-class conventions. Saved Aseprite action files drive the artwork build. See the development guide for build instructions and code entry points.

Identical poses share compact body/arm atlases and mapping tables. The package contains a DLL, two JSON files, two shared atlases with their mappings, five UI/effect/weapon textures, and four WAV files under `sounds/`. Outline pixels are generated from the current artwork. Chef knives match unit hits to the visible 8×4 blade, use terrain collision size 4, and retain Blade/Bride's native projectile behavior at 250 units per second plus horizontal character velocity, released on the fourth action pose. Their black handle and grey steel are saved in an independent Aseprite source. Separate normal/armless body atlases are no longer shipped.

Compilation, artwork dimensions, action cells, swing timing and Slaughter state tests have passed. Character selection, actual rendering, full levels, bosses and two-client multiplayer still require live-game validation.
