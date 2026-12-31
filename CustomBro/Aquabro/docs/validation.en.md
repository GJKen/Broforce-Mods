# Aquabro validation guide

[简体中文](validation.en.md)

[Gameplay](../README.en.md) · [Development](development.en.md) · [Multiplayer](networking.en.md) · [Issue index](../issues/README.en.md) · [Materials index](MATERIALS.en.md)

This page maintains test methods and the limits of existing evidence. Historical reports describe their original build and setup; they do not identify the current deployment or running process. This documentation cleanup did not rerun game tests.

## Levels of evidence

| Level | What it establishes | What it does not establish |
| --- | --- | --- |
| Compilation and offline regression | Assertions for the tested source, stubs and resources | Real enemies, network transport or player experience |
| Paused placement or damage-request diagnostics | Target selection, position, occlusion or production routing | Actual health loss, sustained suction or complete combat |
| Controlled live tests | Results for the specified native objects, states and production paths | Untested phases, enemies, maps or complete cycles |
| Two-peer live tests | Owner and observer behavior for the tested connection and samples | Every latency, late join, three or more players or extreme networks |
| User acceptance | The specific behavior the user checked and accepted | Acceptance of every character mechanic |

See the [test guide](../tests/Readme.en.md) for offline entry points. Full mask comparisons require every byte exported by the protected `tools/auto-optimize/MaskSnapshotLive.cs`; samples and fingerprints are insufficient. Read the newest `.log` and `.trace.log`, including zero-byte files.

## Checking enemies with Utility Mod

The historical right-click spawn-menu audit covered eight groups and 66 entries. Use the normal spawn entry point, create one target at a time, wait for native initialization and check both facings. Presets, off-screen disabling, armor and phase protection affect results. Altering health, team or immunity does not demonstrate normal combat acceptance.

1. Select Aquabro in a test map, remove the previous sample and spawn the target through the right-click menu.
2. Record target selection, actual maelstrom position, suction, health loss and corrosion separately: they are five independent outcomes.
3. Add a closer living target, then test walls, steps, pits and exposed worm sections. Change one condition at a time.
4. Resume normal speed for damage or sustained suction. Paused placement tests do not run a complete damage cycle.
5. Disable infinite specials for ammunition checks. Remove temporary objects and patches, restore settings and close the game afterward by default.

The initial sweep checked 132 placement samples, covering both facings of 66 entries; 59 entries were selected. A later fix covered four omitted damageable worms, Boneworm, Boneworm Behind, Alien Worm and Large Alien Worm, and rechecked both Facehugger Worm variants: six types and 12 new directional samples. The other 57 entries retain their earlier results; this was not a full rerun of all 132 samples.

`SandWorm` has an empty native `Unit.Damage` implementation and needs a separate record. Check underground and emerged Drill Carrier states separately; lifting it manually does not validate natural emergence. The observed Villager preset was invulnerable, which says nothing about ordinary villagers. A cannon arm may be closer than a vehicle center, so selecting it is not necessarily a targeting error.

## Which enemies can be pulled

Automatic placement selects living targets only. Placement eligibility, suction, health loss and corrosion are independent.

| Category | Suction and limits |
| --- | --- |
| Ordinary, shield, jetpack, rocket, ninja and suicide Mooks; dogs, aliens and hell enemies | Eligible under native conditions and valid contact; intact corpses can also be pulled, individual gibs cannot |
| Heavy Mooks and their intact corpses | Native resistance is retained with corresponding compensation; corpses remain dead |
| Mech, Brown Mech, Satan, Satan Miniboss and CR666 | Retain native resistance, immunity and phase restrictions; sustained lifting is not guaranteed |
| Tanks, Terrorbot, helicopters, trucks, turrets, bikes, drillers and giant worms | May qualify for placement or damage, but are not continuously lifted |
| Pigs, villagers, RC cars, crates, cages and independent Boss parts | No continuous suction |
| Acid-melting, invalid, allied, invulnerable, wall-blocked or out-of-range targets | Excluded from the corresponding suction path; placement alone proves no suction |

Native corpse tests covered ordinary and heavy Mooks in both directions, four controlled live cases after native lethal damage. They did not cover the full skill damage cycle or multiplayer.

## Checks by attack or skill

