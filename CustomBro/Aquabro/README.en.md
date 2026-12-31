# Aquabro

[简体中文](README.en.md)

Portrait artwork provided by Discord user **@tongli0800**.

English edition updated December 4, 2026, based on the gameplay guide updated November 21, 2026. Damage values are base values; armor, invulnerability, weak points and game modes still affect actual damage.

[Installation and updates](Release/README.en.md) · [Mechanics and development](docs/development.en.md) · [Artwork and slots](aseprite-source/Readme.en.md) · [Materials index](docs/MATERIALS.en.md)

| Maintenance and validation | Guide |
| --- | --- |
| Methods, existing evidence and open questions | [Validation](docs/validation.en.md) |
| Multiplayer integration, dependencies and ownership | [Networking](docs/networking.en.md) |
| Automatic size reduction and history | [Usage](docs/auto-optimize.en.md) · [Historical materials](docs/MATERIALS.en.md) |
| Individual issues and verification limits | [Issue index](issues/README.en.md) |
| Local regression and live diagnostics | [Test guide](tests/Readme.en.md) |

## Controls

Aquabro uses your game key bindings. Running, jumping, wall climbing, ladders, ziplines and wall flips follow the base game. He has no extra movement speed, jump height or acid resistance.

| Input | Effect |
| --- | --- |
| Hold Fire, then release | Throw the trident; charging for 0.5 seconds produces an empowered throw |
| Melee / knife | Tap to stab forward; hold near a throwable Mook to grab and throw it |
| Flex | Cycle through the four skills |
| Special | Cast the selected skill; press again while steering the shark to make it breach |
| Left / right while steering | Move the shark |
| Down while steering on a ladder | Leave the ladder support and descend to the ground below |

## Primary attack: trident throw

You can charge while running, jumping, climbing ladders, riding ziplines or crouching. A full charge can be held indefinitely; it does not release automatically or gain more power. Releasing Fire throws in your current facing direction. Crouching lowers the release point by 3 px. Each throw has a 0.2-second cooldown, during which the next charge cannot accumulate. Throwing also alerts nearby wildlife.

Melee, casting, flexing, incapacitation and other exclusive actions cancel the charge without throwing. If Fire remains held after the action ends, charging restarts from zero.

| Property | Normal throw | Fully charged throw |
| --- | --- | --- |
| Flight speed | 400 px/s | 664 px/s |
| Splash damage | 8 | 14 in the inner area; knockback only in the outer area |
| Damage window | One hit on contact | Can hit enemies entering the blast during its 0.6-second lifetime |

The trident tip can hit point-blank targets. Its first contact creates one splash and destroys the projectile; it does not pierce targets and detonate repeatedly. The direct tip hit and splash do not deal two separate damage instances. Solid walls block the throw. Normal throws can also damage terrain and nearby objects. Hitting an enemy rocket may trigger the splash early; the rocket takes damage or explodes according to its own rules.

The trident does not remain in walls as a platform or carry impaled Mooks. It turns into a splash on impact.

### Normal splash and charged water blast

A normal splash has a 12 px damage radius. Its remaining animation is visual only. The charged blast checks contact between the visible water and an enemy's body: targets within 25.2 px of the center take damage; outer contacts receive knockback only. Each enemy is processed once. An enemy knocked back by the outer area does not take another hit upon entering the inner area. Some Boss weak points receive neither damage nor knockback from outer contact and can still be hit if they later enter the inner area.

Walls block both damage and knockback. Destroying a wall before the charged blast ends can expose new targets to it. Terrain, objects and nearby damageable enemy projectiles are processed only when the blast starts, with destruction ranges separate from the enemy damage area. Neither attack leaves a damaging or slowing puddle after the water disappears.

## Melee: forward stab and Mook throw

The stab works on the ground, while crouching and in the air, using the base knife's damage and range. It hits at about 0.114 seconds and ends at about 0.179 seconds. Ground movement continues at half speed; airborne Aquabro falls normally.

Stabbing ends the extra ascent from holding Jump. Stabbing immediately after takeoff may therefore produce a lower jump than continuing to hold Jump; it does not suspend Aquabro in midair.

