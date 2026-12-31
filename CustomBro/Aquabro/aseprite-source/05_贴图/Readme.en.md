# Avatar, introduction portrait and skill HUD sources

[简体中文](Readme.en.md)

This guide owns source frames, layers and export mappings. Icon shapes, spacing, ammunition display and behavior belong in [development](../../docs/development.en.md#portraits-skill-icons-and-introduction-artwork). Sources and PNG previews sit directly in this directory, without an icon subdirectory.

## Avatar editing

[avatar.aseprite](avatar.aseprite) has four 32×64 frames: normal, smiling, shouting and dead. [avatar.png](avatar.png) is a 128×64 horizontal export. The source was imported losslessly from the existing PNG, with an original-pixels layer and an empty revision layer. The original layered project was not found; these layers do not reconstruct it.

Edit the revision layer and export with [export_avatar.lua](../../tools/export_avatar.lua). Builds read Aseprite; the PNG is a preview/runtime output. Editing the PNG alone does not update the source.

## Introduction portrait

[aquabro_登场立绘.aseprite](aquabro_登场立绘.aseprite) was imported from the reference `aquaman-portrait.webp`: RGB, 192×224, one frame. The original-pixels layer preserves the import; the revision layer changes one shoulder-armor pixel. The 276×302 original was trimmed of transparent padding and placed at canvas X=2, Y=43 without scaling. The result has 35 visible colors and preserves every opaque pixel position and the transparent silhouette.

As requested, the zero-based shoulder pixel `(69,105)` changed from `#B18C43` to the adjacent lower-left armor color `#B17D43`. Near-white eyes and belt remain unchanged. The current WebP is lossless, which does not prove there was no compression before upload. This is a local palette correction, not a confirmed transmission defect.

[export_portrait.lua](../../tools/export_portrait.lua) composites [intro-portrait.png](intro-portrait.png) for both character details and introduction. `_Mod/Aquabro.json` supplies `cutscene`; runtime uses `_Mod/intro-portrait.png`. Aquabro inherits `CustomHero` and uses BroMaker's native entry, without Jotabro's first-introduction patch or layered Stand animation.

## Skill icon editing

[skill-hud-icons-v3.aseprite](skill-hud-icons-v3.aseprite) is 16×16 with four frames and three layers: contour/shadow, water/shark, wave crest/highlight.

| Source frame | Skill | PNG in this directory |
| --- | --- | --- |
| 1 | Tidal wave | [special-tidal-wave.png](special-tidal-wave.png) |
| 2 | Shark hunt | [special-shark-hunt.png](special-shark-hunt.png) |
| 3 | Maelstrom | [special-maelstrom.png](special-maelstrom.png) |
| 4 | Abyssal spring | [special-abyssal-spring.png](special-abyssal-spring.png) |

[export_skill_icons.lua](../../tools/export_skill_icons.lua) exports each frame separately. The default icon directly uses frame 1, [special-tidal-wave.png](special-tidal-wave.png). It updates this directory's previews and the build output. Export only reads existing sources; it does not redraw or overwrite them. [BuildAssets.ps1](../../BuildAssets.ps1) waits for avatar/icon exporters.

Future shape changes use the production source as the authority; update the icon descriptions in development alongside them.
