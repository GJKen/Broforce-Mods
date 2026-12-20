# Custom Map Multiplayer：Workshop 与游戏状态

[返回开发文档索引](DEVELOPMENT.md) · [架构与代码职责](ARCHITECTURE.md)

## Workshop 地图注入

主机首次选择任务时，Mod 将配置写入游戏状态：

- `customLevelID` 来自 Workshop ID。
- `loadCustomCampaign=true`。
- `sceneToLoad` 来自场景设置，默认 `Test Evan2`。
- 非空的 Workshop campaign name 写入 `campaignName`；留空时保留原生值。

当前注入点为 `WorldMapController.EnterMission`、`GameState.LoadLevel`、`GameModeController.SwitchLevel` 和 `SteamController.LevelLoadCompleteEvent`。每个房间只在首次选择任务时注入一次；创建或加入新大厅时清理旧 Workshop 回调、切关和暂停网络状态。

房间信息携带 Workshop ID、场景名、可选战役名和 `loading`/`ready` 阶段。Steam 使用 Lobby 数据，FRP 通过 `FrpDirectRoomInfo` 同步。房主创建房间、选择地图、新成员加入或主机迁移时发布当前身份；加入方采用房主值作为本次会话配置，不改写本机持久化设置。

从 `JoinLobby` 开始到房主元数据到达前，Client 配置读取返回空值，不允许回退到本机保存的 ID、场景名或战役名；元数据到达后只使用房主值，避免加入方旧配置在最初几帧误加载本机地图。

加入方采用地图身份后枚举 Steam 本机订阅列表。确认未订阅时按 UMM 语言显示带 Workshop ID 的提示，清除待执行的晚加入状态，并在早于 `GameModeController.LoadNextScene` 的 `LevelSelectionController.GotoNextCampaignScene` 入口阻止指向该房主地图的切换，同时保留 `GameState.LoadLevel` 后置保护；该前置拦截已通过双端实测确认不会进入 Workshop 加载动画。订阅状态无法读取时保持原生下载流程，不误报缺图。订阅或下载不会由 Mod 自动执行。

晚加入直接收到房主场景状态时，缺图保护也覆盖 `GameModeController.LoadNextScene`、`LoadNextSceneFade` 和 `LoadSceneCore`，在应用状态前阻止该缺失地图的切换。缺图加入端同时暂停原生对象握手并拒绝预制体实例化 RPC，避免角色、直升机和 HUD 在菜单场景生成。房间连接保留。此补修已通过定向模拟，实机范围见[缺图问题记录](../issues/ISSUES-2026-09-04-Workshop缺图仍进入加载动画.md)。

缺图通知单独显示 10 秒，按三行列出房主地图 ID、“点此订阅”和“订阅后自动重试，无需重启”。点击通知正文通过 `SteamFriends.ActivateGameOverlayToWebPage` 打开该房主地图的完整创意工坊 URL，不使用加入方保存的地图 ID。订阅操作由用户在 Steam 浮层中完成，关闭按钮只关闭通知。浮层未启用时显示说明，不改用外部浏览器。

缺图期间每 5 秒重查本机 Steam 订阅列表，检测到订阅后在 `Update` 中自动重新加入原房间，不在订阅检测调用栈或收到的 RPC 中直接重入网络层。重入沿用原控制器、连接参数和失败回调，使用当前房间信息。Steam 复用原生 `JoinLobby` 清理，FRP 先正常离房以清理旧 PID 和收到的 RPC，再保留原传输连接重新加入。Steam 原生清理会替换连接实例，因此在 `ConnectionLayer.OnJoinedLobby` 成功回调中核对请求与返回的 `SteamGameInfo.Match`，将重入上下文绑定到实际接入该 Lobby 的实例。每次缺图恢复只消费一次重入请求，用户主动离房、换房、房主切图或本端成为房主时取消旧请求。

订阅被检测到不代表文件已下载完成，新会话沿原生 Steam 下载和加载流程继续。旧会话的场景、握手和对象回放保持拦截到新加入流程清理状态，避免旧消息继续落到主菜单，无需用户手动重入或重启游戏。房间关闭、满员和连接失败仍使用原有处理，不持续重复发起重入。普通通知仍使用原来的 5 秒或 8 秒时长。最终构建的 Steam 双端定向实测通过：加入方恢复订阅后自动重入一次，双方进入同一战役、关卡和房间并各有本地角色。测试调用通知 `OnClick` 回调并用 Steam 接口恢复订阅，没有实际点击浮层网页中的订阅按钮；FRP 和长期反复加入仍未验，完整边界见[缺图问题记录](../issues/ISSUES-2026-09-04-Workshop缺图仍进入加载动画.md)。

