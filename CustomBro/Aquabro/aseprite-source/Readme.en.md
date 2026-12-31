# Aquabro artwork editing and atlas index

[简体中文](Readme.en.md)

[Gameplay](../README.en.md) · [Development](../docs/development.en.md) · [Installation](../Release/README.en.md)

This guide maintains production animation inputs, components, source frames and atlas mappings. Controls and values belong in the [gameplay guide](../README.en.md); evidence limits belong in the [validation guide](../docs/validation.en.md). Source frames start at 1; pixel coordinates and atlas slots start at 0.

## Find an editing target

| Target | Guide |
| --- | --- |
| Movement, attacks, melee, ladders/ziplines and death gibs | Animation tables and mapping constraints below |
| Four skill casts, effects, layers, palettes and masks | [Special skills](03_特殊技能/Readme.en.md) |
| Primary-hit splashes and charged explosions | [Primary effects](06_普攻特效/Readme.en.md) |
| Avatar, introduction portrait and skill icons | [Textures and HUD](05_贴图/Readme.en.md) |
| Water-effect extraction references | Local `01_动作主稿/cankao/`; excluded from repository publication and unnecessary for production builds |

`BuildAssets.ps1` reads explicitly selected inputs, not every reference in a directory. Published sources include production inputs, editing guides and necessary PNG previews. Builds read/composite the sources without redrawing or overwriting edited source files.

## 01_动作主稿

| File | Frames | Runtime use |
| --- | ---: | --- |
| `haiwang_trident_held-v2.aseprite` | 1 | Idle body slot 0; arms and trident in shared weapon slots |
| `haiwang_trident_run-v3.aseprite` | 29 | First 8 frames: body slots 32–39; remaining 21: running attack adaptation. Legs 615–622; upper-body shared weapon slots 160–201 |
| `haiwang_trident_jump-v4.aseprite` | 45 | Frames 1–18: jump/landing body slots 96–113; 19–39: attack adaptation; 40–42: forward fast fall; 43–45: stationary fast fall, body 114–119. Shoulder seams repaired. Attack legs 623–626; held recovery reuses normal jump frames |
| `haiwang_trident_crouch-v2.aseprite` | 9 | Body and held-weapon layers 64–72 |
| `haiwang_trident_charge-release-blue-flow-v8.aseprite` | 22 | Charge, blue-flow loop, throw and recovery; legs 612–614, shared upper-body weapon slots 160–201 |
| `haiwang_trident_ladder-charge-blue-flow-v2.aseprite` | 18 | Ladder charge: startup 1–2, flow loop 3–18; four leg references included |
| `haiwang_trident_ladder-throw-v1.aseprite` | 5 | Startup 1–2, release 3, follow-through 4, held recovery 5; normal climbing reuses frame 5 upper body with four leg types, retaining phase when stopped |
| `haiwang_trident_knife-v2.aseprite` | 8 | Melee: first four ground/crouch, last four airborne. Body 25–28, 177–180, 608–611; paired weapon 128–139 |
| `haiwang_trident_projectile.aseprite` | 2 | Two source frames for `_Mod/trident.png`; runtime sampling is described in the gameplay guide |
| `haiwang_trident_traversal-v2.aseprite` | 66 | Walls, hanging, climbing and ziplines; obsolete ladder group removed. Body 512–559 and 580–597; 560–579 blank |
| `haiwang_trident_death-v2.aseprite` | 2 | Ordinary death body 4–5 |
| `haiwang_trident_insemination-death-v4.aseprite` | 8 | Parasite death body 235–242 |
| `haiwang_trident_highfive-v2.aseprite` | 6 | High-five body 17–22 |
| `haiwang_trident_flex-v2.aseprite` | 24 | Flex body 352–375 |
| `haiwang_trident_roll-v2.aseprite` | 13 | Roll body 51–63 |
| `haiwang_trident_waterwall-v2.aseprite` | 8 | Water-wall body 145–152 |
| `haiwang_trident_chimney-flip-v2.aseprite` | 12 | Wall-flip body 203–214 |

