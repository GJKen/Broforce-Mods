# Aquabro 文档与材料索引

[English](MATERIALS.en.md)

[角色玩法](../README.md) · [安装说明](../Release/README.md) · [问题索引](../issues/README.md)

## 长期维护入口

| 内容 | 指南 |
| --- | --- |
| 机制、依赖、构建与部署 | [开发指南](development.md) |
| 联机适配与所有权 | [联机指南](networking.md) |
| 验证方法、敌人类别与未验边界 | [验证指南](validation.md) |
| 自动精简操作与恢复 | [自动任务指南](auto-optimize.md) |
| 美术输入、图集和导出 | [素材索引](../aseprite-source/Readme.md) |
| 离线回归与现场探针 | [测试说明](../tests/Readme.md) |

`docs/` 只保留以上长期指南与本索引的中英文版；问题正文在 `issues/`。不为每轮任务增加长期指南。

## 材料分类与保留范围

| 目录 | 内容与使用边界 |
| --- | --- |
| `materials/validation/` | 历史部署快照、修复验证汇总与实机／联机边界；“当前”仅指原记录时间 |
| `materials/optimization/` | 已有精简报告、验收历史和代码精简记录；后续成功摘要沿用此处 |
| `materials/maintenance/` | 代码机制补文档等维护历史 |
| `materials/guides/` | 已被现行指南替代的旧指南、机制／自动任务／测试说明原文 |
| `materials/issues/` | 本轮精简前的 49 条问题原始正文，只作历史追溯 |

历史报告和原始问题正文保留中文；英文索引和现行指南提供阅读入口。原记录中的旧失败或局限仍然有效，只有对应后续问题记录明确验收的部分才可更新结论。迁移没有重新构建、部署或实测。

所有 `materials/` 通过仓库本地 `.git/info/exclude` 的目录规则忽略；原来已跟踪的历史文件迁移后继续跟踪。新增的原文副本仅本地保留，不强制加入版本控制。控制器的 `archive/auto-optimize/` 保存运行状态、快照和证据，属于既有运行目录，本轮没有迁移。

## 历史路径映射

下表路径相对 Aquabro 项目根。旧路径用于定位历史，不再作为新报告的写入位置。

| 旧路径 | 现路径 |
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

`issues/YYYY-MM-DD-问题描述.md` 的 49 条问题统一改为同目录 `ISSUES-YYYY-MM-DD-问题描述.md`；逐条入口见[问题索引](../issues/README.md)。对应原文副本为 `materials/issues/YYYY-MM-DD-问题描述.md`。上表中两条维护历史单独迁移，不适用问题前缀规则。

原 `docs/UtilityMod验证指南.md` 和 `docs/酸液敌人核对.md` 的维护内容合并至 [validation.md](validation.md)；原文留在上表材料路径。现行 [development.md](development.md)、[auto-optimize.md](auto-optimize.md)、[tests/Readme.md](../tests/Readme.md) 的整理前副本分别为 `materials/guides/机制实现细节.md`、`materials/guides/自动精简使用说明.md`、`materials/guides/tests-Readme.md`。

## 后续维护

先更新现有指南或原问题记录。历史验证／部署汇总放 `materials/` 既有专题；自动精简成功报告放 `materials/optimization/`，控制器原始证据仍按其既有运行目录保存。发行目录只保留当前包与当前中英文说明，不用作历史档案。纯文档整理只检查编码、命名、链接与 Git 范围，不构建或启动游戏。
