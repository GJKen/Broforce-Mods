# Blood-water palette

[简体中文](Readme.en.md)

[Skill sources](../Readme.en.md) · [Gameplay](../../../README.en.md#blood-water-colors-all-four-skills)

Four layered `skill-<skill>-blood.aseprite` sources preserve original dimensions, frames, alpha, layers and contours. Shark changes only water layers 3, 7 and 8; its five body layers retain original pixels.

Colors were sampled from native `BloodPool` textures in a live `WM_Hell` scene on November 11, 2026. GPU readback supplied dark #730F1C, main #951223 and light #B70D23. The complete water ramp is `#730F1C, #851121, #951223, #B70D23, #C83B4A, #E46B76, #F59BA3`.

[preview.png](preview.png) shows wave, shark, maelstrom and spring from top to bottom. Columns show contact, 0.425 seconds and 0.85 seconds. It reads the saved production sources.

Unoccluded native blood-pool contact starts one 0.85-second transition immediately. Leaving the pool does not stop it; repeated contact does not reset it. One spring cast shares progress, while new casts start independently. Pause freezes progress. Original skill lifetimes remain unchanged, so short columns may disappear before turning fully red. Blood changes RGB only, without corrosion or damage changes. Acid remains independent and its palette takes priority.

`BuildAssets.ps1` invokes `export_skill_effects.lua` with `blood=true`, exporting four complete effects and shark front/rear water. Layer/frame validation checks alpha and body pixels, retaining shark entry calibration. No new masks or duplicate shark-body image are generated.

`tools/generate_blood_sources.lua` reconstructs initial palettes/previews and overwrites all four sources. Normal builds export without overwriting edited sources.
