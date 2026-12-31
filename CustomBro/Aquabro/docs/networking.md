# Aquabro 联机适配指南

[English](networking.en.md)

[角色玩法](../README.md) · [机制与开发](development.md) · [验证指南](validation.md) · [问题索引](../issues/README.md)

本页说明Aquabro如何使用共享RocketLib／BroMaker网络接口。实现包含AI生成代码；既有离线与双端结果只覆盖记录场景，不能据此宣称所有联机情况通过。[验证指南](validation.md)区分历史构建证据与当前待办。

## 依赖

双方必须使用相互匹配的框架、Aquabro DLL和资源。相关接口来自[RocketLib PR #1](https://github.com/Gorzontrok/RocketLib/pull/1)与[BroMaker PR #29](https://github.com/Gorzontrok/Bro-Maker/pull/29)，既有公开包不一定包含这些修改；仓库子模块记录对应框架源码版本。

长矛60Hz专项状态与平滑路径由CustomMapMultiplayer提供，不再依赖BroforceBugFix。最终两端互换攻击方的连续性体验尚待验收，见[飞行断续记录](../issues/ISSUES-2026-11-15-三叉戟飞行联机断续.md)。

## 代码入口

| 行为 | 实现 |
| --- | --- |
| 普通／蓄力投掷 | Aquabro.cs的FireTrident仅由角色拥有端调用原生SpawnProjectileOverNetwork，immediate执行，远端不重复生成 |
| 蓄力与投掷动作 | BroadcastTridentAnimation在蓄力、收招及取消等阶段发送可靠即时事件，远端按事件播放，不从旧插值输入重新触发 |
| 命中与水花 | ResolveWaterImpact复用已登记长矛的原生MakeEffects RPC，校验NID和发送者owner，实例标记防重复 |
| 寿命 | RunTridentLife、LimitTridentStep、RestoreTridentStep限制到期运动，保留远端对象等拥有端结果；蓄力三子步共用本帧时间预算 |
| 技能选择与施放 | AquabroSkills.cs广播角色专属选择／施放事件，各端显示对应效果与玩家HUD |
| 鲨鱼 | 拥有端最高30Hz发送immediate位置、朝向、施法编号及年龄；远端平滑且最多100ms预测，不重放输入／判地形。手动／超时跃起共用可靠准确位置事件，支持早于视觉到达的跃起；旧状态及其它施法不能覆盖 |
| 漩涡 | 可靠immediate施法与初始路线，后续同步权威位置、时间和剩余路线；远端不重新探墙。每个敌人的拥有端施加持续吸力／重装控制，周期／收尾伤害由施法者拥有端发起 |
| 伤害 | 按对应拥有端进入原生伤害接口；这是实现分工，不能单凭分工推断每种目标都已实机验证 |

其它角色可复用公共框架接口，但必须自行定义随机结果、实例生成、事件、技能状态及伤害规则。Aquabro专属RPC不构成通用框架协议。

## 验证与边界

### 已有证据

2026-11-21三轮精简有既有离线、新旧进程对照与真实双端定向记录，详见[历史第三轮报告](../materials/optimization/精简批量补充验证-2026-11-21.md)。这是当时匹配模块的结果，不能证明当前进程仍加载该版本。

| 范围 | 已确认内容 |
| --- | --- |
| 普通／蓄力 | 双方投掷的速度、投射物与实际水花数量、拥有端单次生成及蓄力结算 |
| 四技能 | 双方定向施法覆盖表现、伤害／吸力权限、七柱共享预算、鲨鱼操控及跃起、次数、HUD与清理 |
| 鲨鱼潜行 | 11月17日两端下坠曲线受控探针及暂停通过，用户确认联机体验；见[记录](../issues/ISSUES-2026-11-17-鲨鱼潜行远端移动顿挫.md) |
| 漩涡 | 所有权／路线离线与实际双端传输、用户确认分别记录于[对应问题](../issues/ISSUES-2026-11-16-漩涡敌人状态联机分歧.md)；11月21日另有双方施法 |

### 回归入口

测试用受控依赖执行生产代码，离线网络桩只证明用例；真实传输以相应实机记录为准。

- [Test-Charge.ps1](../tests/Test-Charge.ps1)：蓄力、打断、即时动作／生成事件、旧远端输入不重触发、拥有端单次投掷和近战时序。
- [Test-TridentLifetime.ps1](../tests/Test-TridentLifetime.ps1)：子步预算、到期、撞墙及等待拥有端水花。
- [Test-WaterBlastZones.ps1](../tests/Test-WaterBlastZones.ps1)：接触、边界、owner／NID及重复水花抑制。
- [Test-Spring.ps1](../tests/Test-Spring.ps1)：四技能综合；编译后入口支持--maelstrom-network和--shark-network定向检查。

环境、其它入口及探针限制见[测试说明](../tests/Readme.md)。

### 待验范围

精确攻击动画延迟、晚加入时的蓄力恢复、长矛最终飞行连续性仍待专项验收。全地图、完整Boss战、三端及极端延迟／丢包矩阵未全面覆盖。[攻击动画记录](../issues/ISSUES-2026-11-13-普攻与蓄力攻击动画联机延迟.md)保留初轮仅本机部署与后续双端投掷验证的区别。
