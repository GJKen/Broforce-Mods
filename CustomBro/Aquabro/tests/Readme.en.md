# Aquabro tests and diagnostic tools

[简体中文](Readme.en.md)

[Gameplay](../README.en.md) · [Development](../docs/development.en.md) · [Validation](../docs/validation.en.md) · [Historical materials](../docs/MATERIALS.en.md)

These tools are for development. They are not runtime dependencies and are not automatically executed or deployed by `BuildAssets.ps1`. Offline passes cover their cases only; live behavior, transport and user experience require separate acceptance.

## Common automated regressions

| Entry point | Coverage |
| --- | --- |
| [Test-Charge.ps1](Test-Charge.ps1) | Charge, throw, cooldown, interruption and non-owner filtering; held enemy throws, tapped stab, invalid/missing targets, pause and frame-rate handoff |
| [Test-WaterBlastZones.ps1](Test-WaterBlastZones.ps1) | Tip sweep, visible splash, inner/outer zones, occlusion, late entrants and Boss deduplication |
| [Test-Spring.ps1](Test-Spring.ps1) | All four skills: terrain, controls, damage, Bosses, interception, contamination, masks and HUD |
| [Test-SpriteInitialization.ps1](Test-SpriteInitialization.ps1) | Body/weapon initialization at spawn and during transport |
| [Test-FrameStep.ps1](Test-FrameStep.ps1) | Pause, frame stepping, moving platforms and high-five time steps |
| [Test-MaskDeflate.ps1](Test-MaskDeflate.ps1) | Full reconstruction of 14 deterministic cases with historical DecodeFrames on .NET 3.5 |
| [Test-MaskRuns.ps1](Test-MaskRuns.ps1) | Historical bit-run decoding: 11 reconstruction cases and eight malformed-input rejections |
| [Test-MaskContext.ps1](Test-MaskContext.ps1) | Current 64-context codec: 11 reconstruction cases, independent frame arrays and nine error rejections |
| [Test-TridentLifetime.ps1](Test-TridentLifetime.ps1) | Targeted trident lifetime and stop/destruction regression |
| [Test-Wave.ps1](Test-Wave.ps1) | Wave movement synchronization and Boss wave regression using existing PNGs/masks |

Legacy DEFLATE/run decoders compile only into their historical tests, not the production DLL. Those tests do not replace current context-codec or full live-mask checks.

## Running the tests

Use PowerShell from the Aquabro root. Ordinary regressions require .NET Framework 3.5 `csc.exe`:

```powershell
./tests/Test-Charge.ps1
./tests/Test-WaterBlastZones.ps1
./tests/Test-SpriteInitialization.ps1
./tests/Test-FrameStep.ps1
./tests/Test-MaskContext.ps1
```

Splash tests read matching `_Mod/water-rocket-explosion.png` and `src/ChargedWaterPixelMask.cs`. Mask scripts use local configuration; DEFLATE tests also need Aseprite and accept `-AsepritePath`.

The four-skill suite also needs Aseprite and `0Harmony.dll`. Set `AsepritePath`/`ReferenceDirectory` in `LocalBuild.json`, or pass them explicitly:

```powershell
./tests/Test-Spring.ps1 -AsepritePath 'aseprite' -ReferenceDirectory './.aquabro-buildrefs'
```