自动重入的同步调用期间，仅抑制被主动清理的旧连接实例发出的 `ConnectionLayer.OnGameDestroyed`。原生 `JoinScreen` 会用该事件安排返回主菜单的淡出，若事件发生在重入清理中，淡出可能在新房间加入成功后才完成，随后主菜单初始化又断开新连接。抑制范围由 `try/finally` 限定到本次同步清理，不延长到等待加入回调的阶段。普通退房、其它连接实例的事件及异常后的事件处理保持原生行为。

Steam 快速重入时，房主可能保留尚未同步的旧成员登记，而加入方已清空自己的 PID。原生首次接触会跳过已登记账号，导致加入方一直等待 ID。房主收到当前 Lobby 的成员进入事件后，仅对仍在房间且双向对象握手均未完成的旧成员，调用原生 `GeneratePlayerID` 重发其原 PID、其它成员映射和房主 PID。已开始握手、已发送对象状态、其它 Lobby、离线及非 Workshop 路径保持原有处理。提取原生方法的定向回归和最新 Steam 双端订阅恢复样本均通过；FRP、更多加入方及长期边界未验，细节见[缺图问题记录](../issues/ISSUES-2026-09-04-Workshop缺图仍进入加载动画.md)。

关闭注入时必须清理 `_injectedForSession`、`GameState.loadCustomCampaign`、`customLevelID`、`sceneToLoad`、Workshop Lobby 元数据及暂停/切关状态。统一入口为 `ClearInjectedWorkshopRuntimeState`，覆盖 UMM 关闭开关、停用/卸载 Mod 和 Steam `LeaveMatch`。热关闭不会主动切换当前场景；退出并重新创建官方房间后恢复原生选图。

## 联机加入提示

官方与 Workshop 联机均按本端实际参与槽位判断“按开枪键加入游戏”提示。本端仍有参与玩家时隐藏；本端无人参与、处于旁观时由原生逻辑显示，重新加入后隐藏。死亡或等待复活仍视为参与，不再全面屏蔽 Workshop 提示。双端验证范围见[联机加入提示记录](../issues/ISSUES-2026-11-09-联机加入提示按本端旁观状态显示.md)。

## Workshop 地图目录与选择页

UMM 左侧的 `Workshop 地图配置` 页面同时支持手工 ID 和已订阅地图选择。点击“选择已订阅地图”后，Workshop 配置内容区切换为地图选择页，不使用 `GUI.Window` 或屏幕坐标浮层；右上角 `X` 或 `Esc` 返回配置页。选择地图后只保存 `Settings.WorkshopId`，不会自动返回，也不会覆盖战役名或场景名。

双方进入 Workshop 地图后，房主可在该配置页或地图选择页选中另一张地图，点击“切换到已选地图”。Mod 先确认房间成员均已就绪且能读取目标地图，随后保留房间、从目标战役第一关开始重新加载。加入方自动跟随房主；所有成员须提前订阅并完成下载。检查失败、成员变化或 30 秒内未收齐回复时会取消本次切换，保留原地图并通知全员。检查期间重复点击无效，已在加载或原生切关时不可另发切图请求。旧式 RemoteStorage 地图没有安装目录，检查通过独立的原生 UGC 回调读取内容；不触碰当前地图的加载回调。

准备切换、开始加载和取消切换时，房主与加入方都会收到游戏内通知。取消通知会列明目标 Workshop ID、出问题的玩家姓名和具体原因，分别区分未订阅、获取信息失败、下载失败、内容不可读、尚未就绪、离房及回复超时；检查期间新成员加入时也会说明是谁加入并要求重试。当前会话地图身份与设置页的新选择分开保存；仅选择另一张地图不会提前改写当前房间的地图身份。正式切换时广播新身份与原生 `GameState`，战役名取已读取的目标战役，重置旧战役缓存、检查点和世界同步状态，再沿用原生联机加载流程。

