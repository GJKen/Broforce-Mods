# Acid water

[简体中文](Readme.en.md)

[Skill sources](../Readme.en.md) · [Gameplay](../../../README.en.md#acid-contamination-and-corrosion-wave-maelstrom-and-spring)

Tidal wave, maelstrom and spring each have `skill-<skill>-acid-1.aseprite` and `skill-<skill>-acid-2.aseprite`: six layered production sources. Preserve original frame counts, dimensions, groups and alpha. In `preview.png`, rows are clean water, stage one and stage two; columns are wave, maelstrom and spring.

| Ramp position | Stage one | Stage two |
| --- | --- | --- |
| Deepest | #397B68 | #286E03 |
| Shadow | #4D9B77 | #349303 |
| Mid-shadow | #58AE7C | #3BB000 |
| Main | #83D69B | #48C400 |
| Light | #A9E8BA | #5EDC00 |
| Highlight | #D8F7D9 | #7EFF00 |
| Brightest | #F1FFE9 | #CAFF8A |

Stage two references native SandWorm `Spit Ball Acid` color frequencies read through MCP: #3BB000 (662), #48C400 (384), #5EDC00 (130), #7EFF00 (26), #349303 (9). Dark outlines and a pale-green top highlight retain water depth.

Shark hunt does not absorb acid and has no acid source. Only RGB changes for the three water skills; alpha remains intact. Each stage interpolates over approximately 0.3 seconds. Multiple sources advance from the current color through pale green to acid green. Blend only the current 128×128 frame using an independent material/texture per effect, releasing it on cleanup rather than altering shared assets. Stage probabilities remain 50% and 100%; gameplay owns damage accounting and lifetime rules.

Edit these sources directly and export through `BuildAssets.ps1`. `tools/export_acid_skills.lua` validates transparency. `tools/generate_acid_sources.lua` reconstructs initial palettes and overwrites all six sources; run it manually only when reconstruction is intended. Normal builds do not invoke it.

Decode source colors directly from production PNGs. Do not call `GetPixels32()` on shared `ResourcesController` rendering textures: observed textures rendered correctly but returned 0xCD CPU pixels, producing gray rectangles in transparent regions. Use a temporary decoding texture and release it immediately after copying pixels; retain independent current-frame blend textures only.

Contamination/corrosion applies only to wave, maelstrom and spring. Sources are deduplicated by object identity; connected pools may contain multiple objects and advance multiple stages. Gameplay owns transition, damage and cleanup rules. All six runtime PNGs are required; current decoding failures do not automatically fall back to clean water.
