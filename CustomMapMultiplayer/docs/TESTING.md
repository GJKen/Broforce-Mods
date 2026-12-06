# Custom Map Multiplayer：测试与验收

[返回开发文档索引](DEVELOPMENT.md) · [诊断日志](DIAGNOSTICS.md) · [AFK 行为](AFK.md)

## 稳定性目标

1. 进入地图后，双方都能生成角色并移动、跳跃、攻击。
2. 正常过关、跳关或重启后，双方进入同一场景并重新满足第 1 项。
3. 双方角色全部死亡后数秒内触发失败；继续后恢复有效生命和角色。
4. 至少一方保持非 AFK 且有可用角色；场上无人时应重启并恢复，不能陷入无玩家重启循环。

双方死亡后未触发失败，或重启后未恢复生命并循环失败，均视为 Bug。

## 证据要求

先读取并保留当前双端现场，再按本次改动选择测试。部署新 DLL 时必须真实退出双端并重建联机会话，其它情况优先复用可用现场：

1. 核对双方 `BUILD_INFO buildHash`、传输层、实际场景/战役/关卡、Host、对象 Owner、SessionID 和世界 epoch；涉及 Workshop 时同时核对地图 ID 与文件版本。
2. 可用现场优先复用；确需新建时记录新会话身份，确认双方占用不同玩家槽位，需要时另测晚加入/重入。
3. 按对象 NID 或持续效果 Owner/serial 对齐状态及实际调用，区分受控参数、自然过程和最终 DLL 结果。
4. 实际读取所有参与端时间最新的普通 `.log`、`.trace.log` 和 UMM 日志，0 字节也需检查；只保留有必要的复现材料。

不得仅凭单端画面或日志断定网络根因。若只能取得部分证据，先核对 `buildHash`，并在结论中明确缺失的证据。提交日志前删除用户名、地址、端口、绝对路径和无关环境信息。

## 一键进入已设置三方图

日常快速回归不需要逐步操作菜单。目标端已经通过桌面 `Broforce.url` 启动、Unity Inspector Mod 已加载、Workshop 地图已订阅时，在对应端点一次调用外部 MCP 测试脚本：

```text
mcp__unity_inspector__execute_script(
    path="D:\\Study\\C#\\Broforce-Mods\\Broforce_src\\unity-inspector-mcp\\scripts\\csharp\\quick-online-workshop.cs",
    args={workshopId:"3715087178", playerLimit:"3"})
```

脚本读取 Mod 的 Workshop 注入配置，复用原生街机 Normal、Online、创建房间、`newJoin` 和 `JoinScreen.RequestJoin` 流程；地图由 Mod 在联机状态切换时注入，不再打开原生 Workshop 地图列表。准备界面只登记参与槽位，不能调用关卡内的 `HeroController.AddLocalPlayer`，因为此时没有 `HeroController` 实例。已有线上房主会话时只继续原生进入地图流程。调用结束后只检查一次 `game_state`，验收 `scene=Test Evan2`、`playerCount>=1`，必要时再截图。脚本属于 Unity Inspector 测试辅助，不进入 Mod DLL；只有脚本失败或需要定位中间状态时，才使用下方的逐步 MCP 观测流程。

## 本机一键加入已有三方图房间

房主已经创建 Steam 房间并进入 Workshop 地图时，先在房主端读取本次动态 Lobby ID，再在本机端执行加入脚本。Lobby ID 每次建房都会变化，不得写死在脚本或文档中：

```text
mcp__unity_inspector_remote__execute_code(
    code="SteamLayer.Instance.LobbySteamId.ToString()")

mcp__unity_inspector__execute_script(
    path="D:\\Study\\C#\\Broforce-Mods\\Broforce_src\\unity-inspector-mcp\\scripts\\csharp\\quick-join-workshop-lobby.cs",
    args={lobbyId:"房主端刚读取的 Lobby ID"})
```

脚本默认校验 Workshop `3715087178` 和场景 `Test Evan2`；只有测试其它地图或需要额外限定房主时才传 `workshopId`、`sceneName` 或 `hostName`。脚本只用于 Steam Lobby，不用于 FRP Direct。它先从 Steam 读取目标 Lobby 的 Workshop ID、场景、版本、容量和可选房主名，校验通过后调用原生 `SteamLayer.JoinLobby`；Workshop 晚加入加载和本地角色生成继续由 CustomMapMultiplayer 处理。`execute_script` 成功只表示异步 runner 已提交；通常等待约 8–12 秒后检查一次本机 `game_state`，目标为 `scene=Test Evan2`、`isInGame=true`、`playerCount>=2`，并确认一个玩家带 `[local]`。最后在房主端检查一次 `game_state`，确认双方都看到相同玩家数。

