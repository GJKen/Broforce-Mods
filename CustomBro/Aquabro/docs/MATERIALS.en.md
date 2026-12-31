# Aquabro documentation and materials index

[简体中文](MATERIALS.en.md)

[Gameplay](../README.en.md) · [Installation](../Release/README.en.md) · [Issue index](../issues/README.en.md)

## Maintained guides

| Subject | Guide |
| --- | --- |
| Mechanics, dependencies, building and deployment | [Development](development.en.md) |
| Multiplayer integration and ownership | [Networking](networking.en.md) |
| Methods, enemy categories and untested boundaries | [Validation](validation.en.md) |
| Automatic size reduction and recovery | [Automation](auto-optimize.en.md) |
| Artwork inputs, atlases and export | [Artwork index](../aseprite-source/Readme.en.md) |
| Offline regression and live probes | [Tests](../tests/Readme.en.md) |

`docs/` contains only these maintained guide pairs and this index. Issue bodies belong in `issues/`. Do not add a permanent guide for every task.

## Material categories and retention

| Directory | Contents and limits |
| --- | --- |
| `materials/validation/` | Historical deployment snapshots, fix/validation summaries and runtime/network limits; “current” means current at the original report date |
| `materials/optimization/` | Existing size-reduction reports, acceptance history and code-trimming records; future successful summaries belong here |
| `materials/maintenance/` | Documentation and mechanism-maintenance history |
| `materials/guides/` | Superseded guides and original development/automation/test documentation |
| `materials/issues/` | Original bodies of the 49 condensed issue records, for historical reference only |

Historical reports and original issue bodies remain Chinese; English indexes and maintained guides provide navigation. Old failures and limits still apply unless a corresponding later issue explicitly records acceptance. Migration did not rebuild, deploy or retest the game.

The repository-local `.git/info/exclude` directory rule ignores all `materials/` directories. Previously tracked histories stay tracked after moving. Newly copied originals remain local and are not force-added. The controller's existing `archive/auto-optimize/` state/snapshot/evidence directory was not moved.

## Historical path mapping

Paths below are relative to the Aquabro root. Old paths locate history; they are no longer destinations for new reports.

| Old path | Current path |
| --- | --- |
| `docs/validation/2026-10-23-蒙版精简部署快照.md` | [materials/validation/2026-10-23-蒙版精简部署快照.md](../materials/validation/2026-10-23-蒙版精简部署快照.md) |
| `docs/validation/README.md` | [materials/validation/README.md](../materials/validation/README.md) |
| `docs/validation/关键修复的已有验证.md` | [materials/validation/关键修复的已有验证.md](../materials/validation/关键修复的已有验证.md) |
| `docs/validation/实机与联机边界.md` | [materials/validation/实机与联机边界.md](../materials/validation/实机与联机边界.md) |
| `docs/validation/当前代码与磁盘部署.md` | [materials/validation/当前代码与磁盘部署.md](../materials/validation/当前代码与磁盘部署.md) |
| `docs/validation/旧版代码与磁盘部署快照.md` | [materials/validation/旧版代码与磁盘部署快照.md](../materials/validation/旧版代码与磁盘部署快照.md) |
| `docs/validation/验证入口与已有结果.md` | [materials/validation/验证入口与已有结果.md](../materials/validation/验证入口与已有结果.md) |
| `docs/代码精简与实机对照-2026-10-23.md` | [materials/optimization/代码精简与实机对照-2026-10-23.md](../materials/optimization/代码精简与实机对照-2026-10-23.md) |
| `docs/精简批量补充验证-2026-11-21.md` | [materials/optimization/精简批量补充验证-2026-11-21.md](../materials/optimization/精简批量补充验证-2026-11-21.md) |
| `docs/精简补充验证-2026-11-21.md` | [materials/optimization/精简补充验证-2026-11-21.md](../materials/optimization/精简补充验证-2026-11-21.md) |
| `docs/精简验证-2026-11-21.md` | [materials/optimization/精简验证-2026-11-21.md](../materials/optimization/精简验证-2026-11-21.md) |
| `docs/自动精简-20261023-100531-0001.md` | [materials/optimization/自动精简-20261023-100531-0001.md](../materials/optimization/自动精简-20261023-100531-0001.md) |
| `docs/自动精简-20261023-152127-0005.md` | [materials/optimization/自动精简-20261023-152127-0005.md](../materials/optimization/自动精简-20261023-152127-0005.md) |
| `docs/自动精简历史.md` | [materials/optimization/自动精简历史.md](../materials/optimization/自动精简历史.md) |
| `docs/修复与验证历史.md` | [materials/validation/修复与验证历史.md](../materials/validation/修复与验证历史.md) |
| `当前角色实际应用状态.md` | [materials/validation/当前角色实际应用状态.md](../materials/validation/当前角色实际应用状态.md) |
| `issues/2026-10-19-代码精简记录.md` | [materials/optimization/2026-10-19-代码精简记录.md](../materials/optimization/2026-10-19-代码精简记录.md) |
| `issues/2026-10-20-当前代码机制补文档.md` | [materials/maintenance/2026-10-20-当前代码机制补文档.md](../materials/maintenance/2026-10-20-当前代码机制补文档.md) |
| `docs/UtilityMod验证指南.md` | [materials/guides/UtilityMod验证指南.md](../materials/guides/UtilityMod验证指南.md) |
| `docs/酸液敌人核对.md` | [materials/guides/酸液敌人核对.md](../materials/guides/酸液敌人核对.md) |
| `docs/自动精简使用说明.md` | [docs/auto-optimize.md](auto-optimize.md) |
| `docs/机制实现细节.md` | [docs/development.md](development.md) |

The 49 `issues/YYYY-MM-DD-description.md` records are now `ISSUES-YYYY-MM-DD-description.md` in the same directory; see every entry in the [issue index](../issues/README.en.md). Original bodies are copied to `materials/issues/YYYY-MM-DD-description.md`. The two maintenance histories in the table moved separately and do not use the issue prefix.

Maintained content from `docs/UtilityMod验证指南.md` and `docs/酸液敌人核对.md` is consolidated in [validation.en.md](validation.en.md); originals remain at the material paths above. Pre-cleanup copies of [development.en.md](development.en.md), [auto-optimize.en.md](auto-optimize.en.md) and [tests/Readme.en.md](../tests/Readme.en.md) are the Chinese originals at `materials/guides/机制实现细节.md`, `materials/guides/自动精简使用说明.md` and `materials/guides/tests-Readme.md`.

## Future maintenance

Update an existing guide or the original issue first. Put historical validation/deployment summaries under an existing `materials/` topic and successful automation reports in `materials/optimization/`; controller raw evidence stays in its existing runtime directory. Releases hold only current packages and bilingual instructions, not historical archives. For documentation-only cleanup, check encoding, names, links and Git scope without building or launching the game.
