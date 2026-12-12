# 文档索引

当前版本为 **0.23.2**；此前功能矩阵使用CMM0.5.6/世界协议25，目标生命周期修复另在CMM0.5.12组合中验证，具体范围见验证说明。

| 文档 | 用途 |
| --- | --- |
| [安装与使用](../README.md) | 安装包下载、设置、游戏内变化及构建入口 |
| [开发与同步机制](DEVELOPMENT.md) | 源码分工、拥有权、动作与观察同步、生命周期边界 |
| [实现范围与验证说明](VALIDATION.md) | 59/66菜单范围、已接受样本、精简收益与未验边界 |
| [受控回归脚本](../tests/README.md) | 定向脚本的前提、用途与恢复要求 |

日常维护以这些当前说明和源码为准。历史批次中的“当前版本”“剩余任务”和接管命令只描述当时状态，不作为新的执行指令。

原始交接、结果、复核、运行数据及旧长文封存于本地 `archive/history-0.19.4.zip`，批次索引和逐文件旧路径映射也保存在该目录。原始字节已逐项核对后才移除散落副本；历史材料仅本地保留，公开说明不依赖它们。

## 本地材料与路径映射

以下材料仅在本机保存，不随仓库分发；公开使用说明和正式回归脚本不依赖这些目录。表中路径均相对于 `EnemyAIEnhancement/`。历史交接与原始验收记录保留当时路径，按下表定位现有文件。

| 原路径 | 现路径 | 范围 |
| --- | --- | --- |
| `tests/optimization-work/` | [materials/code-optimization/optimization-work/](../materials/code-optimization/optimization-work/) | 64 个优化基线、测量、探针及备份文件，保留原有子目录层级 |
| `tests/<下列脚本名>` | [materials/code-optimization/local-tests/](../materials/code-optimization/local-tests/) 下的同名文件 | 39 个本地脚本；正式测试仍保留在 `tests/` |

<details>
<summary>39 个本地脚本的同名迁移清单</summary>

```text
aggressive-hell-regression.cs
boss-final-audit.cs
boss-observer.cs
boss-regression.cs
charge-burst-observer.cs
charge-burst-offline-combat.cs
charge-burst-regression.cs
command-cooperation-regression.cs
command-cooperation-session.cs
command-observer.cs
controlled-mega-map.cs
controlled-mega-window.cs
controlled-megacockter.cs
dog-regression.cs
facehugger-regression.cs
jetpack-regression.cs
local-native-fixture.cs
local-native-read.cs
mega-effects-trace.cs
melee-interception-regression.cs
native-heavy-candidate.cs
native-map-session.cs
native-object-candidates.cs
native-physical-route.cs
network-probe.cs
network-weapons.cs
ninja-regression.cs
reverse-combat.cs
runtime-regression.cs
scout-regression.cs
specialists-regression.cs
undead-regression.cs
utility-catalogue.cs
vehicle-observer.cs
vehicle-regression.cs
worm-cleanup-audit.cs
worm-observer.cs
worm-regression.cs
xenomorph-regression.cs
```

</details>

`optimization-work/` 中的基线源码、构建脚本和测量结果属于历史快照。当前构建入口为项目根目录的 `BuildAndDeploy.ps1`；历史探针的环境要求与验证边界仍以原记录为准。