## MCP 受控观测

`Broforce_src/unity-inspector-mcp` 用于单次检查和持续复现观测。默认同时连接本次参与会话的房主与加入方；端点不可用时只报告实际错误，不扩展成端口或配置扫描。`Game process died` 需用同一端点 `ping`，必要时用 `game_state` 复核，不能单独作为退出或崩溃结论。

需要复现问题时，先执行受限基线：确认双方 `ping`、场景、地图、传输方式和会话一致；重置增量日志读取游标但不清理磁盘日志；仅记录相关玩家、NID、所有权、状态和日志位置。随后必须明确告知用户：“观测已准备好，请按本轮复现步骤操作。” McBrover 火鸡问题使用：“观测已准备好，请手动投掷并主动引爆火鸡。” 未获明确请求不得模拟输入。

持续监控以每次用户操作为一个样本，记录序号和时间点，只跟踪已知的相关对象与 NID。对主动引爆等生命周期问题，在触发前、触发后立即、约 0.5 秒、约 2 秒和预计自然超时点读取双方受限状态及新增日志；记录生成、注册、所有权、`Death()`、效果、销毁和必要的地形结果。不得宽泛枚举整个场景、所有投掷物或无关对象。

持续到取得多个正常与异常样本、根因证据足够，或用户要求停止；不使用固定倒计时，也不重复读取无变化的完整状态。证据不足时只提出一个关键缺失字段或一次受控复现要求。客户端连接消失后停止向该端发送运行时指令，待其恢复后重新确认基线和日志。

MCP 默认只读。传送、修改生命或速度、切换关卡、模拟输入、执行运行时代码和临时注入都必须获得当次明确授权，并记录目标、指令与前后状态；不得把临时运行时修改混同为正式源码修复。

## MCP 热修复记录

MCP 热修复用于缩短“定位问题 -> 验证假设”的循环，可以在不重新编译和重启游戏的情况下替换当前进程中的窄范围方法。它只存在于当前游戏进程，进程停止、关卡重载或主动卸载后即失效，不能作为发布版本或最终验收依据。

每次热修复都要单独记录以下字段：

```text
hotfixId=唯一名称或版本
time=开始/结束时间
authorization=本次明确授权来源
targets=Host、Client 或具体 MCP 端点
baseBuildHash=应用前双方 BUILD_INFO
scene/map/session=场景、Workshop ID、sessionId
patchScope=目标类型、方法、RPC 或字段；禁止写成“全场景修复”
before=应用前关键状态和日志游标
actions=实际注入、复现和回退动作
after=应用后状态、日志事件和异常
result=假设验证结果及未解决问题
handoff=正式源码文件、构建哈希和后续验收要求
```

热修复操作约束：

- 先建立双方 `ping`、场景、地图、传输方式、`sessionId` 和 `buildHash` 基线，再注入；Host 与 Client 必须分别记录补丁是否成功。
- 一个热修复只验证一个假设，限定到已知方法、NID 或对象；不宽泛枚举场景，不把自动输入结果当成人工复现。
- 记录注入前后状态和新增日志，包含正常样本、异常样本和补丁版本；连接中断时停止向该端发送指令。
- 验证通过后把实际行为迁移到正式源码，删除或卸载临时补丁，执行标准 Release 构建并重启双方游戏进行回归；热修复日志只能作为定位证据。

## 专项验收

2026-11-20 已按用户要求停止全量角色、形态与机关扩测；本节保留各历史构建的定向方法和结果，不是当前继续执行的测试计划。当前版本范围与已知限制见[版本复核摘要](../materials/world-sync-coverage/recheck.md)。

### 直接伤害转交与生命周期生成

历史定向离线入口：`powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\Test-WorldPickups.ps1`（协议 21 为 182 项、协议 24 为 245 项）与 `powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\Test-WorldReplayGeneration.ps1`（历史 9 项，真实 Harmony/IL）。0.5.17 激光修复期间，旧拾取夹具因缺少已有 Hell/Flesh 声明而编译失败，不能把历史计数作为当前通过结果；该版实际通过的是 `Test-WorldProjectileCodec.ps1` 的 14 项状态编解码及嵌套 RPC 检查。ReplayGeneration 覆盖状态回放、原生副本确认、工厂返回值使用情况和原有道具释放，历史结果仍归属原构建。

