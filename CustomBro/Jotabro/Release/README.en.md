# Jotabro installation

[简体中文](README.md)

Assets provided by Discord user **@tongli0800**.

Character version **1.0.7**, by **GJKen**. Requires Unity Mod Manager, RocketLib, Harmony, and BroMaker 2.6.2, using mutually compatible framework versions.

## Installation and updates

1. Close Broforce and confirm that its process has exited.
2. Extract `Jotabro.zip`. Copy the entire `UMM/BroMaker_Storage/GJKen-Jotabro/` folder from the archive into your active game configuration's `UMM/BroMaker_Storage/`, replacing the existing character folder. A standard installation can also use the `BroMaker_Storage/` directory actually read by BroMaker.
3. When updating from an older version, remove leftover `sprite-punch-patch.png`, `mook-pickup.png`, `time-stop.wav`, and `time-resume.wav` files from the character folder's root. Current audio is in `sounds/`; keep the current `sprite-patch.png` and `mook-pickup.txt`.
4. Start the game, open **CUSTOM BROS** from the main menu, select `Jotabro`, and choose **PLAY UNLOCK LEVEL** to play the included three-level campaign **Jotabro's Vengeance**. Completing the third level unlocks Jotabro for normal gameplay. The campaign remains available for replay afterward.

Upgrading from an older Jotabro version that was immediately available locks the character again because BroMaker detects the changed unlock method. Complete the included campaign to unlock him. This update changes the campaign filename and unlock path to `Jotabro's Vengeance.bfc`, so completed records tied to the previous path do not carry over. Later updates retain completed records while the unlock method and map path stay unchanged.

When upgrading from Jotaro, rename the existing `GJKen-Jotaro` folder to `GJKen-Jotabro`, copy the complete new package over it, and remove `Jotaro.dll`, `Jotaro.json` and `gz.jotaro.mod.json` to prevent duplicate loading. The character ID has changed, so the former character's unlock records and selection settings do not migrate automatically. Unlock Jotabro using the steps above.

The resulting layout should be:

```text
BroMaker_Storage/
└─ GJKen-Jotabro/
   ├─ Jotabro.dll
   ├─ Jotabro.json
   ├─ gz.jotabro.mod.json
   ├─ Jotabro's Vengeance.bfc
   ├─ *.png
   ├─ sprite-parts.txt
   ├─ gun-parts.txt
   ├─ mook-pickup.txt
   ├─ sounds/
   │  └─ *.wav
   └─ shaders/
      └─ *.assetbundle
```

Copy the DLL, both JSON files, the campaign, all images, mappings/timings, audio, and shaders together. The campaign is credited to **Airmongsity** and ships with the character; no separate copy in the game's `Levels/` folder is required. You do not need to replace the original Neo or Aquabro.

## Package contents

Hold knife for more than **1.5 seconds** to summon or dismiss the stand, once per hold. Release knife to rearm. Continuing to hold enters high five on the native timer, fixing repeated knife attacks inherited from Neo's hold handling. Fire-based summoning and the five-second idle fade remain. The timer resets while flex is held or an enemy is being carried. If fire is held during a toggle, release and hold it again to resume the barrage. Compilation and controlled state tests passed; in-game behavior remains unverified.

The character folder contains **29 runtime files**:

| Location | Required files |
| --- | --- |
| Program and configuration (3) | `Jotabro.dll`, `Jotabro.json`, `gz.jotabro.mod.json` |
| Custom campaign (1) | `Jotabro's Vengeance.bfc`, containing three levels |
| Images (8) | `avatar.png`, `stand-avatar.png`, `intro-portrait.png`, `intro-stand.png`, `sprite-patch.png`, `gun-patch.png`, `special-time-stop.png`, `star-platinum.png` |
| Mappings and timings (3) | `sprite-parts.txt`, `gun-parts.txt`, `mook-pickup.txt` |
| `sounds/`: time stop (5) | `time-stop-cast-1.wav`, `time-stop-cast-2.wav`, `time-stop.wav`, `time-resume.wav`, `time-stop-cancel.wav` |
| `sounds/`: character voices (5) | `ora-hit-1.wav`, `ora-barrage.wav`, `spawn-1.wav`, `spawn-2.wav`, `spawn-3.wav` |
| `shaders/` (4) | `ScrollingTendrils2.assetbundle`, `CloudTendrils.assetbundle`, `Laserbeam.assetbundle`, `PixelExplosion.assetbundle` |

`bin/` and `obj/` are build and test directories, not installation content. The archive does not include game assemblies, framework dependency DLLs, PDB files, or compiler caches.

## Validation scope and known issues

The custom campaign and menu portrait have passed compilation, packaging, and static checks. Actual menu rendering, character spawning, level transitions, unlocking, replay, and upgrades still need gameplay testing. Gameplay, adjustable settings, and detailed validation scope are maintained in the repository's root README and its linked guides.

Punch and knife hits retain a 45% chance to trigger the short Ora voice, with at least **0.1 seconds** of real time between playback starts for each character. Compilation and static checks have passed. In-game listening remains unverified.

Switching from melee to flex or another gesture first ends melee, fixing the lingering melee state that can leave Jotabro suspended when flex is held after using the melee key. This fix has compilation and static checks only. Gameplay verification remains pending.

Time-stop hooks are now installed in bulk while BroMaker loads the character package, moving this initialization out of the first random selection or Swap Bros change after launching the game. Compilation and static checks have passed. Frame times during the first switch still require gameplay verification.