`haiwang_trident_held-v2.png` and `haiwang_trident_projectile.png` preview their sources. Native `predabro*`/`rambro*` references and `cankao/` stay local, excluded from publication and builds.

## Movement layers and mappings

Production movement selects 33 frames from idle, run and jump-v4 for body slots `0, 32–39, 96–119`. Export keeps head, torso and legs; arms/trident are trimmed and deduplicated pixel for pixel into 24 poses in weapon slots `36–59`. `TridentAtlas.MovementFrames` stores the body slot, weapon slot and crop offset.

The rear arm sits beneath the head in the source. Foreground weapon export removes pixels hidden by the head to preserve compositing. Full-body rolls, deaths and wall poses do not use this split. Crouch body/weapon share the same source frame, canvas anchor and slots `64–72`.

### jump-v4 frame groups

| Group | Forward source frames / body slots | Stationary source frames / body slots |
| --- | --- | --- |
| Ascent | `1–3` / `96–98` | `10–12` / `105–107` |
| Apex and early descent | `4–6` / `99–101` | `13–15` / `108–110` |
| Fast fall | `40–42` / `114–116` | `43–45` / `117–119` |
| Landing transition editing frames | `7–9` / `102–104` | `16–18` / `111–113` |

See [animation rules](../docs/development.en.md#body-movement-and-attack-poses) for selection and landing behavior; the runtime does not play all 45 frames sequentially. Complete poses in source frames `1–6, 10–15` move down 1px; held-recovery frame `39` matches. Fast-fall arms/weapons move up 1px from the corresponding early-descent body with repaired shoulder/neck and armpit seams. Attack heads use the production attack group rather than hidden references.

## Attack components and export mappings

### Standing, running and jumping

The standing/crouching charge source is **v8**, 35×32 with 22 frames: idle 1, startup 2–3, flow 4–19, release 20, follow-through 21 and recovery 22. Source groups supply poses; runtime thresholds and playback rates are maintained separately.

Export writes legs into body slots `612–630`, then composites, trims and deduplicates the upper body, arms, trident and water. The 21 standing poses occupy consecutive double weapon slots starting at `160, 162, …, 200`, sampled at 35px wide. `TridentAtlas.cs` stores five groups for standing, running, jumping, ladders and ziplines, including recovery offsets; do not expand every leg combination again.

During attacks both weapon sampling and display dimensions expand to 35×32 with horizontal anchor compensation for water beyond the cell. Restore normal dimensions before applying non-wide pose offsets. Changing UVs alone, missing restoration or applying compensation twice misaligns later arms. Normal poses synchronize again after the base update to preserve source offsets.

| Source | Startup | Flow | Release / follow-through / recovery | Components |
| --- | --- | --- | --- | --- |
| run-v3, 35×32, 29 frames | `9–10` | `11–26` | `27 / 28 / 29` | `跑步攻击适配` group with eight original gait phases |
| jump-v4, 35×32, 45 frames | `19–20` | `21–36` | `37 / 38 / 39` | `跳跃攻击适配` group with four leg types; `40–45` are normal fast fall |

Jump attack frames `19–36` retain their aligned production head pixels at the arms/torso offset. Hidden leg/head references do not replace production pixels. Recovery rates and interruption rules belong in the gameplay guide.

### Ladders

The production charge and throw sources sit directly in `01_动作主稿`: 18 and 5 frames, both 36×32, with four leg references from the compatibility source. Upper body and weapon use one offset, moving up 1px or retaining height according to the belt. Keep reference leg shapes, colors and positions; do not reuse the obsolete ladder-gripping hand.

One transparent column was added on the left, shifting every cel, including hidden references, right 1px; export starts at X=1. Flow matches the running group. Normal climbing uses leg slots `627–630` and the throw source's held-recovery upper body. Generated mappings maintain the combination; see gameplay for input and stopping.

### Ziplines

The sole production source is `02_地形独立稿/haiwang_trident_zipline-charge-blue-flow-v3.aseprite`, 36×32, 27 frames and eight layers: startup `1–2`, flow `3–18`, release `19`, follow-through `20`, recovery `21`, six leg phases `22–27`. Legs preserve old zipline frames `13–18`, mapped to body slots `632, 633, 634, 635, 636, 631`, combined independently with upper-body group five.

Export removes two left padding columns to retain the rope pivot. Composite the actual layer order, with weapon behind torso/head. Do not impose the old order. Arms/grip in frames `2–18` were aligned against reference frame 7 and seams repaired.

### Melee

`haiwang_trident_knife-v2.aseprite` is 39×32 with eight frames and separate body, head/face, arms and weapon. The first four export to ground/crouch; the last four to air. Weapon crop starts for the four phases are `0, 0, 2, 6`, preserving the tip beyond a 32px cell. Body slots are `25–28, 177–180, 608–611`; weapon slots are `128–135, 136–139`.

Runtime restores crop offsets. Source-frame durations do not alter code hit/end thresholds. See [melee and throwing](../README.en.md#melee-forward-stab-and-mook-throw); current rates follow gameplay and source code.

## Foot baseline and coordinates

The 32×32 body grid has Y center offset 15. The lowest opaque pixel in ground poses is usually source row 30. Correct sources and paired weapon layers rather than shifting the entire character in code.

- Idle `0`, running `32–34, 36–39` and crouch body/weapon `64–72`: foot baseline at row 30.
- Running `35`: preserve airborne row 29.
- roll-v2 body `51–63`: complete poses move down 2px in frames `1–5, 11`, otherwise 1px, aligning lowest contact to row 30. Shift every layer together; preserve 13 frames at 25ms each, without changing character coordinates or a global display offset.
- jump-v4 landing editing frames `7–9, 16–18`: all layers down 1px to row 30. Other offsets are described above.
- `SpriteSM.lowerLeftPixel` uses bottom-origin texture coordinates; code sets Y using logical row plus one. See [initialization rules](../docs/development.en.md#body-movement-and-attack-poses).

## 02_地形独立稿

Complete production traversal comes from `01_动作主稿/haiwang_trident_traversal-v2.aseprite`. Zipline attacks read this directory's merged v3 source. The published directory keeps the ladder compatibility source and production zipline attack; other standalone references remain local.

`haiwang_legacy_ladder_compat.aseprite` preserves four 32×32 frames at 100ms for body slots `184–187`, as references and compatibility slots. Normal climbing uses the newer split group. Dedicated obsolete ladder animations are disabled; body `160–173, 192–197, 560–579` stays transparent. Preserve four frames, canvas dimensions and slot correspondence when editing the compatibility source. Exported compatibility slots alone do not prove a runtime branch uses them.

## 04_死亡碎块

Production input `04_死亡碎块/haiwang_trident_death_gibs-v1.aseprite` exports head, torso, arms and legs into fixed body-atlas gib slots. Keep the golden trident layer blank; no extra weapon gibs. See [validation scope](../docs/validation.en.md).

## 05_贴图

Avatar and four-skill icon sources and matching PNG previews sit directly in the directory. [Avatar and HUD editing](05_贴图/Readme.en.md) owns frame/layer/output correspondence; this index does not duplicate the icon table.

## 06_普攻特效

Production normal-hit and charged-explosion sources sit separately in this directory. See [primary effects](06_普攻特效/Readme.en.md) for selected frames and output mappings.

## Atlas and rebuild constraints

The body atlas is **1024×640**, the weapon atlas **1024×288**, with 32×32 base cells.

- [build_runtime_atlases.lua](../tools/build_runtime_atlases.lua) generates both PNGs and `TridentAtlas.cs`. Skill masks, PNGs and DLL must match; see [building](../docs/development.en.md#building-and-deployment).
- Production frame counts, component layers, groups and tags match exporter expectations. Change the script when changing structure.
- Old attack body slots `640–1007` and padding combinations were removed; weapon `0–35` remains transparent and unselected.
- Follow the mappings above for split movement, full poses, shared crouch slots, cropped melee and blank ladder slots.
- Check nonempty PNGs, dimensions, foot baseline, transparent disabled slots and unchanged compatibility cells. Source frame order and runtime clocks are maintained separately.