双端验收须分别记录攻击端与目标 Owner 的原调用执行次数、参数和实际变化；生成分支须记录创建端、Owner、NID 及数量。重复发送确认后不能新增奖励或单位；已有道具应继续释放。当前样本及未覆盖范围见[直接伤害与生命周期生成记录](../issues/ISSUES-2026-11-17-直接伤害转交与生命周期重复生成.md)。

### 派生手雷与命中音画（G3/G4）

双向使用原生工厂、Death 和伤害入口，核对 Cluster 子雷数量、共享 NID/Owner、Launch 参数和单次结束；以普通网络雷和 Molotov 对照，确认不重复生成、每个火雷都有一次结束效果。SachelPack/Turkey 核对专属效果层次、随机位置/延迟；喷血与声音核对实际参数和次数；Aquabro 接管的命中不得再收到通用效果包。该轮 151 项定向检查和 9 项 Harmony/IL 检查通过，具体双端样本见[派生手雷与命中音画记录](../issues/ISSUES-2026-11-17-派生手雷与命中音画同步.md)。

载体必须同时核对视觉及目标 Owner 的伤害/状态原调用，副本不执行玩法。本轮火焰波初始伤害为各一次 25 点（100→75），地面催泪在两种方向使目标 Owner choking/stun 生效；不把 Fire 0 原生分支计为扣血，也不把靶副本尚未同步的 choking/stun 字段算作动画一致。声音仅验证播放调用，普通 Rocket 随机音频仍可能不同；连续伤害开关、完整燃烧推进、G7 晚加入及异常网络未覆盖。手工配对 NID 的靶不算自动生成验收。

### 场景物件受损阶段与后注册清理（G5/G6）

使用真实受损阶段 prefab，交换目标 Owner；非致死命中后同时比较 sprite/material、isDamaged、三组碰撞物体、存活状态和效果次数。重复增量/baseline 不得重复受损特效，继续致死不能恢复错误阶段。拥有端先受损、接收端后创建副本，再用生产 baseline 恢复，核对历史瞬时表现为 0。当前 Hatch/Bush 的具体样本见[受损阶段与后注册清理记录](../issues/ISSUES-2026-11-17-场景物件受损阶段与后注册清理.md)；手工配对靶不算自动生成验收。

G6 双向持有真实 AlienBrute InstantiateRPC，先接收 Removed，再释放原消息，确认原生初始化成功后 Registry Components/Keys/Sync、Map Unit 和存活对象均为 0；重复 Removed 不重建，正常生成/销毁仍通过。受控较高 life active 能保留重新注册对象，旧 epoch Removed 不影响有效对象。本轮 163+9 项离线检查通过；合成 life 控制不等于自然复活，旧 epoch 拒绝不等于真实切图/Host migration 完整验收，其它类型及 OnlyDestroyScriptOnSync 未逐项实测。

### 中途加入持续状态与载体（G7）

以真实 Steam join/rejoin 核对 NID、异常剩余计时、冻结/酸液材质、活动网格、Owner/serial 与 Laser 启动/life；重复生产基线不增加实例、不重置持续时间。连续载体必须统计目标 Owner 实际执行的 tick/伤害，副本应为 0；Fire 0 和无扣血免疫调用不能当作伤害。自然结束后双方为空，重复基线不得复活。

本轮 182+9 项检查通过，实际加入/重入覆盖 Stun/Blind、Freeze、Shock/Plasma、Acid、Burn、气云、连续火焰波及激光；非房主向房主的表现丢失恢复、寄生源缺失/重新登记另列为受控对照，不冒充第三端真实加入。样本、构建和完整粒子/多端等限制见[持续状态与载体记录](../issues/ISSUES-2026-11-17-中途加入持续状态与载体恢复.md)。原版短持续效果通过延长配置跨越加载，不能据此宣称全部自然技能时序通过。

### 地狱对象与首领激光

骨虫按同身份核对路径进度及全部身体姿态；血肉块覆盖首次破坏、自然再生、生长中再破坏、预测隐藏后恢复及专属碎块效果。效果验收读取实际生成调用和粒子状态，再生验收核对阶段、方向、边缘、Renderer 和碰撞器，不能互相替代。火雨核对所属首领及对应火球，暂停/恢复和卡顿样本分别记录。