Hold Melee near an ordinary throwable Mook to grab and throw it forward without first stabbing it. A tap still stabs. Holding the button near an enemy the base game does not allow you to throw, or with no valid target nearby, produces a stab instead. Mook throws and grenade returns follow the base game.

Standing on pigs or other animal platforms uses the native melee animation and hit path. The dead-pig knife reaction still needs live acceptance.

## Skill selection and shared casting rules

Tidal Wave is selected initially. The four skills share **5 charges**. Flex cycles through **Tidal Wave → Shark Hunt → Maelstrom → Abyssal Spring**. The selected icon appears in the base game's special-ammo display. Each player selects independently, and the selection survives respawning within the same game process.

Picking up a base-game special item, such as an RC car or air strike, temporarily gives its icon priority. Once that item is used up, the display returns to the selected Aquabro skill. Ordinary ammo pickups replenish charges without changing the selection.

- Each cast releases about 0.13 seconds after raising the trident and consumes one charge, even if it hits nothing. All seven spring columns cost one charge together; making the shark breach costs no additional charge. Switching skills does not refill ammo. Refills and respawns follow the base game's rules.
- You cannot switch during a stab, cast or shark-control session. The current casting animation must finish before another cast starts.
- Tidal Wave, Maelstrom and Abyssal Spring can be cast in the air without forcing Aquabro to land. Shark Hunt requires support, as described below.
- Switching skills or moving Aquabro does not move water already cast. Waves, maelstroms and springs can overlap, with damage calculated separately for each cast. Other skills become available after the shark breaches, but another shark cannot be cast until the first one finishes.
- Water effects are not platforms. Enemies can pass through them; damage, suction and knockback follow each skill's own rules.

| Skill | Base damage per target | Environmental damage |
| --- | --- | --- |
| Tidal Wave | One hit for 26 against ordinary Mooks, machine-gun heavy Mooks and grenadier heavy Mooks; other large enemies, vehicles and Bosses take 2 per hit, up to 26 per cast | Terrain and objects |
| Shark Hunt | No damage while submerged; one breach hit for 28 | Terrain and objects during flight; after landing, contact damage remains only against crates, barrels, cages and saw blades |
| Maelstrom | Up to nine hits for 3, followed by a final hit for 9; maximum 36 | Crates, barrels, cages and saw blades; no ordinary terrain destruction |
| Abyssal Spring | 4 per hit; all seven columns share a maximum of seven hits / 28 against one target per cast | Crates, barrels, cages and saw blades; no ordinary terrain destruction |

Maximum damage requires sustained contact and a vulnerable target. It is not guaranteed. Death by acid melting after successful corrosion follows the base game's acid rules separately.

## Tidal Wave (`tidal-wave`)

The wave travels horizontally in the cast direction at 160 px/s. It stays active for 1.5 seconds, covering at most 240 px, then fades for 0.5 seconds.

It keeps its release height. An airborne wave does not fall to the ground, descend into pits or climb steps.

- Machine-gun heavy Mooks (`MookBigGuy`, including subclasses) and grenadier heavy Mooks (`MookGrenadier`) take one base hit for 26 from a given wave. They do not stop it even if they survive, and the wave does not force a kill based on their remaining health. Successful contaminated-water corrosion still uses the base acid effect.
- Ordinary Mooks, crates, barrels and cages do not stop the wave. Other living large enemies, vehicles, solid Bosses and intact walls do. The wave continues attacking while blocked.
- If the blocking target dies or the obstacle is removed, the wave resumes using its remaining time. Its lifetime does not extend.
- Supporting floor tiles below the waterline are protected.

## Shark Hunt (`shark-hunt`)

Aquabro must have ground or ladder support both when beginning the cast and when releasing it. The cast cannot start during a jump, fall, wall action or zipline ride. Losing support before release cancels the cast without spending a charge.

