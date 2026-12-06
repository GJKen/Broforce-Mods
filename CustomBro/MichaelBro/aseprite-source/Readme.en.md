# MichaelBro production artwork

[中文](Readme.md)

[Gameplay](../README.en.md) · [Development](../docs/development.en.md)

The **27 saved Aseprite files** follow Jotabro's action grouping and shared-pose approach. Builds export saved sources without regenerating them. Original PNG attribution remains unconfirmed.

| Directory | Content |
| --- | --- |
| `01_动作主稿` | Movement, climbing, throwing, gestures and compatibility poses |
| `02_攻击动作` | Knife swings, zipline swings, standing stabs, startup and native moving melee |
| `03_死亡碎块` | Five native gib poses |
| `04_贴图` | Avatar, special icon, intro portrait and Slaughter indicator |

Keep native 32×32 pixels and never smooth-scale. The body group retains the head, torso and sleeves. Independent weapon sources supply resting and attacking arms; complete melee/traversal poses retain their own arms. Weapon sources split sleeve/hand and knife/trail layers. Do not erase rectangular shoulder or torso regions; inspect composites against a bright background.

Store each distinct pose once. `tools/art_actions.lua` uses `frames` to map repeated runtime slots to shared source frames. Source durations/tags support editing; code controls runtime timing.

The 768×320 `sprite-patch.png` stores 220 unique body poses for 251 runtime slots. The 192×64 `gun-patch.png` stores 12 unique arm poses for 16 slots. Exporting deduplicates pixels, places long actions first and fills earlier row tails with short actions, retaining one-cell separators. The body uses ten rows. No two occupied cells in either atlas contain identical pixels. Each `*-parts.txt` row is `runtimeSlot,sharedCell`; shared IDs use a logical 32-column stride, while pixel rows use the actual PNG width. Runtime loading reconstructs the native atlas layout.

| Action | Unique source poses | Runtime mapping |
| --- | --- | --- |
| Idle | 1 | Body 0, 3 and 24 share one pose |
| High five | 6 | New-style high five reads body 17–22; 16/23 are compatibility poses unused by this configuration |
| Jump | 4 | Body 64–75 repeats each pose in three slots |
| Roll | 13 | Body 51–63; compatibility 332–339 shares existing poses |
| Ladder slide / single-arm hang | 1 / 1 | Body 168–170 / 171–173 |
| Ordinary / zipline swings | 6 each | Arms 0–7 / 96–103 use `1,2,2,3,4,5,6,1` |
| Standing stab | 6 | Body 288–294 uses `1,2,2,3,4,5,6` |
| Moving / airborne stab | Shared native moving melee | Body 296–302 uses source frames `1,2,2,4,5,6,7` |
| Special startup | Shared native knife action | Body 25, 26 and 28–31 |

Swing timing remains 360 ms across eight logical stages: 45, 45, 30, 50, 60, 45, 45 and 40 ms. Stages four and five cover contact. Heavy stabs use complete body poses and hide the independent arms.

UI exports are the four-frame 128×64 avatar, 16×16 icon, 242×162 portrait and thirteen-frame 416×32 indicator. Compatibility sources retain only poses not shared by another action and do not add trigger paths. Native ladder configuration still uses the running body row for ordinary climbing.

Original PNGs, the retired exporter and the duplicate moving-stab source remain local; see [MATERIALS.md](../docs/MATERIALS.md).