激光专项须使用最终 DLL 新产生的原生激光，并按 Owner/serial 对齐双端：

1. 覆盖蓄力、发射、消散及发射中持久暂停/恢复；核对 ticker、寿命、有限宽度、眼球帧/发光和眼球及控制器两处 currentLaserBeam，不能只检查 Renderer.enabled。
2. 读取实际射线接触对象及 CreateExplosion/CreateShaderExplosion 的次数、顺序和坐标；检查重复与旧 epoch 事件不补播。
3. 使用正常伤害验证地形实际破坏及单位拥有端实际扣血，副本 HitUnits/Damage_Local 应为 0；临时零地形伤害样本只证明视觉流程。
4. 按共享代码改动回归无眼球源的 Fire 重载，清理探针、临时对象、脚本和参数；用户要求保留时留下干净可用的联机场景。

0.5.17 已完成上述双端定向实测，用户于 2026-12-06 确认红色激光及地面爆点正常。完整关卡事件网络触发、其它技能和多端等未验边界，以及 0.5.15 再生/0.5.16 击碎的历史统计，见[现有问题记录](../issues/ISSUES-2026-12-06-地狱骨虫血肉块与首领火雨分歧.md)；不把历史结果当作当前重跑。

### Workshop 房主退出后的加入方返回

该专项用于确认房主离开后加入方继续执行官方 Host migration。FRP Direct 仍按现有协议结束房间，不支持主机迁移。本次最新双端日志已确认旧的“单 Client 直接退出”判断会错误调用 `SteamLayer.LeaveMatch`，因此不再作为 Steam 的预期行为：

- Steam Workshop 场景中即使只有一个加入方，房主退出后加入方也应将自身计为有效成员，记录 `client to host`、继续 Workshop Host promotion，并保持房间，不应出现 `SESSION_END reason=SteamLayer_LeaveMatch`。
- 加入方处于死亡或任务失败状态时，也应先完成 Host promotion；应检查 Workshop 身份、当前场景和大厅状态仍被发布，没有被清理为原生 MainMenu。
- FRP Direct 房主退出专项：确认加入方直接完成原生 `MainMenu` 加载并结束会话，且没有过期 Workshop 加载请求；当前对照测试已确认正常。FRP Direct 仍应结束房间，不应被记录为支持 Host migration。
- 使用至少两名加入方复测真正的多人 Host migration，确认新 Host 能继续发布 Workshop 状态；再回归正常主动退出、突然断线和多次重试。

完整复现和修复记录见 [Workshop 房主退出后加入方返回黑屏](../issues/ISSUES-2026-09-05-Workshop房主退出后加入方返回黑屏.md)。

### AFK

主动 AFK 已通过当前 Steam Workshop 地图的房主与加入方双端回归，覆盖存活、死亡、原头像及快速连续返回。存活 AFK 返回正常恢复角色；死亡 AFK 在同一关返回必须保持死亡，不能把补生命或重新生成角色作为通过标准。详细过程和证据集中在 [死亡后主动 AFK 问题记录](../issues/ISSUES-2026-10-26-死亡后主动AFK与返回状态.md)，早期菜单验收见 [主动 AFK 按钮问题记录](../issues/ISSUES-2026-09-01-新增ESC菜单主动AFK按钮.md)。

- 主动目标：房主与加入方分别操作，只影响各自本地角色；死亡、生命耗尽或没有 character 时也可主动 AFK。多本地槽位按当前输入控制器选择，无法唯一确定时不执行；只剩一名参与者时拒绝请求。
- 主动返回：出现 `AFK_STATE event=manual-requested`，主动 AFK 不安排自动 `RequestJoinGame`。死亡返回后双方均为 `IsAlive=false`、`Lives=0`、`character=null`、`firstDeployment=false`，槽位仍参与游戏，并出现 `Preserved dead Workshop player after manual AFK return`。
- 头像与提示：双方均保留原英雄类型及死亡头像，随机变体保持各端原有纹理，双头像均保持死亡表情；存活与死亡主动 AFK 的底部标题框和文案一致，中文为“已进入旁观AFK模式”，英文为“Entered AFK spectator mode”，“跟随系统”按系统语言选择。
- 快速连续返回：房主与加入方分别在小于 10 秒的间隔内连续操作至少 4 次，不能通过长时间等待掩盖旧缓存；每次返回成功后槽位立即恢复参与且 `WorkshopLocalJoinRequests.Count=0`，死亡状态和原头像不变。尚未创建 Player 时仍保留原有重复请求保护。
- 生命周期：死亡返回后正常救援仍可恢复角色；死亡 AFK 标记在重开或切换场景后清理，不阻止下一回合正常出生。验收结束恢复语言、其它 Mod 的无限生命等运行时测试设置。