地图目录来自 Steam 本机已订阅项目。选择页支持标题或 Workshop ID 搜索、`全部`、`最近联机地图`、`已标星`筛选、手动刷新和收藏。当前处于`已标星`且存在星标地图时，标签旁显示 `×`，点击会清空全部本地星标，但不会取消 Steam 订阅；`全部`和`最近联机地图`标签不显示该按钮。地图以两列网格显示，标题保持单行；已选地图使用高亮边框和状态提示。目录会保留未安装、未完整下载和战役文件不可读的项目，手工输入不在目录中的数字 ID 仍然有效。

Mod 不会替用户订阅或搜索社区。实际地图下载由 Broforce/Steam 原生接口处理；同房切图预检会请求读取已订阅地图的内容。`最近联机地图`只在 Workshop 地图完成加载后记录，不限制数量；旧版本按点击选择保存的历史会在设置迁移时清空一次。

## Workshop 原生地图加载

Steam 可用时，有效 Workshop 线上会话通过原生 `SteamController.LoadLevel` 查询地图详情、下载 UGC 内容并解析战役，保留房间确认和加载画面。CMM 管理重复请求与失败状态，Steam 房间和 FRP Direct 共用这条在线内容路径。

同一张地图已有请求时，加载画面的后续帧继续等待，保持当前原生回调注册。详情查询和下载各等待最多 120 秒，超时后取消旧回调再重试；详情、下载明确失败或战役解析为空时，记录阶段、Steam 错误码或 I/O 失败标记，间隔 3 秒后由 CMM 的 `Update` 再发起请求，无淡出重试循环的晚加入也能恢复。完成和失败回调只释放 CMM 的等待状态，正在执行的 Steam 回调由 SDK 在委托返回后释放，不在其内部调用 `CallResult.Cancel`。离开房间、切换会话、换图及关闭注入时清理请求和重试状态，取消尚未完成的旧回调。只有实际取得非空战役才记录最近地图。原有缺图订阅检测和自动重入保持不变，Steam CDN 超时仍可能增加下载耗时。

## 离线 FRP Direct 地图内容

Steam 正常登录时，用当前构建实际进入目标 Workshop 地图，Mod 会在匹配请求的原生 `UGCRead` 完整返回、战役解析成功后，保存读取到的原始字节。文件位于游戏目录的 `Levels/CustomMapMultiplayer/<WorkshopID>.bfg`；不会把解析后的战役重新序列化。写入先使用同名临时文件，再替换完成文件；保存失败只记日志，不使已经成功的在线加载失败。

只有当前连接层为 `FrpDirectLayer` 且 `SteamController.IsSteamEnabled()=false` 时，加载才使用这份明确 ID 的本地文件。双方须事先准备相同内容，可各自在线生成，也可复制已经合法取得的同一缓存；加入方按房主发布的地图 ID 读取，不从自己的旧 ID 猜图。地图不会随房间或 RPC 自动传输。Steam 可用时继续走原生下载流程。

离线加载通过既有 `FileIO.LoadCampaignBytes` 解析并调用原生完成链，保留关卡编号、晚加入及场景生命周期处理。切图预检也检查本地内容；本轮只实测初始图和晚加入，没有新增离线换图或非零关卡覆盖的验收。缺少文件、空文件、超过既有大小上限或不可解析时，记录失败并保留重试间隔，不进入 Steam 下载。测试遇到这种状态应停止当前地图样本，恢复内容后再验证。

真实在线保存与双端 Steam 关闭后的局域网加载已验证：目标 `3715087178`，实际战役 `Bromandy_Ptr1`（15 关）、场景 `Test Evan2`、关卡 0；双方同 Host、同一非零世界 epoch、两玩家且各有本地槽位，房主短暂移动在加入端同步。最终样本使用测试无敌稳定房主，属于受控入图和同步检查。加载期间房主连续死亡重开曾使晚加入等待初始对象同步直至超时；稳定房主后从新加入端进程完成验证。日志仍有角色生成空引用和 `StepOn` 参数异常，未宣称长时间游玩无异常、全角色覆盖或 FPS/GC 改善。

Steam 房间、邀请、订阅目录、排行榜和缺图浮层订阅仍依赖 Steam；离线缓存仅提供直连所需的已取得地图内容。

## 房主退出与 Host migration

Steam 房主离开后，网络层可能先把当前加入方标记为新的 Host。Mod 会在 `ConnectionLayer.RemovePlayer` 清理旧房主前记录其 PID，用于确认角色变化来自旧 Host 离开；成员统计包含当前本地加入方，不会因为没有其它远端 PID 而被误判为需要退出：

