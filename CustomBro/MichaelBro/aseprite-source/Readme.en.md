# MichaelBro production artwork

[中文](Readme.md)

[Gameplay](../README.en.md) · [Development](../docs/development.en.md)

The **35 independent action/texture sources, 1 complete rope-action master and 3 legacy rope composite editing drafts** follow Jotabro's action grouping and shared-pose approach. Builds export saved sources without regenerating them. Original PNG attribution remains unconfirmed.

These counts include local reference sources. New legacy weapon sources, composite editing drafts, GIF previews and the unused crossed-knives effect source remain local. Previously tracked historical sources retain version control when moved.

| Directory | Content |
| --- | --- |
| `01_动作主稿` | Movement, climbing, throwing, gestures and compatibility poses |
| `02_攻击动作` | Knife swings and combos, chef-knife throws, startup and retained native melee poses |
| `03_绳索动作` | Hanging/zipline bodies and right-hand throws; `01_旧版武器` and `02_旧版合成编辑` retain previous designs, while `03_完整动作编辑` holds current complete-action editing drafts |
| `04_死亡碎块` | Five native gib poses |
| `05_贴图` | Avatar, special icon, intro portrait, enemy stamp, crossed-knives effect and thrown knife |

Keep native 32×32 pixels and never smooth-scale. The body group retains the head, torso and sleeves. Independent weapon sources supply resting and attacking arms; complete melee/traversal poses retain their own arms. Weapon sources split sleeve/hand and knife/trail layers. Do not erase rectangular shoulder or torso regions; inspect composites against a bright background.

Store each distinct pose once. `tools/art_actions.lua` uses `frames` to map repeated runtime slots to shared source frames. Source durations/tags support editing; code controls runtime timing.

The right-arm layer in rope throw preparation poses must include a connected shoulder, sleeve, forearm and hand. Extracting only skin and blade colors leaves the sleeve missing.

The current rope poses use the left hand to grip and the right hand to wield the knife. Frames 13–18 of the [rope body source](03_绳索动作/hang-and-zipline_倒挂与滑索横移.aseprite) separate the body from the `左手抓绳` layer; the face keeps its direction, the original rope legs remain, and neutral shoulders align with the shared right-hand weapon. Right-hand attacks continue to share sources in `02_攻击动作`: `slash_普通挥刀` and `hold-slash_长按连斩` separate the idle left forearm into `左臂待机`. The export plan hides that layer for rope slots while preserving it on the ground. Weapon offsets in game coordinates are `(-1,+1)` for rope idle and `(0,+1)` during attacks.

`03_绳索动作/01_旧版武器/` retains the old `zipline-idle`, `zipline-slash` and `zipline-hold-slash` weapon sources; `03_绳索动作/02_旧版合成编辑/` retains the three user editing drafts and GIF previews. These references remain outside the export plan. They represent the previous right-hand grip and left-hand attacks and should not overwrite the current left-hand grip sources.

The 768×320 `sprite-patch.png` stores 220 unique body poses for 251 runtime slots. The 416×160 `gun-patch.png` stores 49 unique arm poses for 77 slots. Exporting deduplicates pixels, places long actions first and fills earlier row tails with short actions, retaining one-cell separators. The body uses ten rows. No two occupied cells in either atlas contain identical pixels. Each `*-parts.txt` row is `runtimeSlot,sharedCell`; shared IDs use a logical 32-column stride, while pixel rows use the actual PNG width. Runtime loading reconstructs the native atlas layout.

| Action | Unique source poses | Runtime mapping |
| --- | --- | --- |
| Idle | 1 | Body 0, 3 and 24 share one pose |
| High five | 6 | New-style high five reads body 17–22; 16/23 are compatibility poses unused by this configuration |
| Jump | 4 | Body 64–75 repeats each pose in three slots |
| Roll | 13 | Body 51–63; compatibility 332–339 shares existing poses |
| Ladder slide / single-arm hang | 1 / 1 | Body 168–170 / 171–173 |
| Ordinary / zipline swings | 6 shared | Arms 0–7 / 96–103 use `1,2,2,3,4,5,6,1`; rope slots hide the idle left arm |
| Held combo | 13 new, 5 shared | Arms 64–81 exactly match the 18 poses in row 3 of `gunSprite.png` |
| Right-hand rope idle | Ordinary-slash pose 1 | Arm slot 122, hiding the idle left arm |
| Right-hand rope combo | Shares all 18 grounded combo poses | Arms 104–121; the left hand grips while the right hand uses the original attacks |
| Chef-knife throw | 7 | Body 281–287, source row 9 columns 26–32; release on pose 4 |
| Right-hand rope throw | 7 action poses | Arms 49–55; the first two use the ground throw's hand and knife while the rope body retains its grip |
| Retained standing stab | 6 | Body 288–294 uses `1,2,2,3,4,5,6`; the melee key now uses throwing |
| Retained moving melee | Shared native moving melee | Body 296–302 uses source frames `1,2,2,4,5,6,7` |
| Special startup | Shared native knife action | Body 25, 26 and 28–31 |

