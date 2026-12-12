# Implementation coverage and validation

> [中文](VALIDATION.md)

This page describes release **0.23.2**. Counts distinguish menu entries, supported type/AI combinations, and validation samples; they are not interchangeable.

## Guides

- [Implemented menu coverage](#implemented-menu-coverage)
- [Recorded 0.23.2 checks](#recorded-0232-checks)
- [Validation limits](#validation-limits)

## Implemented menu coverage

The checked Utility Mod “Spawn Enemy” menu has 66 entries. EAI enhances AI for 59 entries, offers health scaling only for 3, and leaves 4 entries to native or externally controlled behavior. The 59 AI entries include 41 exact unit/`PolymorphicAI` combinations, four combat worm types covering six menu entries, and the Drill Carrier, which has no AI component.

| Menu group | AI-enhanced entries | Native or health-only exceptions |
| --- | --- | --- |
| Normal (24) | Mook, Riot Shield Mook, Grenadier Mook, Bazooka Mook, Suicide Mook, Bruiser, Suicide Bruiser, Strong Bruiser, Strong Mook, Scientist Mook, Mech, Brown Mech, Scout Mook, Treasure Mook, Ninja Mook, Jetpack Mook, Jetpack Bazooka Mook, Snake, Attack Dog, Skinned Mook, Elite Bruiser, Mook General, Alarmist | Satan: health only |
| Aliens (6) | Facehugger, Xenomorph, Xenomorph Brainbox, Brute, Screecher, Baneling | — |
| Hell (8) | Hellhound, Undead Mook, Undead Suicide Mook, Warlock, Boomer, Executioner, Lost Soul | Soul Catcher: health only |
| Worms (7) | Boneworm, Boneworm Behind, Alien Worm, Alien Facehugger Worm, Alien Facehugger Worm Behind, Large Alien Worm | Sand Worm: health only; native tunnel/arc path |
| Bosses (6) | Satan Miniboss, CR666, Stealth Tank, Terrorkopter, Terrorbot, Megacockter | — |
| Vehicles (11) | Mook Launcher Tank, Cannon Tank, Rocket Tank, Artillery Truck, Blimp, Turret, Drill Carrier, Mook Truck, Motorbike, Motorbike Nuclear, Dump Truck | — |
| Friendly (3) | — | Pig, Rotten Pig, Villager: native |
| Other (1) | — | Remote Control Car: externally controlled |

Features are saved per enemy and per applicable behavior. A category is a navigation and bulk-edit group, not a shared runtime switch. Health-only entries do not receive AI decision logic.

## Recorded 0.23.2 checks

The release DLL was byte-for-byte identical to the locally deployed DLL and the deployed DLL on the 5700G test machine. On both machines, eight checks covered first-install Terrorkopter defaults, isolation from other enemy defaults, preservation of existing XML settings, and unchanged setting bounds. Three checks on each machine covered English and Chinese Hull/Total boss-health labels and refreshing those labels after a language round trip with unchanged health. These main-menu checks used in-memory settings; they did not rewrite user settings or create combat objects.

In an offline in-memory map, the recorded controlled regression passed 56 skill-geometry and lifecycle checks, 40 existing Terrorkopter checks, 15 attack checks, 18 warm-up checks, six corner checks, six platform checks, seven existing-overlap escape checks, and five narrow-clearance checks. The 8-pixel vertical move succeeded when a 16-pixel descent was blocked. Destroyed blocks with stale burn timers were excluded; live burning blocks remained hazards. Ordinary dash timestamps were excluded while `specialAttackDashTime` and `airdashTime` countdowns remained active. Checks also covered `WhipUnits`, faction filtering, expiration, Predabro's 133-pixel damage circle, cleared or reused player slots, explosion completion, and exclusion of ordinary dead bodies.

Three normal-`Update` burst samples changed the player's height, moved the player across the aircraft, and introduced a temporary obstruction after firing began. `Projectile.Fire` counted six bullets in each sample, matching that instance's configured limit, for 18 bullets total. The aircraft continued to move during all three bursts. With a temporary 0.15-second warm-up and 0.35-second cooldown, the samples also recorded first-shot, later-shot, retraction, and next-burst timing. Separate warm-up checks covered 0, 0.25, 0.8, and 2 seconds and fallback after disabling the enhancement.

Normal-`Update` skill samples recorded actual movement for nine native Indiana `UseWhip` calls and an evasive move from a Predabro death countdown. The test clone was not registered as a network object; the final `SelfDestructRPC` was invoked by the controlled harness, which confirmed that the hazard ended after the explosion. This is not a full player-owned online detonation-chain test.

## Validation limits

The samples above were offline or controlled tests. They do not establish free-combat hit rate, successful evasion of every first hit, complete coverage of every custom skill or map, or full online behavior on both peers. Some online summon, contact-damage, and effect-playback paths in Workshop worlds depend on CustomMapMultiplayer. Historical multiplayer checks apply only to their recorded mod versions and scenarios; they are not a new full-matrix validation of 0.23.2.

No character project source or DLL was changed for the 0.23.2 skill-threat work. The identified public-query integrations preserve native query results and damage. A custom effect without a discoverable damage query or a specific adapter may remain outside automatic threat recognition.

The Chinese validation page retains the detailed release-by-release history: [historical verification record](VALIDATION.md#版本验收记录由新到旧).
