# MichaelBro 1.0.0 installation

[中文](README.md)

Requires BroMaker 2.6.2 and its dependencies. Exit the game, then merge the archive's `UMM/` folder into the active mod profile. Runtime files belong in `UMM/BroMaker_Storage/GJKen-MichaelBro/`. Keep the existing `GJKen-Jotabro/` untouched.

Select **MichaelBro** in **CUSTOM BROS**. The character is unlocked by default.

When updating, remove the old `sprite.png`, `sprite-armless.png` and `gunSprite.png` from this character's folder. The new version uses deduplicated `sprite-patch.png`, `gun-patch.png` and their `*-parts.txt` mappings.

- Hold fire for continuous knife swings, dealing 8 base damage each.
- Use melee for a heavy stab, dealing 16 base damage.
- Spend one special charge for five seconds of Slaughter: double knife damage and reduced knockback. The red overhead indicator shows remaining time. Repeated special presses do not refresh the effect or spend charges while active.
- Default special capacity is three; actual starting charges and refills follow the game mode. Slaughter grants no extra health or invulnerability.

Compilation, artwork/action checks, swing timing and Slaughter state tests have passed. Actual rendering, full levels, bosses and two-client multiplayer still require live testing.
