# Aquabro installation

[简体中文](README.md)

Requires Unity Mod Manager, RocketLib, and BroMaker 2.6.2 or later.

## Installation and updates

Close Broforce before installing. Copy the archive's `UMM/BroMaker_Storage/GJKen-Aquabro` folder into the active game profile's `UMM/BroMaker_Storage/`, overwriting the existing `GJKen-Aquabro` folder. For other installations, place the same character folder in the `BroMaker_Storage/` directory actually used by BroMaker.

When upgrading from an older version, rename `BroMaker_Storage/Aquabro` to `GJKen-Aquabro` before copying the new files. The character author is GJKen.

## Package contents

The final layout should be:

```text
BroMaker_Storage/
└─ GJKen-Aquabro/
   ├─ Aquabro.dll
   ├─ Aquabro.json
   ├─ gz.aquabro.mod.json
   └─ *.png
```

Install the DLL, both JSON files, and all PNG files together. Start the game and select Aquabro in the BroMaker menu.

`intro-portrait.png` contains Aquabro's full character portrait for the CUSTOM BROS details page and introduction. The introduction can be replayed from the details page. Copy the portrait together with the character JSON; existing first-appearance records are preserved.

`bin/` and `obj/` are compilation and test working directories and are not used for installation. The package does not include game assemblies, dependency DLLs, PDB files, or build caches.

## Validation scope and known issues

Actual menu rendering and introduction playback still await live verification. Character mechanics, historical fixes and detailed validation scope are maintained in the repository's root README and its linked guides.
