# Custom Map Multiplayer：诊断日志

[返回开发文档索引](DEVELOPMENT.md) · [测试与验收](TESTING.md)

## 日志获取

进入 UMM 的 CustomMapMultiplayer 设置，在“诊断日志”（英文为 `Diagnostic Logs`）页面点击“打开诊断日志目录”。每个参与端从自己的本地目录导出同一次复现的日志；公开文档不记录用户目录、内网地址、共享路径或用户名。诊断日志不位于 DLL 安装包内部。

## 会话文件

插件加载时创建启动日志；`SteamLayer` 或 `FrpDirectLayer` 的 `CreateMatch`/`JoinLobby` 创建新会话。每个会话生成前缀相同的一对文件：普通事件日志 `diagnostics-*.log` 和追踪日志 `diagnostics-*.trace.log`，文件名包含角色或诊断标签、会话标识和时间信息。

按发生时间及房主/加入方身份选择本次房间文件，检查时间最新的普通日志和 trace，即使其中一份为 0 字节也保留该事实。双方可在建房/加入前设置相同的诊断会话 ID，方便对齐；启动文件不能替代后续房间会话日志。提交证据时只保留必要的事件片段，移除用户名、地址、端口、绝对路径和无关环境信息。

普通日志约每 750ms 刷新，警告、错误和会话结束时立即刷新。诊断日志预设包括基础、加入/重新加入、AFK/失败、Workshop 和完整；九类设置只过滤诊断输出，不关闭补丁或改变游戏行为。无论类别如何选择，`BUILD_INFO`、`SESSION_BEGIN`、`SESSION_END`、`DIAGNOSTIC_CATEGORIES`、Warning、Error 和 Unity 异常始终保留。

`LEVEL_OUTCOME`、AFK 和 Dropout 事件同时写入普通日志和 trace；`WORKSHOP_GAME_MODE_COMPARE`、`OPTIONAL_BRO_MOD` 写普通日志。`OPTIONAL_BRO_MOD` 在启用诊断和每个会话开始时各采集一次，分析网络问题时使用会话中的第二次快照。

## 诊断性能

诊断页的性能观测开关默认关闭。开启后，`PerformanceTelemetry.cs` 约每两秒向普通日志写入一次 `PERF_SUMMARY`，包含帧时间平均值/分位值及已接入的 Mod 热路径调用次数、处理量、命中/未命中和耗时摘要。当前统计覆盖酸液、实体提交/待处理/清理、追踪构造/去重和诊断写入等指标，不代表完整游戏 Profiler；不能据此直接断定所有低帧都由 Mod 引起。此输出独立于普通分类筛选，不改变联机行为。

Harmony Trace 关闭时会在构造追踪消息前直接短路，跳过参数格式化和反射读取；开启时复用方法参数、方法描述、字段和属性的缓存。连接层的 `Connect` 类型、`Layer`/`IsHost`/`IsOffline` 属性以及 `ConnectionLayer.Room` 访问也使用缓存，减少高频状态检查的反射开销。上述缓存只影响诊断路径，不改变功能性 Hook、RPC 或授权行为。

标准构建把源码、引用、编译器目标和配置组成清单，计算 SHA-256 `buildHash` 并嵌入 DLL；未通过标准脚本的构建记录 `UNBUILT`。

## 日志约束

- 不直接追踪 `Update`、`RunHeroRespawnLogic` 等每帧方法；改用低频下游事件。
- 重复事件按方法、参数和状态限频；恢复记录时报告抑制数量。
- 高频实体终态和酸液观察事件仍写入普通诊断日志，但不再同步调用 Unity `Debug.Log`，避免密集战斗事件把诊断输出开销叠加到游戏帧中；Warning、Error 和 trace 行为保持不变。
- 新增追踪后先检查本机增长速度；持续每秒多行时先修复限频。
- 写入前清洗未配对 UTF-16 代理项。
- 不自动限制大小或删除旧日志；测试后按会话自行清理。

## 关联文档

- 功能日志字段见 [AFK 行为](AFK.md) 和 [Workshop 与游戏状态](WORKSHOP.md)。
- 测试取证流程见 [测试与验收](TESTING.md)。
