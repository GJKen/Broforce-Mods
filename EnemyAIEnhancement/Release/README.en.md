# Enemy AI Enhancement

> [中文](README.md)

Broforce enemy AI enhancements, version **0.23.2**. Improve target memory, pursuit, attack positioning, and threat response with settings saved per enemy. The Terrorkopter completes native machine-gun bursts while moving; the Boss HUD has independent local display settings.

## Install

Requires the Steam version of Broforce and Unity Mod Manager (UMM). Install UMM for the Broforce profile in r2modman, choose **Settings → Profile → Import local mod**, select this ZIP, and launch with **Start modded**.

For manual installation, exit the game and copy the entire UMM/Mods/EnemyAIEnhancement directory from the ZIP into the current profile's UMM/Mods/ directory. Keep the DLL and Info.json together.

## Update and settings

Preserve the existing Settings.xml when updating. To upgrade from the former EnemyAIMultiplayer name, remove its old DLL and enable only one plugin with Id EnemyAIEnhancement.

The UMM panel supports individual enemy settings and category bulk editing; enemy feature switches remain independent. Boss HUD settings affect only the local display. Online peers should use the same version and matching AI settings.

## Scope

Of the 66 checked enemy-menu entries, 59 receive AI enhancements, 3 receive health scaling only, and 4 retain native or externally controlled behavior. These counts describe implementation scope; they do not mean that every entry has been validated on every map, attack phase, and online configuration.

Read the full [Chinese project guide](https://github.com/GJKen/Broforce-Mods/blob/main/EnemyAIEnhancement/README.md), [English project guide](https://github.com/GJKen/Broforce-Mods/blob/main/EnemyAIEnhancement/README.en.md), and [validation limits](https://github.com/GJKen/Broforce-Mods/blob/main/EnemyAIEnhancement/docs/VALIDATION.en.md). Some Workshop-map effects also depend on CustomMapMultiplayer fixes that are not included in this ZIP.