- 启动日志应有 `AFK_DIAGNOSTICS_PATCH playerUpdate=True; dropoutRpc=True`；目标端无输入至少 35 秒，对齐双方 `AFK_TIMER`、`AFK_STATE`、`PLAYER_DROPOUT` 和槽位/存活人数。开启防 AFK 时应有 `prevention-active`，不应有本机 `timeout-triggered`。
- 道具：双方核对同一位置的数量/类型；满弹药站在箱子上不得持续播放反馈，消耗弹药后可拾取一次；MechDrop、RCCar 等显式特殊箱保持原类型。金色奖励没有当前专项同步实现，不能按稳定键或权威类型作为验收依据。
- 实体终态与主动引爆：Mook 应在双方完成一次死亡链并收敛尸体终态；DemolitionBro 应只发生一次主动爆炸；McBrover 按其 [独立 issue](../issues/ISSUES-2026-08-28-McBrover火鸡主动引爆后残留实体.md) 的 NID、`Death()` 与最终销毁条件验收。
- 关卡结果：确认 `Level outcome diagnostics enabled; patched methods=2.`，分别触发扣命、通关和失败，检查 `LEVEL_OUTCOME` 前后快照。
- 酸液/死亡链（酸液池双端回归已完成，投掷酸液已通过用户实机验收）：在 `Test Evan2 / Bromandy_Ptr1 / levelIndex=7` 交换验证房主和加入方分别接触酸液。实际接触者死亡，出生区玩家保持存活；投掷酸液命中角色后也应正常进入酸液死亡流程。详见 [酸液池问题 issue](../issues/ISSUES-2026-08-30-Workshop联机酸液池导致双方一起死亡.md) 和 [投掷酸液问题 issue](../issues/ISSUES-2026-09-07-投掷酸液命中角色未正常死亡.md)。
- 可选 Mod：先比较双方安装/启用状态、版本、`rosterHash` 和 `selectedHash`。指纹不同只证明角色环境不同，不能单独作为英雄生成失败的根因。

## 当前限制

### 聊天输入

聊天输入的关键修复已通过窄范围真实键盘回归：中文 IME、数字/符号、原生编辑、500 UTF-16 字符上限、viewport、视觉行 Up/Down、字数显示和发送清空。`Enter -> Esc -> Esc -> Enter` 后无法再次呼出及重新打开后无法发送的问题也已修复。输入框激活时拦截当前键盘角色操作已通过真实键盘回归，移动、攻击、关闭后恢复及仅显示历史/提示时不拦截均已确认，详见[聊天输入专题](CHAT.md)和[对应问题记录](../issues/ISSUES-2026-09-07-联机聊天输入框激活时角色仍可操作.md)。完整输入矩阵和聊天历史的长期边界仍需专项验收。

后续验收只需覆盖：混合文本和换行、开头/中间/末尾编辑、IME 候选后移动、发送后重开、长消息历史可见性，以及多条消息超出边界时只隐藏旧消息。

相关专项记录：[中文输入法](../issues/ISSUES-2026-09-05-联机聊天中文输入法支持与关键改动.md)、[长消息 viewport](../issues/ISSUES-2026-09-05-联机聊天输入框长消息可视滚动效果不理想.md)、[视觉行上下移动](../issues/ISSUES-2026-09-06-联机聊天输入框上下方向键跨视觉行移动.md)、[字数显示](../issues/ISSUES-2026-09-06-联机聊天输入框右下角字数显示.md)、[历史消息显示](../issues/ISSUES-2026-09-06-联机聊天长消息发送后历史显示被隐藏.md)和[输入框激活时角色仍可操作](../issues/ISSUES-2026-09-07-联机聊天输入框激活时角色仍可操作.md)。

下表中的 AFK 条目包含当前地图的死亡状态、原头像、本地化提示和快速连续返回双端回归；剩余内容是更广泛的失败判定、不同地图、高延迟和长期多轮覆盖，不能由本轮窄范围验收推定完成。