Swing timing remains 360 ms across eight logical stages: 45, 45, 30, 50, 60, 45, 45 and 40 ms. Damage is resolved when the displayed arm enters the fourth logical stage, the downstroke contact pose. Ground and airborne throws use complete body poses and hide the independent arms. The seven poses in `knife-throw_厨刀投掷.aseprite` exactly preserve the supplied atlas's sixth non-empty row from the bottom. They were moved out of the compatibility source to avoid storing duplicate poses.

Rope throws retain body slot 119–124 and animate only the right arm. Both body and arm textures now export directly from the complete master, replacing the duplicate standalone arm source. Bodies read each group's first-frame torso and left-grip layers; seven arm stages read the right-hand and knife layers from the body-slot-120 group. Exporting shifts arms down one pixel to compensate for the runtime shoulder offset. Six-frame groups release on stage 3; seven-frame groups release on stage 4.

Edit the [complete rope knife throw master](03_绳索动作/03_完整动作编辑/rope-knife-throw-full_绳索小刀完整动作.aseprite). It uses a native 32×32 canvas with six tags for body slots 119–124. Slots 119 and 124 have six frames each; slots 120–123 have seven each, for 40 frames total. Four layers separate torso/sleeves, left grip, right hand and knife. Builds read these layers directly, so edits no longer need copying to another source.

Five UI/effect/weapon textures are exported: the four-frame 128×64 avatar, 16×16 icon, 242×162 portrait, thirteen-frame 416×32 enemy stamp `specialAnim.png`, and two-frame 32×16 chef knife `throwing-knife.png`. The flight frame preserves the exposed blade pixels from frame 2 of `slash_普通挥刀.aseprite` and adds the 3×2 black grip hidden by the hand; the complete knife is 8×4 with 17 opaque pixels. The embedded frame retains the same grip and blade root. Both frames use the original black, grey 65 and grey 85 colours, without enlarging or outlining the blade. The stamp follows the original reference from left to right at 30 ms per frame and holds its last frame until the enemy dies.

`slaughter-crossed-knives_双刃杀戮特效.aseprite` remains available as an editing reference but is no longer exported or shipped. The current skill traces an outer silhouette blending dark, middle and bright reds sampled from ground blood after compositing the body and arms, excluding internal seams and enclosed cavities. A casting pulse fades in and out over about 0.9 seconds; each marked kill triggers a quick 0.45-second flash, then the outline hides again. Three independent soft flashes with dark gaps play over the final three seconds even without a marked kill.

`run-arms_跑步刀臂.aseprite` saves three unique run-arm poses from the supplied reference and maps them as `1,1,2,2,2,2,3,3`, following the displayed body phase as Broctor Death does. `crouch-arms_下蹲刀臂.aseprite` saves crouch idle and two crouch-walk phases, lowering the arms with the shoulders and raising the knife tip clear of the ground. Both sources separate sleeves/hands and the chef knife into layers and fill arm slots 32–48.

Compatibility sources retain only poses not shared by another action and do not add trigger paths. Native ladder configuration still uses the running body row for ordinary climbing.

`hold-slash_长按连斩.aseprite` stores thirteen new poses; five shared ordinary-slash poses complete the eighteen-frame sequence. The combo lasts 0.81 seconds at 45 ms per pose, resolving sweeps on poses 3, 7, 11 and 15. Slaughter accelerates the same animation clock. Each sweep has an independent target record and hits at most three distinct units.

Original PNGs, the retired exporter and the duplicate moving-stab source remain local; see [MATERIALS.md](../docs/MATERIALS.md).
