# Jotabro production artwork

[简体中文](Readme.md)

Assets provided by Discord user **@tongli0800**.

[Gameplay](../README.en.md) · [Development](../docs/development.en.md) · [Star Platinum sources](05_替身_白金之星/Readme.en.md)

This directory holds the layered Aseprite sources used by the current build. Normal builds read saved artwork and export 244 body slots, punching/carrying arms, portraits, the special icon, introduction artwork, and the stand atlas.

| Directory | Content |
| --- | --- |
| `01_动作主稿` | Jotabro's body animations |
| `02_攻击动作` | Punches and zipline attacks |
| `03_死亡碎块` | Jotabro's death gibs |
| `04_贴图` | Jotabro/stand portraits, special icon, and introduction artwork |
| `05_替身_白金之星` | Star Platinum animations |

## Editing conventions

- Animation filenames follow `english-action_中文动作.aseprite`, using lowercase English words joined by hyphens and no character name. Examples include `run_跑步.aseprite`, `punch_普通出拳.aseprite` and `carry-mook-run_搬运小兵跑步.aseprite`. The same rule applies to body, attack, death-gib and stand animations; matching previews share the same filename stem.
- Align character animation to native 32×32 pixel cells. Preserve body-part layers, frame durations, tags, and separate punch-hiding masks. Avoid scaling or smoothing.
- Assign each visible pixel to one body-part layer. Ledge-flip artwork keeps clothing, undershirt, red/blue chains, gold chain, hat, face, arms, legs, and other parts separate. Parasitic death retains its dedicated structure.
- [art_actions.lua](../tools/art_actions.lua) maps source frames to runtime slots. [export_art.lua](../tools/export_art.lua) and [export_mook_pickup.lua](../tools/export_mook_pickup.lua) perform export. Tag names do not determine in-game frame selection. See [build instructions](../docs/development.en.md#local-configuration-and-building).
- To determine whether an animation is used at runtime, check selection conditions in `Jotabro` and its inheritance chain. Exported spare slots do not prove that the current configuration can trigger them.

## Body animations and runtime slots

| Source or action | Slots | Current use |
| --- | --- | --- |
| Idle | 0 | Single standing frame |
| Compatibility jump | 1–2 | Shares jump source frames 1 and 4 |
| Death | 4–5 | Airborne and grounded death |
| Crouch and crouch jump | 6–9 | Shares crouch-walk source frames 8 and 3 |
| Death gibs | 10 | Separate gibs |
| Being suspended | 15 | Ledge/wall-climb source frame 21, triggered by a separate state |
| Special startup and high-five | 17–22 | Six high-five frames; time-stop startup uses throwing poses |
| Standing melee | 25–31 | Standing knife attack |
| Run / crouch walk | 32–39 / 40–47 | Normal movement loops |
| Roll | 51–63 | Native landing and movement conditions |
| Jump | 64–75 | Normal jump, with native arm lift |
| Ledge grab and wall climb | 76–95 | New climbing animation |
| Ground dash | 96–103 | New dash loop |
| Hanging and zipline traversal | 107–118 | Original 12-frame traversal cycle |
| Zipline idle / right-hand punch | 119–124 / 256–261 | Complete source frame 1 for idle, frames 2–7 for attacks; body includes both arms and the chain |
| Rope knife melee | 262–268 | Knife-key attack on a zipline or ceiling hang; only the right arm, knife and trail move |
| Throw | 145–152 | Actual throwing; time stop reuses 8 poses and activates on pose 5 |
| Ladder climb and slide | 160–170 | First 8 frames climb, last 3 slide; the corresponding new branch is disabled, so ordinary ladder movement uses running poses |
| One-arm ladder hang | 171–173 | Exported; the corresponding new idle branch is disabled |
| Jumping and moving melee | 177–183 | Knife attacks while jumping, moving, or on a ladder |
| Ledge flip | 203–214 | Native flip conditions and frame order |
| Alien parasitic death | 248–255 | Neo's inherited parasitic-death branch |
| Flex | 352–375 | Native Flex gesture |
| Elbow slam and landing | 434–437 / 466–469 | Exported; triggering depends on inherited `hasNewAirFlexFrames` |
| Carrying a Mook on a ladder | 472–479 | 8 forward-facing overhead-carry frames; stopping returns to standing carry |
| Mook pickup startup preview | 480–486 | 7 frames for pickup and overhead hold; part of the production runtime animation |
| Ground dash with a Mook | 488–495 | Shares base dash bodies; enemy follows shoulder positions |
| Crouch walk with a Mook | 496–503 | Shares base crouch-walk bodies; stopping holds the first frame |
| Run with a Mook | 504–511 | Dedicated shoulder/sleeve artwork, using the native running clock |

The body atlas deduplicates poses across 244 logical slots. Animation groups have a 1-cell gap. `atlasAfter` joins related groups, `atlasRow` fills a specified row with short animations, and `atlasSortLength` preserves sort priority from before groups were joined. Rope knife melee uses sort length 0 to append after existing actions. Shared cell numbers use a logical stride of 32 columns; the physical pixel-row stride follows the image width.

Rope idle and right-hand punches share one seven-frame source. Their four distinct poses remain in row 3, columns 15–18. Appending rope knife melee produces a 704×384 body atlas. Idle slots 119–124 and attack slots 256–261 keep their playback order through the shared-pose mapping.

## Arms and carrying artwork

### Punching and zipline arms

`02_攻击动作/punch_普通出拳.aseprite` contains 20 standing/crouching punch frames. The build source for ordinary zipline punches is `02_攻击动作/zipline-right-punch-full_绳索右手攻击.aseprite`: frame 1 supplies idle slots 119–124, and frames 2–7 supply attack body slots 256–261. Export uses the visible layers and occlusion order of the current saved complete animation. Runtime hides the separate arm renderer. The old `zipline-attack_绳索单手攻击.aseprite` is no longer built.

`02_攻击动作/rope-melee_绳索近战.aseprite` supplies seven knife poses in body slots 262–268. The user maintains the current complete animation directly, retaining separate body, attacking arm, knife and trail layers. Export follows the saved pixels, visibility and layer order. Normal builds only read this saved source; they do not extract arms again or apply position corrections.

The arm atlas uses 20 columns. Its first row contains 20 consecutive normal-punch frames; later rows hold deduplicated carrying arms and gold-chain masks. Mapping column 5 can specify a native base image. Gold-chain masks cover only pixels present in the source; empty masks in the new run, dash, and jump artwork do not restore an old chain.

### Pickup startup and loops

Pickup startup is a 64×48, 7-frame source with character-part layers, foreground arms, and reference-enemy layers. `mook-pickup.txt` stores source durations in seconds. The code scales the first 6 frames to 0.15 seconds and holds frame 7. On frame 4, one hand moves behind the enemy. The game displays the actual frozen enemy in the scene; reference-enemy layers are not exported. See [time-stop carrying implementation](../docs/development.en.md#time-stop-carrying) for input and target rules.

The 39 carrying foreground-arm frames reuse pixels through `gun-parts.txt`; each cel's `data` stores enemy offsets. Carrying dash and crouch walk share base bodies. The first two pickup frames share idle and the final throw pose. Carrying run and ladder movement retain dedicated shoulder/sleeve artwork. When editing, check body, arms, gold-chain occlusion, and enemy offsets together.

## Portraits, special icon, and introduction artwork

Jotabro's portrait source is 32×64 with 4 frames and exports as 128×64 `avatar.png`. The stand source is 32×64 with normal/attacking frames and exports as 64×128 `stand-avatar.png`. Only the stand atlas adds a dark row with RGB at 20% and unchanged alpha; the character atlas has no dark row. The character source reaches Y=63 and the stand Y=61. The native vertical offset aligns the stand portrait with Jotabro's.

The time-stop charge icon source is 16×16 and exports to `_Mod/special-time-stop.png`. The same-named PNG in the source directory is generated by the exporter and is not an editing source.

`04_贴图/jotabro_登场立绘.aseprite` is a single 192×224 frame with separate `承太郎_前景` (Jotabro foreground) and `白金之星_后景` (Star Platinum background) layers. They export as `intro-portrait.png` and `intro-stand.png`. Pixels and final placement are stored in the source; code controls the fade, 24-pixel movement to the left, and layer occlusion.

The CUSTOM BROS details page composites these two transparent PNGs into a temporary runtime texture, with Star Platinum behind Jotabro. The exporter does not produce a duplicate composite image.

See [Star Platinum sources](05_替身_白金之星/Readme.en.md) for stand animation frame counts, atlas placement, and runtime conditions.