| 范围 | 当前限制或剩余验证 |
| --- | --- |
| 英雄回复 | Client 可能丢失原生英雄类型回复；18 秒备用生成只能缓解，不能替代网络同步 |
| 晚加入/重入 | 当前地图已通过；不同地图、控制器、高延迟、异常断网和长期多轮仍需覆盖 |
| 房主退出/Host migration | Steam 单加入方房主退出后已完成官方 Host migration 并通过用户验收；多加入方迁移、死亡/任务失败状态、突然断线和多轮回归仍需覆盖；FRP Direct 对照测试确认房主退出后直接返回主菜单，不属于本 issue 的受影响路径 |
| AFK/失败 | 自动 AFK 和主动 AFK 的基础双端场景，以及当前 Steam Workshop 地图的死亡返回、原头像、本地化提示、正常救援、重开出生和快速连续返回已完成验收；远端槽位移除后的 Host 存活人数、失败判定、不同地图、FRP Direct 对应专项、高延迟和长期多轮重入仍需覆盖 |
| Workshop 地图 | 缺订阅时的自动识别、按 UMM 语言提示和加载阻止已实现；双端实测已确认中英文提示正确，且缺图时成功在进入 Workshop 加载动画前拦截切换。其它地图、高延迟和长期运行仍需覆盖；`GeneratePole.Awake`、`BroBase` 或特效可能抛出地图自身异常 |
| Workshop 切关 | `3715087178` 的重复结束动作保护已实现并构建，普通成功、静默成功、失败重试和最终结算仍待双端复测；`3781818421` 仍作为独立问题保留 |
| 世界对象 | 已登记非英雄对象具有状态、生成和终态通路，包含活动单位、弹体及部分 Boss/载具专用处理；各类定向结果见 issue，不代表所有 AI、钱币、载具及完整战斗流程均已验收 |
| 主动引爆 | DemolitionBro 已有恢复实测；McBrover 的世界会话使用公共 Death/效果路径，双向原生主动 Death 效果定向通过，完整角色输入与长期残留仍待验收；普通网络 Grenade 保留原生生成 |
| 道具 | 标准弹药箱确定性、远端角色扫描抑制、重复收集抑制和满弹药退避已实现；金色奖励稳定键/权威类型同步不在当前构建，官方 Steam 大厅和更多地图待复测 |
| 其它 Mod | Swap Bros 2.1.5 的 Always spawn as chosen bro 已通过离线和 Steam 联机测试；用户确认离线和联机房间均按锁定角色生成，地图强制角色优先仍按 `ignoreForcedBros` 设置执行 |
| FRP Direct | 三机基础联机和静态 `1` 人房满员提示已通过；代码支持地图内动态设置 `1` 至 `4` 人上限并保留现有成员；四机、`2` 至 `4` 人容量边界、降额后重入、多地图、高延迟和长期稳定性仍未专项验收；不支持主机迁移 |
| 原生崩溃 | 异常与崩溃时间接近不能单独证明因果，必须结合双方诊断和游戏日志 |
### 优化后的实际时序

`quick-online-workshop.cs` 是异步 runner。`execute_script` 返回 `success=true` 时，只表示 runner 已提交，不表示地图已经完成加载。推荐固定使用以下最短流程：

1. 目标为 5700G 内网端时使用 `mcp__unity_inspector_remote__*`；目标为本机时使用 `mcp__unity_inspector__*`，同一轮不要混用端点。
2. 目标端未运行时启动一次，等待 Inspector 就绪。
3. 只调用一次 `quick-online-workshop.cs`。
4. 脚本提交后不要逐菜单调用接口，也不要高频轮询 `game_state`、`list_enemies` 或截图。当前环境通常需要约 8-12 秒完成地图过渡，这段时间由游戏和 Mod 自己运行。
5. 地图加载时间结束后只读取一次 `game_state`，目标为 `scene=Test Evan2`、`isInGame=true`、`playerCount>=1`。
6. 需要清敌时不要把 MCP 调用放在地图进入关键路径：已启用的 `TestMod` 会在游戏内自动清除当前屏幕敌人。只有用户明确要求手动补杀或验证接口时，才执行一次 `TestMod.Plugin.KillVisibleEnemiesNow()`。

不要把脚本返回后的 `MissionScreenVietnam` 或 `newJoin` 过渡状态立即判定为失败；也不要在过渡期间连续发起 MCP 查询。若最终一次检查仍未到达目标场景，报告实际状态，只有用户要求继续等待或排查时才进入逐步观测流程。