- 只要当前加入方仍在 Steam 房间内，即使它是唯一剩余成员，也计为有效成员并继续执行官方 Host migration；不会主动调用 `LeaveMatch` 或返回原生 `MainMenu`。
- Host promotion 会保留 `GameState.loadCustomCampaign=true`，重新发布当前地图、关卡编号、Workshop 身份和大厅 ready 状态。
- 原生主菜单退出保护只用于明确的 `LeaveMatch` 或关闭注入清理，不参与正常的 Steam Host migration。
- 只有连接表中已没有任何有效成员时，才清理会话并返回原生 `MainMenu`。

FRP Direct 的房主退出仍按现有协议结束房间，不支持主机迁移；用户在排除本轮新增退出保护的实验构建中确认加入方会直接返回主菜单，没有复现本 issue 的黑屏。Steam 单加入方房主退出后会保留房间并完成官方 Host migration，已由用户验收；多加入方和异常状态边界见[Workshop 房主退出后加入方返回黑屏](../issues/ISSUES-2026-09-05-Workshop房主退出后加入方返回黑屏.md)。

## 晚加入与重入

Workshop 地图加载期间再次加入当前同一 Steam 房间时，保留第一次请求，避免清除仍在使用的下载状态及角色兼容清单。切换房间、已完成加入和超时后的重试仍正常执行。复现及验证见[重复加入问题记录](../issues/ISSUES-2026-11-09-Workshop加载中重复加入导致换人与入图失败.md)。

晚加入流程等待玩家列表稳定 250ms、本端向房主的场景同步发送门打开，且已收到房主 `Registry.SyncedWith` 初始状态完成标记，再用本机主控制器调用一次 `HeroController.AddLocalPlayer(-1, controllerId)`。只完成场景加载不足以发送普通 RPC；过早请求会被原生 `RPCBatcher.QueueSend` 丢弃。已有本地槽位或待处理请求时复用，避免重复生成 P2-P4；45 秒内没有观察到本地 `Player.Start` 或 `SetPlayerCharacter` 时允许重试一次。创建方仍在 `newJoin`/选关界面时不启动地图加载，进入 Workshop 过场后最长等待约 120 秒。

每次本地 Workshop `Player.Start` 成功后，清理 `WorkshopLocalJoinRequests` 及关联槽位请求，而不是只在首次晚加入完成时清理。已完成请求不会阻挡下一次主动 AFK 返回；尚未创建 Player 的请求仍使用原有 10 秒重复加入保护。这与首次晚加入流程的 45 秒观察窗口不同。

Host 只在晚加入 Workshop 会话中放宽 `RequestJoinGame` 的关卡完成和控制器注册保护。请求成功后，拥有角色的一端重发权威 `SetSpawnPositon`；房主调用 `InstantiationController.SendInstantiatedPrefabs(requesteeID)`，只向新 PID 重放 buffered `PlayerPrefab` 和角色实例。

成功判据：

- Host 出现 `Late workshop RequestJoinGame state after native handling`、`Workshop spawn-position rebroadcast completed with authoritative current positions`；重入时还应出现 `Late workshop replayed buffered network instances to the joining client`。
- Client 依次出现 `Starting late workshop join load`、`Late workshop client scene loaded`、`Late workshop SpawnJoinedPlayers observed`、`Late workshop join requested a local player slot after scene readiness` 和 `Late workshop automatic join completed`。
- 最终场景中双方有正确的 P1/P2；重入客户端重新记录远程房主 P1 的 `Player.Start`、`RegisterHeroToPlayer` 和 `SetPlayerCharacter`。

完整根因和历史方案见 [重入与第 4 关黑屏记录](../issues/ISSUES-2026-08-22-重复退出重入加入方失败与3781818421进入第4关黑屏.md)。

## 英雄与控制器恢复

游戏原本的 `RequestHeroTypeFromMaster` 流程继续保留。Workshop 本地玩家等待 18 秒仍无回复时，使用原生 `GetHeroType` 和 `Player.SpawnHero` 做一次本地备用生成；已有角色、远程玩家和正常收到回复的玩家不进入备用分支。

Workshop 玩家发生 `Dropout` 后，按槽位保存英雄类型和本地 `playerControllerIDs`。重新请求英雄、备用生成和 `AddLocalPlayer` 优先恢复这些值；`Player.Start`/`登记` 阶段修正原生写回的错误控制器。角色存在但无法操作时，优先比较掉线前后的控制器绑定，而不是只检查 `character`。

