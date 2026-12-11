# 问题记录与验证材料

`docs/` 只保留 AFK、ARCHITECTURE、BUILD、CHAT、CUSTOM-MENU-BUTTONS、DEVELOPMENT、DIAGNOSTICS、MATERIALS、NETWORKING、TESTING、WORKSHOP 这 11 份 Markdown 指南，不放任务目录。

`issues/` 平铺保存 `ISSUES-YYYY-MM-DD-问题.md` 与中英文索引，不建立子目录；完成状态在索引中标注。问题正文只保留现象、原因、修复及必要验收边界，不依赖仅本地附件。截图、原始结果、旧正文、交接、进度、缓存和跨问题汇总放在与 `docs/` 同级的 `materials/`；历史版本说明归入对应材料专题，`Release/` 只保留当前发布材料。

本项目的 `materials/` 一律仅本地保留，不作为公开仓库或安装包的内容。按用户要求，原先已跟踪的 12 份历史材料取消 Git 跟踪，本地文件及内容保留；其它项目的材料范围不受影响。所有层级的材料继续由本仓库 `.git/info/exclude` 中的 `materials/` 目录规则忽略，不逐文件维护排除路径，也不改共享 `.gitignore`。

## 公开结论与本地材料对应

公开指南和问题正文保留必要的修复、验证及未验边界，不依赖本地附件。下表左侧是本地历史定位信息，不是公开下载链接；原始交接、逐批结果、截图和 JSON 不再作为公开阅读入口。

| 本地历史材料 | 公开结论入口 |
| --- | --- |
| `materials/world-sync-coverage/recheck.md` | [世界同步修复与验证范围](TESTING.md#世界同步复核与验证范围)，各类细节链接至对应 issue |
| `materials/world-sync-coverage/RELEASE-0.5.6.md` | [特殊敌人修复及历史精简与回归](../issues/ISSUES-2026-11-22-特殊敌人与榴弹效果同步.md#历史精简与回归) |
| `materials/evidence/2026-11-09-online-join-prompt/` | [联机加入提示](WORKSHOP.md#联机加入提示)及对应问题记录 |
| `materials/evidence/2026-11-09-workshop-swap/` | [重复加入保护](WORKSHOP.md#晚加入与重入)及对应问题记录 |
| `materials/evidence/2026-11-09-official-join/` | [关闭地图注入后的状态清理](WORKSHOP.md#workshop-地图注入)及对应问题记录 |
| `materials/handoff.md`、`materials/issue-archive-index/` | 仅保留历史过程；当前状态以 [README](../README.md)、[开发索引](DEVELOPMENT.md)和[问题索引](../issues/README.md)为准 |

以下迁移表继续保留旧路径到本地现路径的映射，不表示这些材料仍由 Git 跟踪或在远端提供。

## 2026-12-02：恢复 docs 的 11 份指南

以下路径相对本项目；目录映射保留其内部层级和文件名：

| 原路径 | 当前路径 |
| --- | --- |
| `docs/evidence/` | `materials/evidence/` |
| `docs/muzzle-rollback-check/` | `materials/muzzle-rollback-check/` |
| `docs/world-sync-coverage/` | `materials/world-sync-coverage/` |
| `docs/遥控炸弹车位置争写修正/` | `materials/遥控炸弹车位置争写修正/` |
| `docs/遥控炸弹车低延迟修正/` | `materials/遥控炸弹车低延迟修正/` |
| `docs/遥控炸弹车端点等待修正/` | `materials/遥控炸弹车端点等待修正/` |
| `docs/handoff.md` | `materials/handoff.md` |
| `docs/rollback-backup-review-2026-11-29.md` | `materials/rollback-backup-review-2026-11-29.md` |
| `docs/RELEASE-0.5.6.md`、临时迁入的 `Release/RELEASE-0.5.6.md` | `materials/world-sync-coverage/RELEASE-0.5.6.md` |

原有 21 份本地材料及清单的现行路径见本机 `materials/muzzle-rollback-check/README.md`。旧 handoff 中的路径保留其历史含义，查找现行材料时按本表及下表映射。下文历史映射中的 `docs/evidence/` 也继续映射到 `materials/evidence/`。

## 2026-12-02：issues 平铺与正文精简

| 原路径 | 当前路径 |
| --- | --- |
| `issues/archive/ISSUES-*.md` | `issues/ISSUES-*.md`，文件名保持，以下特例除外 |
| `issues/archive/ISSUES-2026-08-19 联机问题记录与修复.md` | `issues/ISSUES-2026-08-19-联机问题记录与修复.md` |
| `issues/archive/README.md`、`README.en.md` | `materials/issue-archive-index/` 下同名文件 |
| `issues/archive/muzzle-rollback-check/` | `materials/muzzle-rollback-check/history/` |
| `issues/hero-action-sync-2026-11-23/` | `materials/hero-action-sync-2026-11-23/`，仅存历史缓存 |
| `issues/弹体生成消息帧末刷新实测-2026-11-30.md` | `issues/ISSUES-2026-11-30-弹体生成消息帧末刷新.md` |

本批 15 份 issue 脱敏并精简为问题、修改及必要验证边界；不改源码、发布包或历史验收结果。整理前原文和提交归属方案仅本地保留在 `materials/issue-cleanup/`，由 `.git/info/exclude` 排除。公开问题文档不再包含本机身份、房间标识、构建指纹或逐轮操作流水。

## 历史迁移记录

2026-11-09 整理的路径映射（相对本项目）：

| 原路径 | 当前路径 |
| --- | --- |
| `issues/diagnostics/2026-11-09-online-join-prompt/` | `docs/evidence/2026-11-09-online-join-prompt/` |
| `issues/diagnostics/2026-11-09-workshop-swap/` | `docs/evidence/2026-11-09-workshop-swap/` |
| `issues/diagnostics/2026-11-09-official-join/client-lobby.png` | `docs/evidence/2026-11-09-official-join/client-lobby.png` |
| `issues/diagnostics/2026-11-09-official-join/README.md` | `issues/ISSUES-2026-11-09-禁用多人联机Mod后无法加入官方地图.md` |

原先已跟踪的七份附件保持原内容迁移；其余材料的提交范围不因迁移改变。旧 `issues/diagnostics/` 已搬空并移除。

问题入口见 [问题索引](../issues/README.md)。

2026-11-11 联机性能记录从 BroforceBugFix 迁入（路径相对仓库根）：

| 原路径 | 当前路径 |
| --- | --- |
| `BroforceBugFix/issues/ISSUES-2026-11-11-Steam房主身份重复查询.md` | `CustomMapMultiplayer/issues/ISSUES-2026-11-11-Steam房主身份重复查询.md` |
| `BroforceBugFix/issues/ISSUES-2026-11-11-联机房主敌人逐帧更新负载.md` | `CustomMapMultiplayer/issues/ISSUES-2026-11-11-联机房主敌人逐帧更新负载.md` |

原始定位和失败方案保留；当前实现仅整合同帧 Steam 身份查询缓存，用户已确认稳定高帧。