- **Remote control:** the camera follows the shark. Aquabro stays behind without active player control or additional invulnerability; he still falls if his support is destroyed. The submerged shark moves left or right at 90 px/s and can turn around. Releasing both directions, or holding both, stops it. While submerged, it only frightens nearby living enemies with a clear line of sight. It does not attack, intercept projectiles or absorb acid.
- **Support:** the shark descends directly to the bottom of a pit with a floor and stops before bottomless pits. On ladders, left/right movement preserves its height; Down leaves the ladder support. It cannot pass through solid floors. Elevator tops can carry it. Boss tops can support it but do not carry it along.
- **Steps, crates and barrels:** it can descend to lower ground but cannot climb a vertical step one tile high. Crates and barrels neither block nor support the submerged shark, and submerging through them does not destroy them. Casting while standing on one places the shark on actual ground below, if present.
- **Breach:** release Special and press it again to breach manually, or wait for the control timeout. Holding the original cast button does not cause an early breach. The timeout uses the base Dredd guided missile's lifetime, with a 4-second fallback if its resources are unavailable. The camera returns immediately on breach; Aquabro regains control after at least about 0.25 seconds.
- **Flight:** the shark launches forward and upward in its last facing direction, cannot turn afterward, and falls under gravity. On level ground it travels about 64 px. Terrain destruction follows actual contact with the shark's body. It continues through destructible obstacles once they are removed; indestructible side walls stop forward movement. An indestructible overhead surface does not cut short its ascent: it still reaches its normal maximum height and plays the full leap animation. In deep pits it keeps falling until actual ground contact triggers landing. Flight over a bottomless pit lasts at most 4 seconds.
- **Landing:** the ending lasts about 0.45 seconds. Takeoff and landing splashes remain fixed at their respective positions; damage follows only the shark's body. The first frame of nose contact shows only the body; the landing splash starts on the next frame as it submerges. The exposed body can still hit during landing. The last roughly 0.05 seconds are visual only. Each target can be hit at most once by the same shark.

## Maelstrom (`maelstrom`)

The maelstrom appears on the ground below the nearest living enemy in front of Aquabro. Infantry, heavy Mooks, tanks, mechs and exposed worms can all be placement targets. Being a valid placement target does not imply the enemy can be pulled into the water.

