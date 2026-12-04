# Jotabro installation

[中文](README.md)

Assets provided by Discord user **@tongli0800**.

Character version **1.0.4**, by **GJKen**. Requires Unity Mod Manager, RocketLib, Harmony, and BroMaker 2.6.2, using mutually compatible framework versions.

## Installation and updates

1. Close Broforce and confirm that its process has exited.
2. Extract `Jotabro.zip`. Copy the entire `UMM/BroMaker_Storage/GJKen-Jotabro/` folder from the archive into your active game configuration's `UMM/BroMaker_Storage/`, replacing the existing character folder. A standard installation can also use the `BroMaker_Storage/` directory actually read by BroMaker.
3. When updating from an older version, remove leftover `sprite-punch-patch.png`, `mook-pickup.png`, `time-stop.wav`, and `time-resume.wav` files from the character folder's root. Current audio is in `sounds/`; keep the current `sprite-patch.png` and `mook-pickup.txt`.
4. Start the game and select `Jotabro` in the BroMaker menu.

When upgrading from Jotaro, rename the existing `GJKen-Jotaro` folder to `GJKen-Jotabro`, copy the complete new package over it, and remove `Jotaro.dll`, `Jotaro.json` and `gz.jotaro.mod.json` to prevent duplicate loading. This rename uses a new character ID; existing unlock records and selection settings are not rewritten. Select Jotabro after installation.

The resulting layout should be:

```text
BroMaker_Storage/
└─ GJKen-Jotabro/
   ├─ Jotabro.dll
   ├─ Jotabro.json
   ├─ gz.jotabro.mod.json
   ├─ *.png
   ├─ sprite-parts.txt
   ├─ gun-parts.txt
   ├─ mook-pickup.txt
   ├─ sounds/
   │  └─ *.wav
   └─ shaders/
      └─ *.assetbundle
```

Copy the DLL, both JSON files, all images, mappings/timings, audio, and shaders together. You do not need to replace the original Neo or Aquabro.

## Package contents

The character folder contains **28 runtime files**:

| Location | Required files |
| --- | --- |
| Program and configuration (3) | `Jotabro.dll`, `Jotabro.json`, `gz.jotabro.mod.json` |
| Images (8) | `avatar.png`, `stand-avatar.png`, `intro-portrait.png`, `intro-stand.png`, `sprite-patch.png`, `gun-patch.png`, `special-time-stop.png`, `star-platinum.png` |
| Mappings and timings (3) | `sprite-parts.txt`, `gun-parts.txt`, `mook-pickup.txt` |
| `sounds/`: time stop (5) | `time-stop-cast-1.wav`, `time-stop-cast-2.wav`, `time-stop.wav`, `time-resume.wav`, `time-stop-cancel.wav` |
| `sounds/`: character voices (5) | `ora-hit-1.wav`, `ora-barrage.wav`, `spawn-1.wav`, `spawn-2.wav`, `spawn-3.wav` |
| `shaders/` (4) | `ScrollingTendrils2.assetbundle`, `CloudTendrils.assetbundle`, `Laserbeam.assetbundle`, `PixelExplosion.assetbundle` |

`bin/` and `obj/` are build and test directories, not installation content. The archive does not include game assemblies, framework dependency DLLs, PDB files, or compiler caches.

Gameplay, adjustable settings, and validation scope are maintained in the project's main README and its linked guides.
