# MichaelBro (Michael Myers)

[中文](README.md)

Version **1.0.0**. Michael Myers from *Halloween*, registered as the independent character **MichaelBro**. Available immediately in **CUSTOM BROS**. Based on Jotabro's Neo foundation and contact routing; compiled independently without requiring or replacing Jotabro.

The supplied reference artwork is in `../角色参考/sprites/`. Artist attribution is not yet confirmed. Editable production artwork lives in `aseprite-source/`.

[Installation](Release/README.en.md) · [Development](docs/development.en.md) · [Artwork](aseprite-source/Readme.en.md)

| Input | Effect |
| --- | --- |
| Hold fire | Repeated knife swings; 0.36 seconds per swing, 8 base damage, contact window begins after 0.12 seconds |
| Melee / knife | Heavy stab; 16 base damage with a longer recovery |
| Special | Spend one charge for five seconds of Slaughter; default capacity is three charges |
| During Slaughter | Swings deal 16 damage, stabs deal 32, knockback is reduced; the overhead red mark shows remaining time |

Pressing special while Slaughter is active does not spend a charge or refresh the timer. Native armour, invulnerability and boss phases still apply. Each strike records targets to prevent repeated damage and checks wall obstruction. Terrain and scenery receive separate, lower damage. Slaughter grants no extra health or invulnerability.

Native movement, ground dashing, rolling, climbing and ziplines remain available. Neo's air dash is disabled. Stand, time stop, carrying and dual portraits are absent from this character's source and package.

Install BroMaker **2.6.2** and its dependencies. Exit the game and extract `Release/MichaelBro.zip` into the active mod profile, placing the runtime files in `UMM/BroMaker_Storage/GJKen-MichaelBro/`. Keep `GJKen-Jotabro/` untouched. The menu supports the supplied portrait and manual intro playback; automatic first-spawn intros are disabled for the Neo-derived loading path in BroMaker 2.6.2.

The project follows Jotabro's directory and partial-class conventions. Saved Aseprite action files drive the artwork build. See the development guide for build instructions and code entry points.

Identical poses share compact body/arm atlases and mapping tables. The package contains a DLL, two JSON files, two shared atlases with their mappings, and four UI/effect textures. Separate normal/armless body atlases are no longer shipped.

Compilation, artwork dimensions, action cells, swing timing and Slaughter state tests have passed. Character selection, actual rendering, full levels, bosses and two-client multiplayer still require live-game validation.
