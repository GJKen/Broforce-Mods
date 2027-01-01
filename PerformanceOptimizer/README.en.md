# Performance Optimizer

> [中文](README.md)

A performance optimization mod for single-player and multiplayer Broforce. It reduces temporary allocations in unit input state and sustained combat effects while preserving original blood emission requests and gib and explosion fragment counts.

## Installation and First Run

Close the game before installing or upgrading. When upgrading, remove the previous mod directory first to avoid duplicate loading. Choose either installation method below.

**Import through r2modman (recommended)**

1. Select Broforce in r2modman, create or select the profile you want to use, and install UMM in that profile. On first use, launch the game once to confirm that UMM loads, then close the game.
2. Download this project's [PerformanceOptimizer.zip](Release/PerformanceOptimizer.zip) and import the ZIP through r2modman > Settings > Profile > Import local mod. The package already includes the DLL and `Info.json` under `UMM/Mods/PerformanceOptimizer`.
3. Launch the game with r2modman's **Start modded**, then enable **Performance Optimizer** in Unity Mod Manager.

**Manual installation**

Extract the same `PerformanceOptimizer.zip` and copy the entire `UMM/Mods/PerformanceOptimizer` directory from the package into the `UMM/Mods` directory of your current configuration. With r2modman, use `UMM/Mods` inside the selected Broforce profile and launch the game with **Start modded**. Enable **Performance Optimizer** in Unity Mod Manager after launching.

Disabling the mod in Unity Mod Manager restores the original processing.

## Usage

The mod settings offer System, 简体中文, and English language options. All five optimizations are enabled by default. Use **Enable all optimizations** to toggle them together, or toggle blood particles and trails, impact blood splashes, fragment collisions, the explosion gib speed fix, and unit input state optimization individually. Changes take effect immediately and are saved automatically. Existing blood splashes finish playing.

For multiplayer, installation on both the host and joining players is recommended. Blood particles, trails, splashes, and collision queries are optimized locally on each machine. Explosion gib velocities are corrected by the peer processing the explosion, then sent through the game's or Custom Map Multiplayer's existing synchronization messages. If only the receiving peer has this mod installed, the incoming velocities may already be incorrect. Two-peer testing used Custom Map Multiplayer's direct LAN connection.

- When one explosion hits multiple enemies, the original game repeatedly amplifies the upward impulse while iterating over them. For regular enemies and aliens, death gib impulses are calculated from each enemy's distance to the explosion, preserving the single boost near its center. Gib trajectories and the blood particles emitted along them change accordingly. Damage and knockback calculations for the characters themselves remain unchanged.
- Red and green blood reuse particle arrays from the first particle onward, including both trail levels. If the particle count no longer matches the cache, particles are read from the game again. Worm slime and particles of other colors remain handled by the game.
- Once the combined red and green blood particle count reaches 1,024, six types of impact blood splashes are batched using their original materials. Batching stops after the count stays below 256 for 0.1 seconds. Existing splashes finish playing.
- When gibs and ordinary debris make at least 32 wall queries in a frame, collision query arrays are reused. This mode stops when a frame has fewer than 16 queries. Grenades and special projectiles retain the game's original handling.
- These thresholds only determine when processing modes change; they do not cap effect counts. Blood stains, damage, and death checks remain handled by the game.

Other mods that rely on a separate `Puff` object for every blood splash may not observe those objects while batching is active. Brief pauses can still occur during garbage collection, scene transitions, or the first allocation of memory for dense effects.

Unit input state optimization reads and writes the 11 `InputBits` flags with bit operations instead of allocating boolean arrays and `BitArray` objects every frame for each unit. Bit ordering and RocketLib input filters are preserved. It operates locally on each peer without changing the network protocol.

## Local build

From the repository root, run `powershell -File .\PerformanceOptimizer\BuildAndDeploy.ps1`. The script reads the game and UMM paths from the local `CustomMapMultiplayer/LocalBroforcePath.props` file, compiles with .NET 3.5, writes the package to `PerformanceOptimizer/Release`, and installs it locally. Add `-SkipDeploy` to generate the package without deploying it.