- Target search is limited to 180 px horizontally and 96 px vertically. The target must be vulnerable, unobstructed and have ground within 80 px below it. Distance includes both horizontal and vertical separation; enemies behind Aquabro are excluded.
- With no target, placement is attempted 70 px ahead, stopping about 8 px before a wall. If no ground is found, the effect opens near Aquabro's current height. It does not retarget or search for ground again after spawning.
- It moves within 48 px to either side of its spawn point along **start → right end → left end → right end**. It stays active for 3.6 seconds and fades for 0.6 seconds. The first leg is always toward screen-right, regardless of Aquabro's facing direction. If a wall is immediately to the right, that leg may be short or absent. Walls and the edges of overhead platforms constrain movement. Removing a wall only expands the remaining route; it does not repeat completed turns or extend the lifetime.
- Its height remains fixed after spawning. It does not descend over pits or after its floor is destroyed, so it cannot follow enemies down to the bottom of a pit.
- Ordinary Mooks, heavy Mooks, dogs, aliens and hell infantry can be pulled. Intact corpses can also be lifted, including targets killed during the effect. Loose gibs and limbs are not pulled separately. Targets already melting from acid are not pulled.
- Captured enemies occupy separate positions and tumble through the water instead of stacking at one point. Living heavy Mooks are also interrupted while held continuously.
- Captured enemies remain attached through gaps between water sprites, but leaving the area or moving behind a wall breaks the pull. Armored enemies and certain Bosses retain their base-game knockback resistance. Tanks, large mechs, helicopters and worms cannot be held continuously; see [eligible suction targets](docs/validation.en.md#which-enemies-can-be-pulled).
- Damage pulses every 0.4 seconds. A final hit throws targets outward and upward, except when corrosion is triggered or continued. Damage ticks missed during severe lag are not replayed.

Worm placement uses an exposed, damageable body part. Retracted or armored states may be ineligible. The distinction between worms and an underground drilling vehicle is covered in the [enemy validation guide](docs/validation.en.md).

## Abyssal Spring (`abyssal-spring`)

Up to seven columns spread outward from Aquabro at 30 px intervals. The center column starts first; the three pairs on either side follow after 0.14 / 0.28 / 0.42 seconds. Each column stays active for 0.9 seconds and fades for 0.5 seconds.

- The spread can follow one-tile steps. Tall walls cancel columns behind them. Crates, barrels, cages and railings do not block the spread, but actual walls behind them still do.
- Positions are determined once at release. Destroying a wall afterward does not add missing columns, and moving floors or elevators do not trigger another ground search. If ground is unavailable, the spread reuses Aquabro's height or the previous placement height, so columns can appear in midair.
- The three left columns face left; the center and right columns face right, regardless of Aquabro's facing direction. The outermost pair is larger but deals the same damage.
- A column can hit repeatedly, but the entire group shares a maximum of seven hits per enemy and a minimum 0.12-second interval. Only the first hit launches the target upward and away from the column that hit it. When several columns contact a target simultaneously, the right column takes priority.

## Blood-water colors: all four skills

When skill water contacts an unobstructed native blood pool, it immediately begins a 0.85-second transition to blood-water colors. Leaving the pool does not stop the transition, and further contact does not restart it. Shark Hunt changes only its submerged, takeoff and landing water; the shark itself keeps its original colors. All columns from one spring cast share the transition. Each new cast starts independently, and pausing freezes progress.

Blood-water colors preserve the skill's damage, ammo use, collision rules and lifetime. A column may fade before becoming fully red. Blood-water coloring does not cause corrosion. Acid contamination remains independent and takes color priority. See the [blood-water assets](aseprite-source/03_特殊技能/血水/Readme.en.md) for source artwork and palette details.

## Acid contamination and corrosion: wave, maelstrom and spring

Only these three skills can become contaminated. Normal trident splashes, charged water blasts and sharks do not absorb acid or turn green. Existing contaminated water nearby does not contaminate a newly thrown trident.

Active water becomes contaminated on unobstructed contact with enemy acid projectiles, acid pools or corrosive surface acid left by dead enemies. Each distinct source adds one level, up to two:

| Water | Corrosion chance |
| --- | --- |
| Clean blue | 0% |
| Light green | 50% |
| Bright green | 100% |

- Each valid hit makes its own attempt. A failed attempt deals ordinary water damage. Contamination does not retroactively change earlier hits. Maelstrom and spring can try again on later hits if any remain; a wave cannot retry against an ordinary Mook it already hit.
- **All columns from one spring cast share contamination**, including columns appearing later. Separate casts and skills do not contaminate each other. A new cast starts clean.
- Each color transition takes about 0.3 seconds, but the new corrosion chance applies immediately upon absorption. Contamination does not wear off, extend the water's lifetime or restore spent hits.
- Acid pools are not drained, and the same pool source cannot upgrade the water repeatedly. A connected pool can contain several sources. With overlapping water effects, the first valid contact in spawn order absorbs an acid projectile. Bright-green water still consumes projectiles and may leave no acid for clean water behind it. Fading effects stop absorbing acid; sharks never absorb it.
- Corrosive acid left on floors, walls or ceilings can also contaminate water. The same individual source does not upgrade it repeatedly, but acid spread over multiple terrain blocks can raise it directly to bright green. Absorption does not remove the surface acid. Ordinary blood stains and green decorations are not acid sources.

Successful corrosion turns an enemy green and makes it panic and melt according to the base game's acid rules. That hit adds no knockback, and maelstrom stops lifting the acid-covered target. Further contaminated-water hits preserve the acid effect. Clean water and other attacks may still break the target apart early. Applied acid is not removed when the water ends, the selected skill changes or Aquabro dies.

Green water does not double damage or deal the table's damage followed by a separate poison hit. On a successful corrosion attempt, that hit applies acid instead, leaving panic and melting to the base game. A high-health enemy vulnerable to acid may therefore melt even if the skill's listed damage would not kill it.

Ordinary Mooks, heavy Mooks, shield Mooks and the three suicide-Mook types can corrode. Ordinary and heavy suicide Mooks no longer detonate once acid is applied. Aliens, ordinary flying insects, vehicles, Boss parts and enemies that cannot receive attached acid retain normal skill damage. Flying hell skulls use their special acid response. See [acid behavior by enemy type](docs/validation.en.md) for the detailed list and limits.

## Contact, damage, Bosses and projectile interception

- In cooperative play, water attacks do not directly damage teammates, and friendly bullets pass through. In competitive modes, water can hit other players and may intercept their projectiles. Maelstrom does not automatically target another player's position, and the submerged shark does not frighten players. Hazards from destroyed floors or detonated crates and barrels follow the base game.
- Hits follow the water's currently active shape, with a 5 px margin at its edges; transparent canvas does not count as attack range. Solid walls block attacks, projectile interception and acid absorption. Boss armor, weak points and phases still apply. Contact with several parts of the water does not multiply damage to one body part; independent weak points are processed separately.
- Tidal Wave, Maelstrom and Abyssal Spring continuously extinguish enemy projectiles they contact, without a projectile-count limit. Friendly projectiles pass through. Extinguished missiles do not explode. Interception continues after the skill's damage budget is exhausted, but both attacks and interception stop during the fade. These effects do not protect against melee or explosions already in progress.
- Normal splashes and charged water blasts provide no sustained projectile barrier. A charged blast damaging nearby rockets may make them explode under their native rules.
- Ordinary grenades are not directly extinguished like bullets or rockets. A grenade thrown into the water can still explode.
- Fixed saw blades must first be knocked loose; they can be destroyed after their temporary invulnerability ends. All four skills can break enemy corpses, while normal and charged trident splashes only damage living targets.
- Tidal Wave, Maelstrom and Abyssal Spring continue if Aquabro is stunned; the shark ends immediately. Death or disabling the character clears all active skills. Pausing freezes skills, contamination and corrosion.

The shark's breach, spring release and each spring column produce light screen shake. Maelstrom adds no custom shake. Charged water blasts shake the screen lightly only near Aquabro. Animation and rendering details are in the [technical guide](docs/development.en.md#animation-portraits-and-hud).

## Introduction portrait

The CUSTOM BROS details page and introduction use the same Aquabro portrait. The introduction can be replayed from the details page. The [artwork guide](aseprite-source/05_贴图/Readme.en.md#introduction-portrait) documents the editable source and export. One shoulder-armor pixel now matches the adjacent armor color; all other pixels and the transparency outline are preserved. Existing first-spawn records are retained. Actual menu and introduction rendering still need gameplay testing.

## Validation scope and known issues

Offline regression, controlled live tests, two-peer checks and user acceptance are recorded separately. Shark movement, maelstrom states and low-ceiling breaches have specific user acceptance. Final trident flight continuity, the full blood-color cycle, exact animation latency and late joins, and all Bosses/maps retain untested boundaries. Portrait rendering also needs gameplay testing. See the [issue index](issues/README.en.md) and [validation guide](docs/validation.en.md); historical reports do not identify the currently running version.

## Installation and updates

Install Unity Mod Manager, RocketLib and BroMaker **2.6.2 or newer** first. Exit the game, then copy the complete `UMM/BroMaker_Storage/GJKen-Aquabro/` folder from `Release/Aquabro.zip` into the active mod profile's `UMM/BroMaker_Storage/`. Other installations can use the `BroMaker_Storage/` directory actually read by BroMaker. Install the DLL, both JSON files and all PNG files together, then select Aquabro in **CUSTOM BROS**.

When upgrading from the old folder name, rename `BroMaker_Storage/Aquabro/` to `GJKen-Aquabro/` before installing the update. See the [installation guide](Release/README.en.md) for full steps and the [multiplayer guide](docs/networking.en.md) for matching framework requirements. `bin/` and `obj/` are build and test working directories, not installation sources.

## Building, closing the game and deployment

Copy `LocalBuild.example.json` to `LocalBuild.json` and configure Aseprite, build dependencies and deployment directories. Then run from this project directory:

```powershell
./BuildAssets.ps1 -SkipDeploy  # Build only
./BuildAssets.ps1             # Build and deploy
./tools/Package.ps1           # Repackage the existing _Mod output only
```

The final package is `Release/Aquabro.zip`, with its unpacked character folder under `Release/UMM/BroMaker_Storage/GJKen-Aquabro/`.

Terminate Broforce and confirm it has exited before deployment. The DLL, PNGs, atlases and hit masks must be updated together; the script also copies the character JSON. After any required in-game validation and cleanup, close the game unless it needs to remain available. Documentation-only changes require neither a build nor a game launch.

See the [build and deployment details](docs/development.en.md#building-and-deployment) for dependencies and copy rules. The [validation guide](docs/validation.en.md) records existing evidence and open questions.
