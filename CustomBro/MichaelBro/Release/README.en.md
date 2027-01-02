# MichaelBro (Michael Myers) installation

[简体中文](README.md)

Character version **1.0.0**. Requires BroMaker **2.6.2** and its dependencies. MichaelBro is unlocked by default in **CUSTOM BROS**.

## Installation and updates

1. Close Broforce and confirm that its process has exited.
2. Extract `MichaelBro.zip` and merge its `UMM/` folder into the active mod profile. The complete character folder belongs at `UMM/BroMaker_Storage/GJKen-MichaelBro/`.
3. When updating, remove leftover `sprite.png`, `sprite-armless.png` and `gunSprite.png` from this character's folder. The current package uses `sprite-patch.png`, `gun-patch.png` and their `*-parts.txt` mappings. Keep the existing `GJKen-Jotabro/` untouched.
4. Start the game and select **MichaelBro** in **CUSTOM BROS**. The details page supports the portrait and manual intro playback. Automatic first-spawn intros are disabled for BroMaker 2.6.2's Neo-derived loading path.

## Package contents

The complete character folder contains **16 runtime files**:

```text
BroMaker_Storage/
└─ GJKen-MichaelBro/
   ├─ MichaelBro.dll
   ├─ MichaelBro.json
   ├─ gz.michaelbro.mod.json
   ├─ *.png
   ├─ sprite-parts.txt
   ├─ gun-parts.txt
   └─ sounds/
      └─ *.wav
```

Copy the DLL, both JSON files, all images, mappings and four WAV files together. `bin/` and `obj/` are build and test directories, not installation content. The package does not include game assemblies, dependency DLLs, PDB files or compiler caches.

## Controls

| Input | Effect |
| --- | --- |
| Fire / hold | An initial slash followed by looping combos; four sweeps per combo, each dealing 8 base damage to at most three enemies; releasing finishes the current action |
| Melee / knife | Throw a chef knife for 6 base damage on the ground, in the air or on ropes; animal platforms such as pigs use native knife animation and hits |
| Hold melee / knife for more than 1.5 seconds | Enter the native high-five hold after the current melee action finishes; release to lower the hand |
| Special | Spend one charge for six seconds of Slaughter; default capacity is three, with starting charges and refills following the game mode |
| During Slaughter | Movement is 35% faster, attacks are 50% faster and knockback is reduced; damage remains 8 per slash and 6 per knife; each marked kill adds one second once per target, with stacking allowed |

The hero stays normally visible, detectable and vulnerable, with no extra health or invulnerability. Slashes and thrown knives can launch ordinary enemies; heavy enemies and bosses retain native receiver rules. Active recasts do not refresh the skill or spend charges. A blood-red outer silhouette signals casting, marked kills and the final three seconds, without a numeric countdown. Surviving enemies keep their marks until death; kills after expiry cannot restart Slaughter.

Spawn audio plays once per appearance. Skill audio follows intro, loop and ending segments, extending with kill rewards. Pause pauses audio; death or piloting stops it. Full gameplay, artwork and implementation details are maintained in the repository's root README and its linked guides.

## Validation scope and known issues

Compilation, packaging, artwork/action-slot checks, swing timing and Slaughter state tests have passed. The native animal-platform melee branch has passed offline regressions. The actual corpse reaction, game rendering, full levels, bosses and two-client multiplayer still require live testing.