主动 AFK 不安排自动重入。存活时 AFK 后显式返回正常恢复角色；死亡后在同一关返回只恢复参与槽位、控制器和英雄类型，保持 `Lives=0`、`character=null`，不补生命或生成角色。双方 HUD 保留原角色死亡头像，包括各端原有的随机头像变体和双头像；只恢复原有显示，不新增跨端随机变体同步。死亡玩家仍可正常获救，重开或切换场景后不保留死亡 AFK 标记。详见 [AFK 行为](AFK.md) 和[死亡后主动 AFK 问题记录](../issues/ISSUES-2026-10-26-死亡后主动AFK与返回状态.md)。

## Workshop 出生点与复活位置

角色完成出生后，现有延迟出生点重广播会为配置中的 Workshop 联机场景开启原生角色同步。原生 `BroBase.Start` 关闭本地同步并等待方向输入；Workshop 出生物理过程可能先改变位置，因此不能让静置玩家一直等待按键。这里只处理本机拥有、存活且已设置出生位置的角色，不为死亡或尚未完成出生的角色开启同步。双端重开静置回归见[专项记录](../issues/ISSUES-2026-11-08-Workshop重开后静置角色位置不同步.md)。

`多人游戏选项` 中的 `Workshop 复活位置修复` 默认启用。有效的 Workshop 联机注入场景中，Mod 只在角色首次部署时记录一个稳定的直接地图出生点：`CustomSpawnPoint`、非空投且坐标有效。后续 `DropInDuringGame` 复活如果得到负 X 或明显高于屏幕上限的异常位置，则使用该首次出生点备份，并继续通过原生 `Player.SetSpawnPositon` 应用。

该开关不改动运输、降落伞、检查点、救援或笼子出生，也不覆盖正常的后续复活位置。关闭后不记录或应用这项备份；开关会在运行中读取，设置保存后即可影响后续出生处理。出生点跟踪会在 Workshop 场景加载、离开房间和会话清理时重置，避免旧地图的位置泄漏到新会话。

## Workshop 道具

当前补丁只在有效 Workshop 线上会话启用：

- 普通 `Standard` 箱保持标准弹药，显式特殊箱保留原类型。
- 只有本机拥有的角色扫描本机道具。
- 已消费或停用道具的重复 `Collect` 被忽略。
- 弹药已满时只在本机提供一次原生反馈，不发送无效 `TargetAll` RPC；离开道具后可再次反馈，未消费道具有 0.5 秒退避。

离线、普通线上原版关卡和未启用有效 Workshop 注入的会话保持原生行为。当前仅有 FRP 双端道具证据，官方 Steam 大厅和更多地图仍需复测。

## 弹体出生与运动衔接

工厂描述创建的远端弹体从生成时刻开始运动；后续状态接入同一发送端的时间线。普通弹体使用连续真实采样估算速度，前两次 Update 状态额外可靠发送，随后保留 12 Hz 发送及共享帧末刷新。原版 FireBall 另外携带权威端每帧实测速度，使用实际坐标采样时间及原生网络时钟映射，出生时补偿网络延迟，速度明显改变时立即发布；其它派生弹体保留原有运动路径。