`ReferenceDirectory` must contain `0Harmony.dll`. See [development](../docs/development.en.md#building-and-deployment) for setup. Ordinary scripts remove temporary source/executables. The combined suite retains previews in an ignored temporary directory; it does not deploy or overwrite production sources.

[Build-Wave.ps1](../tools/Build-Wave.ps1) compiles existing generated sources with explicit .NET 2.0/3.5 references. Output/logs go to `bin/WaveNetwork`, without deployment. It accepts `-ManagedDirectory`, `-UmmDirectory`, `-CompilerPath`. Default game paths belong to the original development environment; its compiler comes from local UnityInspectorMod Roslyn tools. Supply actual paths elsewhere. Test-Wave accepts `-HarmonyPath`/`-CompilerPath` and writes to `bin/WaveNetwork/tests`.

## Combined suite and coverage

| File | Main coverage |
| --- | --- |
| [SkillSpringTests.cs](SkillSpringTests.cs) | Combined entry, seven columns and shared budget/contamination, wave, ammunition, interception, HUD; Big Guy/Grenadier take one 26-point hit without stopping the wave |
| [SkillSharkTests.cs](SkillSharkTests.cs) | Remote control, ladder/elevator/Boss support, directional multi-rate flight, low ceilings/walls/pits, post-break movement, pause, fixed splashes, 59 body cells and entry |
| [SkillMaelstromTests.cs](SkillMaelstromTests.cs) | Infantry/vehicle/exposed-worm placement, distributed suction and intact corpses, heavy control, expanded routes, final visual frame and independent ownership |
| [SkillDamageTargetTests.cs](SkillDamageTargetTests.cs) | Unit/Boss/object eligibility, two-stage contamination, native coating and normal-damage fallback |
| [SkillOcclusionTests.cs](SkillOcclusionTests.cs) | Objects behind walls, three barriers' interception/acid uptake, thin walls, projectile-first wall impacts and restored exposure |
| [BossSkillDamageTests.cs](BossSkillDamageTests.cs) | Parts/proxies, protection/deduplication/budgets, wave blocking and post-kill movement, heavy exceptions and saws |
| [BossWaterDamageTests.cs](BossWaterDamageTests.cs) | Normal/charged sweeps, direct-hit priority, scene deduplication, visible pixels and part edges |
| [BossDamageTestStubs.cs](BossDamageTestStubs.cs) | Non-Unit Boss models without frame-level deduplication, exposing duplicate requests |
| [PixelMaskTests.cs](PixelMaskTests.cs) | Edges/diagonals, empty frames, rectangle direction, translation, mirroring, scaling and waterline clipping |

The compiled combined entry accepts `--shark-network`, `--maelstrom-network`, `--wave-network <skill-tidal-wave.png>` and `--shark-flight` for targeted checks. Retain both facings, low/high frame rates, latency/loss/old states, pause, cleanup, instance isolation and normal lifetime. Network stubs do not validate actual two-peer transport or user experience.

Key boundaries include spring 28/maelstrom 36/wave 26 total budgets; exposed-worm placement without relying on registered or nearby root bodies; wall removal expanding only remaining routes; maelstrom finish at displayed frame 24 or skipped-to frame 26; no water in shark slot 19, splashes from 20, and no premature ascent cutoff under indestructible ceilings; contamination RGB decoded from production PNGs; retained and deduplicated death-acid sources; and temporary blood-pool depth changes only while effects are visible and overlapping, restored on final release. Rendering stubs do not replace live pixel comparisons.

## Optional local live diagnostics

Live scripts run inside MCP or another game scripting environment, not as command-line regressions. Some remain local and are absent from release packages; check files and current signatures first. Historical results belong in [materials](../docs/MATERIALS.en.md), not a claim of fresh acceptance.

| File or category | Purpose and limits |
| --- | --- |
| `AcidAllocationLive.cs`, `WaterEffectAllocationLive.cs` | Production collection initialization/reference reuse, shared clocks and pause; initial allocation may vary by version, other mechanics follow the baseline |
| `SizeTrimLive.cs`, `LogicOptimizationLive.cs` | Full animation/506 atlas values/skill cycles, or acid fingerprints, budgets and HUD; choose by candidate rather than using one probe for every change |
| `MaskStorageLive.cs` | Five production queries, boundaries, 100000 stable calls per mask and array references; observe one decode per group before first access in a new process, removing patches in finally |
| `tools/auto-optimize/MaskSnapshotLive.cs` relative to project root | Protected full export; save every byte through absolute `output` argument, not fingerprints |
| `Verify-MeleeThrowLive.cs`, `Verify-MaelstromCorpseLive.cs` | Normal-speed throws or directional suction after native ordinary/heavy Mook deaths; the latter is not a full damage cycle |
| `Verify-UtilityMaelstromPlacement.cs`, `Verify-MaelstromVehiclePlacement.cs`, `Probe-MaelstromPlacement.cs` | Placement and occlusion; paused samples do not validate health loss. See [validation](../docs/validation.en.md#checking-enemies-with-utility-mod) |
| `Probe-BossPieceDamage.cs`, `Probe-SatanPartRouting.cs` | Intercepted requests establish routing only |
| `Probe-BossPieceHealth.cs`, `Probe-GenericCollisionDamage.cs` | Health loss on temporary native parts/unknown receivers, not complete Boss fights |
| `Probe-SlugHeadHealth.cs`, `Probe-SatanDamageSmoke.cs` | Slug probe historically timed out; Satan probe temporarily opened head protection and counted zero arms, without six-arm damage coverage |
| Terrain, occlusion and contamination probes | `Probe-MaelstromExpansion.cs`, `Probe-WaterOcclusionLive.cs`, `Probe-WaterBlastSceneOcclusion.cs`, `Probe-SlimeWaterLive.cs` use real walls/projectiles/acid; read arguments and cleanup first |
| Shark probes and [Preview-SharkBallistics.cs](Preview-SharkBallistics.cs) | Support/flight/entry stills; `x`, `y`, `facing`, `age` arguments. `entry=true` starts 1px above landing, downward 240px/s, horizontal 0 and breach timer 0.7 seconds; age advances from that preset |
| Native parameters, old skills and damage probes | Check `Inspect-*`, `Probe-SkillAdjustments.cs`, `Verify-ProjectileDamage.cs` and others against current paths; copied historical logic is not a production-method test |

Record unsupported thread-allocation counters on old Mono explicitly; heap size is not a replacement. Call `PreviewSharkBallistics.Unload()` after previews, cleaning each loaded assembly's static instance after repeated compilation. Unload scripts/patches, destroy temporary objects, restore settings and close the game by default. Deployment requires complete process exit; wait at least four seconds from confirmed exit before restarting.
