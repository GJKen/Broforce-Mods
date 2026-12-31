# Production skill sources and export

[简体中文](Readme.en.md)

This directory maintains editable files, source frames, layers and mask exports. Controls, damage, movement, dissipation and activation belong in the [gameplay guide](../../README.en.md#skill-selection-and-shared-casting-rules); see [validation scope](../../docs/validation.en.md) for evidence limits.

## Acid-water sources

[Acid water](酸蚀水体/Readme.en.md) contains six layered sources: tidal wave, maelstrom and spring, each with two contamination stages, plus clean/stage-one/stage-two previews. `export_acid_skills.lua` exports six `skill-<skill>-acid-<stage>.png` files and verifies alpha against the original effects frame by frame. Shark hunt does not absorb acid and has no acid sources or outputs. Contamination does not change masks. Normal builds do not regenerate or overwrite edited sources.

## Blood-water sources

[Blood water](血水/Readme.en.md) contains four layered sources and transition previews. Native hell-level blood-pool colors are reached through a single 0.85-second RGB transition after contact; only shark water changes. See that guide for pause rules. `export_skill_effects.lua` with `blood=true` exports six PNGs, validating original alpha and shark-body pixels while retaining atlas layouts and entry calibration.

## Production inputs and outputs

| Skill | Cast source, 32×32 | Effect source, 128×128 | Effect output and dimensions |
| --- | --- | --- | --- |
| Tidal wave | [skill-tidal-wave-cast-v3.aseprite](skill-tidal-wave-cast-v3.aseprite), 6 frames | [skill-tidal-wave-fx-v3.aseprite](skill-tidal-wave-fx-v3.aseprite), 16 frames | `skill-tidal-wave.png`, 2048×128 |
| Shark hunt | [skill-shark-hunt-cast-v2.aseprite](skill-shark-hunt-cast-v2.aseprite), 8 frames | [skill-shark-hunt-fx-v7.aseprite](skill-shark-hunt-fx-v7.aseprite), 28 frames | Complete effect and front/rear water: 3584×128 each; `skill-shark-hunt-body.png`: 7552×128, 28 calibrated body cells plus 31 flight interpolation cells |
| Maelstrom | [skill-maelstrom-cast-v3.aseprite](skill-maelstrom-cast-v3.aseprite), 8 frames | [skill-maelstrom-fx-v3.aseprite](skill-maelstrom-fx-v3.aseprite), 32 frames | `skill-maelstrom.png`, 4096×128 |
| Abyssal spring | [skill-abyssal-spring-cast-v3.aseprite](skill-abyssal-spring-cast-v3.aseprite), 8 frames | [skill-abyssal-spring-fx-v3.aseprite](skill-abyssal-spring-fx-v3.aseprite), 28 frames | `skill-abyssal-spring.png`, 3584×128 |

Source frames start at 1; atlas slots start at 0. Cast frames last 65ms in the sources. In table order, reserved body slots are `384–391, 392–399, 400–407, 408–415`; the last two wave slots are transparent. Casts are full-body composites and must not depend on separate arm textures.

## Layers and palettes

The water ramp is `#1961A5, #1E76C8, #1F7BD1, #35BFF3, #71CEF0, #BDEDFF, #FFFFFF`. Preserve alpha and the independence of shark-body and character/weapon layers.

Shark v7 keeps eight layers in this order: 1 tail, 2 body/dorsal fin, 3 rear water, 4 head/upper jaw, 5 lower jaw/teeth, 6 near pectoral fin, 7 foreground wave, 8 droplets. Body layers are 1, 2, 4, 5, 6; water layers are 3, 7, 8.

`skill-shark-hunt-body.png` composites body layers only. Among the first 28 cells, body cells 19–27 move down 3px during export, calculated from the visible nose's lower edge at 109 in cell 19 and waterline 112. This prevents a floating body at logical landing. An extra 31 cells interpolate main-axis angle and center at 60Hz, using the calibrated entry center of mass to remove the source's vertical arc. The final interpolated cell matches the calibrated cell-19 body pixel for pixel. These adjustments are not saved into the source.

Takeoff rear water uses layer 3; front water uses 7 and 8. Separate PNGs remain fixed at takeoff and display completely. Entry uses the full `skill-shark-hunt.png` composite at the actual landing point. Only the body is calibrated; water retains its source coordinates and original compositing order: tail/body, rear water, head/jaws/fin, foreground water. Do not crop water against terrain. Damage masks come from the 59-cell body, excluding splashes. Other skills use their visible water composites for masks.

The first entry cell, slot 19, shows the nose touching water. Old waterline remnants in layers 7/8 must not replay: complete and separated exports omit this slot's water layers while retaining the full body. Slots 20–27 retain water and all eight layers in order; the first splash is slot 20 as the body begins submerging. This is not terrain-based clipping.

The trident fist follows wave frame 1: two pixels at `RGBA(233,166,140)`, alpha 137 above and 255 below, leaving one column inside the shaft. Wave cast-v3 frames 2–5, maelstrom 2–5 and spring 3–6 match; shark cast-v2 already does.

Wave keeps six rising-wave frames followed by ten falling-water/droplet frames. Maelstrom v3 keeps six layers and its water's S-shaped motion. Spring v3 keeps six layers, with lower contours and bottom gaps repaired in frames 6–17. Shark v7 has dark dorsal-fin outlines in the first six frames; retain contours contributed by other layers.

## Export entry points

[build_runtime_atlases.lua](../../tools/build_runtime_atlases.lua) uses the `skills` argument for cast body slots. [export_skill_effects.lua](../../tools/export_skill_effects.lua) generates four complete effect PNGs, three separated shark body/front/rear PNGs and four `*PixelMask.cs` files. [BuildAssets.ps1](../../BuildAssets.ps1) invokes both and compiles masks into the DLL.

Update PNGs, masks and DLL together. Generated C#/PNG files do not replace editable sources. Runtime code determines playback and active frames; source duration alone does not change those clocks. See [building](../../docs/development.en.md#building-and-deployment). The directory retains eight original production sources, acid/blood subdirectories and this guide.
