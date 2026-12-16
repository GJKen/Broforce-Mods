# MichaelBro 1.0.0 installation

[中文](README.md)

Requires BroMaker 2.6.2 and its dependencies. Exit the game, then merge the archive's `UMM/` folder into the active mod profile. Runtime files belong in `UMM/BroMaker_Storage/GJKen-MichaelBro/`. Keep the existing `GJKen-Jotabro/` untouched.

Select **MichaelBro** in **CUSTOM BROS**. The character is unlocked by default.

When updating, remove the old `sprite.png`, `sprite-armless.png` and `gunSprite.png` from this character's folder. The new version uses deduplicated `sprite-patch.png`, `gun-patch.png` and their `*-parts.txt` mappings.

- Hold fire after the initial slash to loop the supplied gun atlas's third row: 18 poses and four sweeps, each dealing 8 base damage to at most three enemies. Releasing fire finishes the current action and stops the loop.
- Use melee to throw a black-handled grey chef knife for 6 base damage. Its seven-pose animation comes from the supplied atlas's sixth non-empty row from the bottom; release occurs on the fourth pose using Blade/Bride's native projectile rules, with unit hits matched to the visible 8×4 blade and terrain collision size 4.
- Spend one special charge for six seconds of Slaughter: the hero remains normally visible and detectable, with a dark blood-red outer silhouette, pulsing on cast and flashing for about 0.45 seconds per marked kill; swings deal 8, thrown knives deal 6, movement is 35% faster, attacks are 50% faster and knockback is reduced. Enemies on the caster's screen receive a mark that plays thirteen frames left to right and holds the last frame until death, even after the skill ends. Credited marked kills during Slaughter add 1 second once per target, with stacking allowed. No numeric countdown is displayed. Repeated special presses do not refresh the effect or spend charges while active.
- Casting produces an outer silhouette fading in and out over about 0.9 seconds, blending dark, middle and bright reds sampled from ground blood. Each credited marked kill during Slaughter triggers a quick 0.45-second flash, then the outline hides again. Three independent flashes play over the final three seconds even without a marked kill, each fading up and down with a clear dark gap. Body and arms are composited before tracing to exclude internal seams and enclosed cavities. Kill extensions delay the expiry pulses.
- During Slaughter, native panic away from the hero refreshes every 0.5 seconds for enemies currently on screen, passing two seconds. Unmarked enemies entering view are affected without adding marks. Native immunity and special-state restrictions still apply.
- Running arms follow the body phase as Broctor Death does; crouching and crouch walking use separate arm poses.
- Spawn audio plays once per character appearance. Skill audio follows intro → middle loop → ending, extending the loop with kill rewards. A reward during the ending crossfades back to the loop before resuming the remaining ending. Pitch and playback speed stay unchanged; pause also pauses audio, and death or piloting stops it.
- Default special capacity is three; actual starting charges and refills follow the game mode. Slaughter grants no extra health or invulnerability.
- During Slaughter, slashes and thrown knives launch ordinary enemies forward and upward into a free fall. Heavy enemies and bosses retain their native receiver rules.

Compilation, artwork/action checks, swing timing and Slaughter state tests have passed. Actual rendering, full levels, bosses and two-client multiplayer still require live testing.