弹体持续运动至拥有端的真实移除消息到达，再立即结束已初始化的副本。此前已移除导致末端等包停顿的寿命预测钳制；暂停时副本使用最近确认姿态并停止外推，恢复不补跑暂停的墙钟时间。长矛继续使用既有 60 Hz 与终态附着通道，英雄继续使用原生弹体和枪口。世界快照字段随版本扩展，所有参与端须使用相同构建；当前版本与协议见 [README](../README.md#当前状态)。一般弹体衔接和后续 FireBall 修正分别见[弹体记录](../issues/ISSUES-2026-11-30-弹体出生与运动衔接.md)与[地狱对象记录](../issues/ISSUES-2026-12-06-地狱骨虫血肉块与首领火雨分歧.md)。

## 地狱对象与首领激光

骨虫副本按权威路径进度重建头部与整条身体姿态。血肉块只有拥有端推进再生、随机延迟队列和挤压；副本恢复阶段、方向、边缘、子对象、Renderer 及碰撞器。预测击碎调用原生血肉专属效果并保留确认去重，确认时恢复预测关闭的 Renderer，使自然再生后可见。首领火雨的发射源解析到所属首领，副本不独立发射，火球保留原生拖尾。

激光的持续快照恢复完整蓄力、发射与消散计时、宽度和色调，并关联眼球及控制器的 currentLaserBeam、眼球帧和发光透明度。原生 RunDamage 同时包含伤害与接触爆点，副本仍跳过整个伤害循环；权威端实际生成爆点后发送可靠视觉事件，副本按光束身份和 tick 去重并拒绝旧 epoch，仅调用原生爆点效果。完整机制及版本分段验收见[地狱对象与激光记录](../issues/ISSUES-2026-12-06-地狱骨虫血肉块与首领火雨分歧.md)。

## DemolitionBro 投弹后动作

协议 26 增加该角色普通投掷/引爆动作及持引爆器状态的可靠消息。队友端按拥有端的实际动作播放原生动画，炸弹自行销毁后恢复正常姿势；晚加入只恢复当前状态。未接入备份的通用动作/渲染系统，世界快照格式不变。构建、22 项定向检查及用户实机测试通过，见[问题记录](../issues/ISSUES-2026-11-30-DemolitionBro投弹后动作.md)。

## 世界状态与主动引爆

持续世界快照在历史协议 8 引入 Deflate 无损压缩，后续继续扩展字段及对象覆盖；当前协议以 [README](../README.md#当前状态) 为准。每批状态解压后沿用状态解析和应用流程，单条回放结束恢复入口 RPC 上下文，避免原生嵌套调用影响后续状态。Steam 原生网络层会将名为 `UnreliableRPC` 的调用也放进可靠通道；此前未压缩的运动快照挤占角色与加入消息的对照见 [Steam 角色延迟与停滞记录](../issues/ISSUES-2026-11-13-Steam大厅晚加入角色延迟与位置停滞.md)。

当前公共状态通路覆盖已登记的非英雄 Unit、Doodad、Block、Projectile、Grenade 和 Pickupable，并按对象语义补充 Boss 部件、尸体及特殊状态；不再限于普通 Mook 的尸体终态。拥有端负责玩法结果，副本恢复状态及必要表现，Removed 墓碑处理后注册对象。代码覆盖不等于所有类型和时序都已实测，职责和边界见 [架构](ARCHITECTURE.md)及[问题索引](../issues/README.md)。

`DemolitionBro.currentBomb` 与 `McBrover.currentTurkey` 的二次按键仍经独立 Harmony 转译进入拥有端原版 `Projectile.Death()`。有效世界会话复用公共效果与移除通路，不额外发送旧引爆 RPC；其它适用会话保留原有专用通路。DemolitionBro 已有恢复实测；McBrover 公共 Death/效果路径的双向定向样本通过，完整角色输入及长期残留边界见 [独立 issue](../issues/ISSUES-2026-08-28-McBrover火鸡主动引爆后残留实体.md)。

## 关卡结束保护

部分 Workshop 地图会在 `GameModeController.switchingLevel=true` 后继续触发成功结束流程。当前补丁只在有效线上 Workshop 会话、配置场景和 Workshop ID 均匹配时，抑制切关期间重复的 `LevelEndSuccess`/`LevelEndSuccessSilent` 和成功结算重入；第一次结束动作、失败重试和其它场景保持原生行为。见 [3715087178 黑屏记录](../issues/ISSUES-2026-08-26-3715087178联机通关黑屏与关卡结束重入.md)。

## 酸液死亡链

统一拦截英雄 `CoverInAcid` 基入口，在 Workshop 在线场景中执行场景级 `DoodadAcidPool` 扫描、加入方本地预测、Host 权威请求/校验/应用，并在 `DamageType.Acid` 命中入口处理不产生酸液池的投掷酸液。系统记录酸液 RPC 与玩家死亡 RPC 前后状态。Host 周期扫描本机和远程英雄，Client 本机命中后先执行本地原生酸液 RPC，再请求 Host 确认；远程镜像只等待授权应用。离线、普通官方联机、非配置场景和非英雄对象执行原生行为。

当前回归已覆盖 `Test Evan2 / Bromandy_Ptr1 / levelIndex=7` 的房主和加入方分别接触酸液；实际接触者死亡，出生区玩家不再被连带死亡。投掷酸液命中角色的修复也已通过用户实机验收。完整记录见 [酸液池问题 issue](../issues/ISSUES-2026-08-30-Workshop联机酸液池导致双方一起死亡.md) 和 [投掷酸液问题 issue](../issues/ISSUES-2026-09-07-投掷酸液命中角色未正常死亡.md)。
