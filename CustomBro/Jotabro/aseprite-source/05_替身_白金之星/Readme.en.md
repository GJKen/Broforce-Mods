# Star Platinum production sources

[简体中文](Readme.md)

[Character sources](../Readme.en.md) · [Development](../../docs/development.en.md) · [Gameplay](../../README.en.md#star-platinum-summoning-pursuit-and-barrage)

The current build reads the 6 sources below: 32×32 RGBA animations with 66 frames in total, facing right and aligned to the same canvas. The stand portrait is stored separately in [04_贴图/白金之星_头像.aseprite](../04_贴图/白金之星_头像.aseprite).

## Sources and atlas

| File | Frames / editing duration | Runtime use |
| --- | --- | --- |
| [idle_全身待机.aseprite](idle_全身待机.aseprite) — full-body idle | 6 / 100 ms | Atlas cells 0–5, used for idle |
| [advance_前进.aseprite](advance_前进.aseprite) — advance | 6 / 100 ms | Cells 19–24; loops while Jotabro actually moves and the stand is not punching |
| [barrage-upper-body_出拳上半身.aseprite](barrage-upper-body_出拳上半身.aseprite) — punching upper body | 13 / 40 ms | Combined with the first lower-body frame in cells 6–18; barrage reads source frames 3–13 |
| [barrage-lower-body_出拳下半身.aseprite](barrage-lower-body_出拳下半身.aseprite) — punching lower body | 9 / 100 ms | Frame 1 supplies the combined punch; remaining frames retain the source structure |
| [fade-in_渐入.aseprite](fade-in_渐入.aseprite) — appearance | 16 / 100 ms for first/last, 50 ms for others | Cells 32–47; total runtime duration 0.1 seconds |
| [fade-out_渐隐.aseprite](fade-out_渐隐.aseprite) — fade-out | 16 / 100 ms for first/last, 50 ms for others | Cells 48–63; a full fade takes 0.8 seconds; death/vehicle exit preserves current transition progress |

Output `_Mod/star-platinum.png` is 512×128 with 57 animation cells; cells 25–31 are empty. Source frame durations are for editing. In-game display and hit rhythm are controlled by `StandAttackState`, `StandVisibilityState`, and `StarPlatinumVisual`.

Three unused spare sources may also remain locally: `star-finger_伸指.aseprite` (finger extension), `appear_显现.aseprite` (manifestation), and `purple-effects_独立紫色特效.aseprite` (separate purple effect). They are excluded from the 66-frame total. The current exporter does not read them, they are not in the stand atlas, and no separate ability path uses them. They stay local and are not built or distributed. Current summoning uses `fade-in_渐入.aseprite`.

## Runtime rhythm

Barrage loops source frames 3–13 at 20 ms per runtime frame, applying 2 base damage on frames 3, 6, 9, and 12. It follows the continuous active-sample interval of each voice loop. Brief silence between syllables does not stop individual punches, and dropped frames do not produce multiple catch-up hits. See [development](../../docs/development.en.md#stand-pursuit-damage-and-vehicles) for search, damage submission, and synchronization entry points.

Advance animation is based on actual horizontal or vertical character displacement; pressing into a wall without moving keeps the stand idle. Each entry into advance starts from frame 1. Appearance, fade-out, and punching take priority. Local and remote peers each use their own observed character position.

## Editing conventions

Fade-out retains separate rising-afterimage, stand-body, and dispersing-particle layers, dissolving from bottom to top with a fully transparent final frame. Appearance uses an independent reversed source, with a transparent first frame and a final frame matching the first idle frame. Preserve body and translucent fist-trail layers, the purple/gold palette, and the foot baseline. Normal builds read only saved artwork.
