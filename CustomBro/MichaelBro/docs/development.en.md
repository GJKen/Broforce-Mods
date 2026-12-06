# MichaelBro development guide

[中文](development.md)

[Gameplay](../README.en.md) · [Installation](../Release/README.en.md) · [Artwork](../aseprite-source/Readme.en.md)

The common directory layout and partial classes follow Jotabro. Character-specific Slaughter code lives independently under `src/Slaughter/`.

| Location | Responsibility |
| --- | --- |
| `src/Character/` | Lifecycle, Neo settings, knife attacks and knockback |
| `src/Animation/` | Body/arm selection, materials, attack timing and full-body poses |
| `src/Combat/` | Obstruction, hit deduplication and native boss receivers |
| `src/Slaughter/` and `Visuals/` | Activation, RPC, timer, cleanup and overhead indicator |
| `aseprite-source/` | Saved, editable action files |
| `_Mod/` | Ten runtime files |
| `Release/` | Current archive, extracted package and installation guides |
| `tools/` | Five production build, export and version scripts |
| `tests/`, `bin/`, `obj/`, `materials/` | Local tests, generated output and reference material |

Build requirements are Windows PowerShell, the .NET Framework 3.5 C# compiler, Aseprite, BroMakerLib 2.6.2, RocketLib and Unity Mod Manager. Runtime assemblies are referenced from the local game installation. Python and Pillow are no longer build dependencies.

Copy `LocalBroforcePath.props.example` to `LocalBroforcePath.props`, set the local dependency paths, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build.ps1
```

The build generates local `bin/AssemblyInfo.g.cs` from `_Mod/gz.michaelbro.mod.json`, exports the saved Aseprite actions, compiles the project file list and updates the current release. It never regenerates saved sources, deploys or starts the game. Product version remains `1.0.0`; assembly/file version is `1.0.0.0`.

For a different Aseprite installation:

```powershell
.\tools\Export-Art.ps1 -AsepritePath 'path to Aseprite.exe'
```

Exit Broforce before directly copying all `_Mod/` files to the active profile's `UMM/BroMaker_Storage/GJKen-MichaelBro/`. Keep `GJKen-Jotabro/` untouched.

`MichaelBro.cs` owns lifecycle, `MichaelBroCombat.cs` owns attacks, `MichaelBroKnockback.cs` owns resistance, and the animation/artwork partials own visuals. `KnifeSwing` drives the 0.36-second attack and its 0.12–0.23-second contact window. Six saved arm poses map to eight logical frames via `1,2,2,3,4,5,6,1`; logical frames four and five cover contact. Heavy stabs use a coherent torso/arm sequence without importing slash trails from the legs. Melee selection explicitly restores the body material and hides the separate arms. `KnifeCombat` and `CollisionDamageTarget` retain native receiver rules. `SlaughterState` owns the five-second duration and prevents refreshes while active.

`NebroM` is the BroMaker Neo foundation. No Jotabro DLL, Stand, time stop, carrying, dual portrait or Ora resources are compiled or packaged. Source actions map to slots through `art_actions.lua`; `export_art.lua` reads them without modifying them. Unused knife rows have been removed from production exports.

The previous PNG inputs and Python exporter are local historical material. Path mappings are recorded in [MATERIALS.md](MATERIALS.md).

The 27 sources contain 220 unique body poses and 12 unique arm poses. `frames` mappings reuse source poses for repeated logical slots. The 768×320 `sprite-patch.png` supplies 251 body slots; the 192×64 `gun-patch.png` supplies 16 arm slots. Long actions are placed first; short actions fill earlier row tails with a one-cell separator, reducing the body atlas to ten rows. Each `*-parts.txt` row is `runtimeSlot,sharedCell`; shared IDs use a logical 32-column stride while pixel rows use the PNG width. `MichaelBroArtwork` reconstructs the original 1024×512 body and 1024×128 arm layouts in memory. The package contains eleven runtime files; sparse full atlases are no longer shipped. Moving stabs reuse the native moving-melee source instead of a duplicate file.

Jotabro's punch cells contain the head and upper body, so its per-pose pixel masks hide the original upper body. Michael's supplied weapon cells contain only arms and a knife. His body retains the original head, torso and sleeves and is shared between resting and attacking states. `SyncArms` overlays the resting or current knife pose without rectangular body erasure. Complete melee and traversal poses hide the independent arms. Standing stab legs come from the idle body layer alone so the idle knife is not copied beside the feet.

Compilation, swing timing, Slaughter state and contact-pose checks have passed. All 251 body slots and 16 arm slots were reconstructed from the shared mappings, and standing, crouching and moving attacks were composited offline. All 49 original layered body poses preserve the supplied torso/sleeve pixels without rectangular erasure. Earlier read-only live inspection confirmed body/arm dimensions, origins and materials. The new atlas loader and transitions have not been operated in the corrected game build; full levels, bosses and two-client multiplayer remain unverified.
