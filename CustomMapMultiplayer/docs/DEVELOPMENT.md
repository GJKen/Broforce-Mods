# Custom Map Multiplayer：开发文档索引

安装、设置和日常使用见[根目录 README](../README.md)。本文只作为开发文档入口和项目级约定；功能实现、测试方法、诊断日志和构建细节按专题拆分。单轮测试、旧构建和失败方案统一保留在 [issues 索引](../issues/README.md)。

## AI 阅读约束
按任务需求读取不同的文档入口处理任务

## 阅读入口

| 需要了解的内容 | 文档 |
| --- | --- |
| 项目基线、整体架构、源码职责和设计边界 | [架构与代码职责](ARCHITECTURE.md) |
| RocketLib 自定义菜单按钮、菜单注入、本地化和动作一致性 | [自定义菜单按钮开发手册](CUSTOM-MENU-BUTTONS.md) |
| Workshop 地图、晚加入/重入、角色恢复、道具和实体同步 | [Workshop 与游戏状态](WORKSHOP.md) |
| FRP Direct、Steam/FRP 在线名单和返回大厅流程 | [网络与房间](NETWORKING.md) |
| 自动 AFK、主动 AFK 和相关生命周期 | [AFK 行为](AFK.md) |
| 联机聊天输入、IME、viewport、视觉行移动和历史消息显示 | [聊天输入](CHAT.md) |
| 测试基线、证据要求、MCP 观测、专项验收和当前限制 | [测试与验收](TESTING.md) |
| 日志目录、分类、预设、性能和日志约束 | [诊断日志](DIAGNOSTICS.md) |
| 构建、部署、安装包和逆向参考 | [构建与部署](BUILD.md) |

## 当前基线

- 项目面向 Steam 版 Broforce，是 Unity Mod Manager + Harmony Mod，目标框架为 .NET Framework 3.5。
- 默认网络路径是官方 Steam Lobby/P2P；`FRP Direct` 默认关闭，启用后接管房间、PID 和游戏 RPC，Steam 仍负责 Workshop 内容下载。
- Workshop 双端进入、过场晚加入、FRP 公网 UDP 双端游玩、在线玩家名、正常退出后重入、Workshop 道具防重复、酸液池回归和投掷酸液命中死亡已有当前地图证据；官方 Steam 大厅、更多地图和更广泛的长期场景仍需单独覆盖。
- UMM 设置页的左侧导航、`Multiplayer Options`、`FRP Direct`、语言和 `Diagnostic Logs` 页面已实现；“立即进入 AFK”已完成当前 Steam Workshop 地图的双端回归，覆盖死亡返回保持死亡及原头像、统一中英文提示、正常救援、重开出生和快速连续返回。行为与证据边界见 [AFK 行为](AFK.md) 和[测试与验收](TESTING.md)。
- 联机聊天的 IME、500 UTF-16 字符上限、长消息 viewport、视觉行上下移动、字数显示和历史消息边界修复已实现；完整输入矩阵与部分聊天历史/重开场景仍需验收，具体以[聊天输入](CHAT.md)为准。
- 当前版本、用户验收和用户侧限制见 [README 当前状态](../README.md#当前状态)。实际运行构建以双端日志中的 `BUILD_INFO buildHash` 核对，DLL 版本及 SHA-256 从待核对产物读取，不在指南中重复维护分发哈希。

## 按问题查找

- Workshop 地图没有加载、加入方使用了错误地图或关闭注入后仍残留状态：先看 [Workshop 与游戏状态](WORKSHOP.md)。
- 加入方没有角色、控制器错位、退出后重入失败：看 [Workshop 与游戏状态](WORKSHOP.md) 的晚加入、重入和角色恢复章节，再结合 [测试与验收](TESTING.md)。
- FRP 握手、容量、PID、心跳或在线名单问题：看 [网络与房间](NETWORKING.md)。
- AFK、掉线、自动重入或“立即进入 AFK”问题：看 [AFK 行为](AFK.md)，日志字段见 [诊断日志](DIAGNOSTICS.md)。
- 中文输入、数字/符号输入、长消息显示、视觉行导航、字数显示或聊天历史问题：先看 [聊天输入](CHAT.md)，再看对应的 [问题记录索引](../issues/README.md)。
- 需要复现或判断“已修复/未修复”：看 [测试与验收](TESTING.md)，不要只依据单端画面或单端日志下结论。
- 需要收集日志：看 [诊断日志](DIAGNOSTICS.md)；需要重新生成 DLL：看 [构建与部署](BUILD.md)。
- 联机高频所有权查询导致低帧：看 [Steam 房主身份重复查询](../issues/ISSUES-2026-11-11-Steam房主身份重复查询.md)。缓存修复已由用户实测确认稳定高帧，迁入本项目；旧敌人裁剪实验不迁入。
- 骨虫姿态、血肉地形再生/击碎、首领火雨或红色激光与地面爆点分歧：先看[对应问题记录](../issues/ISSUES-2026-12-06-地狱骨虫血肉块与首领火雨分歧.md)，机制见 [Workshop 与游戏状态](WORKSHOP.md)，双端验收方法见 [测试与验收](TESTING.md)。

## 公开文档约定

- 方法级追踪不记录房间密码、Steam ID、主机名或 Workshop 作者身份。
- 修复游戏行为或联机同步问题前，查阅 `Broforce_src/Broforce-Source` 中相关类型和调用链的原版源码，并结合现有 Mod、日志及必要的只读现场定位原因；自定义角色还要核对角色代码。
- 问题记录写明关键源码和定位依据。编译或离线检查不算游戏内验收；游戏内验证由用户执行，除非用户另行明确授权。
- 构建方式、联机行为、安装方式、日志格式或兼容性变化时，同步更新对应专题文档，并在 README 仍受影响时更新 README。
- README 维护当前版本与用户状态；专题文档描述机制、证据和限制，实际构建身份按运行日志和产物核对，不复制易过期的分发哈希。
- 提交或同步前检查上级仓库的 `git status` 和 `git diff`，不要加入 `LocalBroforcePath.props`、日志、缓存或无关文件。
- `LocalBroforcePath.props` 包含机器专用路径，不应提交。
- 未经明确要求，不运行上级仓库的自动提交、推送或更新脚本。
