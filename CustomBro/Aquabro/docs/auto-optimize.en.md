# Aquabro automatic size-reduction guide

[简体中文](auto-optimize.en.md)

[Gameplay](../README.en.md) · [Development](development.en.md) · [Validation](validation.en.md) · [Materials](MATERIALS.en.md)

The task reduces the final Aquabro.dll byte count while preserving mechanics. Users can ask the maintenance agent to inspect, start, continue or stop it in natural language. Live status comes from the controller and processes; this guide and historical sizes do not imply a running task.

## Objective and acceptance

Each round must save at least 512 DLL bytes using the same production compiler and parameters. Equal/larger output or source-line/operation reductions alone are rejected. Embedded data cannot be moved into extra files/dependencies, pixels cannot lose precision, and features cannot be removed. Damage, timing, ownership, input and lifecycle rules remain unchanged.

All five complete masks exported from old/new game processes must match dimensions, frame counts and every byte. Mechanism comparisons, offline regressions and deployment checks follow the round instructions. Do not modify a candidate that cannot be reliably validated or replace full bytes with sampled fingerprints.

## Operation entry points

Read the [controller handoff](../tools/auto-optimize/HANDOFF.md) first and inspect existing processes, status and sessions. Desktop start/status/stop entries and Start.ps1 manage the task. Never start a second controller or edit Aquabro concurrently while it runs.

```powershell
./CustomBro/Aquabro/tools/auto-optimize/Start.ps1 -Action start
./CustomBro/Aquabro/tools/auto-optimize/Start.ps1 -Action status
./CustomBro/Aquabro/tools/auto-optimize/Start.ps1 -Action stop
```

Run these from the repository root. The controller's Codeg CLI explicitly requests effort max for rounds/retries; verify actual launch/session details using the handoff. Repository-wide session rules take precedence. Complete Chinese task instructions belong in a UTF-8 handoff file in the workspace; old stdin examples are not the current new-session procedure.

## Round execution and acceptance

1. Snapshot actual workspace/deployment bytes, including uncommitted changes.
2. Record the loaded baseline module, complete masks and affected behavior before editing; choose one candidate with measurable byte savings.
3. Run necessary offline checks, terminate the game and confirm exit before building/deploying; wait at least four seconds before restarting.
4. Verify the new loaded module in a fresh process and repeat mechanism/boundary checks, independently comparing production build sizes and full masks.
5. Retain only accepted candidates and write reports under materials/optimization/, updating the existing index. Do not create round reports in docs/.
6. Remove temporary objects, probes and patches, restore settings and close the game. Continue under controller rules; two consecutive rounds without a valid candidate can finish normally.

## Failure and recovery

Try at most three reasonable approaches per candidate. Before restoration, confirm the executing agent has exited; restore the current round while keeping accepted rounds. Do not overwrite newer user changes with an old snapshot or delete locks/restore while an agent is still writing.

Persistent infrastructure failure preserves accepted work and reports the specific blocker. Do not weaken tests, bypass mechanics or repeat already accepted optimizations.

## Records and maintenance boundaries

| Material | Location |
| --- | --- |
| Controller and round constraints | tools/auto-optimize/controller.py, round.md, round.schema.json |
| Live status and history | archive/auto-optimize/status.json, history.json |
| Existing controller snapshots/evidence | Existing archive/auto-optimize/ runtime tree; not moved in this cleanup |
| Human-readable historical reports | materials/optimization/, indexed by [MATERIALS.en.md](MATERIALS.en.md) |
| Accepted historical size nodes | [Historical summary (Chinese)](../materials/optimization/自动精简历史.md); never count these savings again |

The task does not commit/push Git or modify other plugins. This guide documents operations and limits; the cleanup does not rewrite controller code or protected sampling tools.