| Area | Required boundaries |
| --- | --- |
| Primary and charged attacks | Tip sweep, close and fast targets, walls, visible inner/outer splash contact, late entrants, deduplication and independent Boss parts |
| Tidal wave | Living obstacles, movement after a kill, one 26-point hit without blocking for Big Guy/Grenadier, native cycles and budgets for other large targets |
| Shark hunt | Support, ladders, remote input, terrain, side walls, low ceilings, flight after breaking a wall and nose-first entry; body damage separately from fixed splashes |
| Maelstrom | Placement, suction, health loss and corrosion recorded separately; exposed worms, corpses, independent ownership, wall expansion and final visual frame |
| Abyssal spring | Low steps, high walls, cages and delayed columns; shared seven-hit limit, 0.12-second interval, group contamination and blood-color clock |
| Shared | Native armor, weak points and phases; wall occlusion for interception and acid uptake; teams, authority, pause, death and disable cleanup |

Intercepting Boss damage requests establishes routing only. Actual health loss on temporary native parts is still not a full Boss fight. The live slug-head health probe timed out. The Satan head test temporarily opened proxy protection; actual damage to all six arms remains unverified.

## Acid eligibility audit

Historical isolated copies from the same menu presets compared native `DamageType.Acid` with direction 0 against stage-two tidal wave, maelstrom pulses and spring production contact. Initially 31 entries could be coated. After the shield fix, 29 were rechecked successfully. Both jetpack copies were removed by the base game before impact; they retain old evidence only and count as neither revalidated nor immune. Directed contact does not validate full melting, normal combat or multiplayer.

### Existing coating comparisons

| Menu entries | Result and limits |
| --- | --- |
| Mook, Strong Mook, Scientist Mook | Native acid coating |
| Suicide Mook, Suicide Bruiser, Undead Suicide Mook | All three coat; the first two suppress native detonation when coated, without extending that claim to the undead variant |
| Bruiser, Strong Bruiser, Elite Bruiser | All three coat |
| Scout Mook, Treasure Mook | Native coating |
| Riot Shield Mook | Spring direction blocking fixed; native direction-0 acid comparison passed |
| Jetpack Mook, Jetpack Bazooka Mook | Pre-fix evidence after initialization only |
| Grenadier Mook, Bazooka Mook, Ninja Mook, Skinned Mook | Native coating |
| Attack Dog, Hellhound | Native coating |
| Mook General, Alarmist, Satan | Native coating; ordinary Satan is distinct from Satan Miniboss |
| Undead Mook, Warlock, Executioner, Soul Catcher | Native coating |
| Lost Soul | Native special acid reaction; no requirement for ordinary soldier death animation |
| Pig, Rotten Pig, Remote Control Car | Native coating |

### Native conditions and untested boundaries

| Type | Handling |
| --- | --- |
| Mech, Brown Mech, Boomer, Satan Miniboss | Preset `canBeCoveredInAcid=false`; retain ordinary water damage |
| Snake, Facehugger, Xenomorph, Brute, Screecher, Baneling, Xenomorph Brainbox | Native Acid damage skips ordinary coating; some have special deaths. Ground pools call CoverInAcid through a different entry point, so this is not immunity to all acid |
| Vehicles, non-coatable Bosses and seven worm Boss presets | Retain ordinary skill damage and native armor/weak-point rules |
| CR666 | Native Damage requires being on screen; isolated comparisons did not coat it. On-screen combat is untested, so neither immunity nor a pass was established |
| Villager | Observed preset was invulnerable; immunity was not removed to force a result, and ordinary-state eligibility is unknown |

The confirmed production omission was shield-direction blocking. The user's earlier suicide-enemy failure was not reproduced in its original circumstances; it is neither fully diagnosed nor explained by a type-wide immunity.

## Existing results and open questions

Three optimization rounds on November 21, 2026 reduced the DLL from 100864 to 94208 bytes, saving 6656 bytes or 6.60%. Their checks compared full masks, 506 atlas values, 10019 animation samples and 31 PNG/JSON files, plus targeted two-peer checks. These are historical results, not fresh validation from this cleanup.

User acceptance covers November 17 shark movement, November 16 maelstrom states and low-ceiling breaches. Targeted two-peer checks for pickup HUD behavior with CMM passed. The December 9 running-frame interval of 0.025 seconds was checked locally, without a new observer-side check.

Open areas include final 60Hz trident continuity and scenery occlusion in normal combat, the full blood-color cycle, exact animation latency and joining during charge, all Bosses/maps, three or more players and extreme networks. Character-menu and introduction portrait rendering remains untested. Consult the [issue index](../issues/README.en.md) for individual results and the [materials index](MATERIALS.en.md) for historical paths.
