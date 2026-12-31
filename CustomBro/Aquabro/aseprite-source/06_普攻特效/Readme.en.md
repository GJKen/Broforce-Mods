# Primary splash sources and export

[简体中文](Readme.en.md)

This page maintains production inputs and frame selection. Damage zones, continuous detection, knockback, display size and playback timing belong in [gameplay](../../README.en.md#normal-splash-and-charged-water-blast).

| Use | Production source | Exported frames | Runtime PNG |
| --- | --- | --- | --- |
| Normal hit | [haiwang_water_hit-small-v2.aseprite](haiwang_water_hit-small-v2.aseprite), 48×48, 12 frames | All 12 | `water-hit-small.png`, 576×48 |
| Charged blast | [haiwang_water_rocket-explosion-v2.aseprite](haiwang_water_rocket-explosion-v2.aseprite), 64×64, 22 frames | Only 17–22 | `water-rocket-explosion.png`, 384×64 |

[export_water_effects.lua](../../tools/export_water_effects.lua) follows this table and generates `ChargedWaterPixelMask.cs` from opaque pixels of the same frame-17–22 composites. Mask coordinates start at the top left, 64×64 per frame; runtime scales them to the 72×72 display. Do not manually edit the generated mask. `BuildAssets.ps1` generates, compiles and replaces masks/atlases together; the project and `aquabro-build.rsp` include them. Keep all 22 source frames at 50ms each: do not implement selection by deleting the first 16 frames. `src/Aquabro.cs` controls runtime timing; changing source duration alone does not change it.

Blast v2 derives from the local extracted water reference `02_水球爆裂.aseprite`. References stay in local `01_动作主稿/cankao/` and are excluded from publication. Production sources already contain all required pixels and do not depend on the reference directory. See [skill palettes](../03_特殊技能/Readme.en.md#layers-and-palettes). The old `water-hit-charged.png`, active source and export entry were removed and are not dependencies.

Runtime behavior and timing follow the gameplay guide and source code.
