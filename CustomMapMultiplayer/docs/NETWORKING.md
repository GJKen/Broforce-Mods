# Custom Map Multiplayer：网络与房间

[返回开发文档索引](DEVELOPMENT.md) · [架构与代码职责](ARCHITECTURE.md)

## FRP Direct 网络层

`FrpDirectTransport` 复用 Lidgren，应用标识为 `CustomMapMultiplayer.FrpDirect.v1`。`EnableFrpDirect` 同时控制传输和游戏连接层；Host/Client 配置隔离，角色、总开关和连接文本自动应用，无 Apply 按钮。

建房端必须选择 Host，加入端必须选择 Client。Client 在原生建房菜单点击创建时会保留当前菜单并提示切换角色，避免建房被拒绝后仍进入没有房间和玩家的 `newJoin` 场景。

- Host 监听配置的 UDP 端口（默认 27045），可在地图内设置 `1` 至 `4` 人总上限；Client 启动或应用连接配置后保持等待，进入或刷新线上房间列表，或点击服务器地址右侧的 `↻` 时，才以临时端口连接 `host:port`。失败后等待 5 秒再试，连续最多尝试 3 次后暂停。中间重试只更新设置页状态，达到上限时显示一次错误通知；确认房主在线后，可用上述刷新入口重新尝试，手填地址保留。握手成功后计数清零，版本或密码被拒绝时不自动重试；暂停连接不影响内网房间发现。
- 地址右侧的 `↻` 使用当前填写的地址和密码立即重试，无需等待文本自动应用；FRP 关闭或地址为空时不可点击。配置未改变时，重复点击不会中断正在连接或已连接的会话；失败暂停后会开始新一轮最多 3 次尝试。若此前选择过内网房间，连接结束后点击此按钮会重新使用保存的 FRP 地址。
- FRP 模式的 Client 进入线上房间列表或刷新时，会同时查询手填地址及通过 UDP 广播发现同一局域网的房间，通常约 2 秒后显示合并、去重的列表；若尚无发现结果且手填地址仍在握手，会额外等待至多约 15 秒，并给握手完成后的房间回复留出时间。内网联机可留空服务器地址；Host/Client 角色设置不变。点击内网房间后直接连接房主，不覆盖已保存的 FRP 地址，仍使用已配置的房间密码和原有版本、构建校验。
- 房间列表查询结束和连接尝试结束是两个时机；显示空列表时，后台可能仍在完成本轮连接。前三次中的中间失败不会弹窗，只有第 3 次失败后才显示暂停通知。
- 内网发现使用固定 UDP 27046，回复中携带房主实际的游戏端口，游戏端口应避开 27046。仅已建房的兼容 CMM 房主回复，不显示只启动游戏但尚未建房的机器。双方需允许局域网 UDP 通信；跨子网或启用客户端隔离的 Wi-Fi 通常不能广播发现，仍可手填地址连接。
- Host 以挑战、密码、协议版本、双方 `buildHash` 和机器 ID 完成 HMAC-SHA256 握手。协议 v4 提供房间、加入/离开、机器路由 `GameData` 和 RTT 快照；协议不匹配或认证失败会拒绝连接。
- Host 使用原生 PID 分配与定向映射同步；客户端数据经 Host 中继，目标非 Host 的 RPC 不在 Host 重复执行。房间层按 `capacity - 1` 拒绝新加入，降额不移除既有成员或 PID。
- Client 离开或断线只清理该机器的 PID；Host 离开会结束房间，不支持主机迁移。用户对照测试确认 FRP 房主退出后加入方直接返回主菜单，本 issue 的 Steam 黑屏不适用于 FRP。RTT 为各机器至 Host 的往返时间。
- Steam 可用时 Workshop 内容由原生接口下载；Steam 不可用时，FRP Direct 可读取双方已准备好的同 ID 原始地图文件，详见 [离线内容前提](WORKSHOP.md#离线-frp-direct-地图内容)。房间和 RPC 走 FRP，不负责传输地图。密码只保护握手，不加密后续 UDP。Client 每 5 秒心跳，正常情况下 60 秒无有效心跳才断开。

三机基础联机与静态 `1` 人房满员提示已实测；四机、`2` 至 `4` 人边界和动态容量仍待验收。FRP 不支持主机迁移。完整历史证据见 [FRP Direct 实施与验收记录](../issues/ISSUES-2026-08-24-FRP内网穿透联机方案.md)。

FRP 房主退出后的加入方返回路径已通过对照测试确认直接返回主菜单；FRP 仍不支持 Host migration，不应把该正常结束房间路径误记为主机迁移或 Steam 黑屏问题。

未进入房间时，FRP 连接层按原生离线模式提供本地主机权限，使保存为 Client 的玩家也能正常开始官方离线街机；查房、建房、加入及待查询握手回调仍按配置的传输角色判断。CMM 持久对象标记为 `Unpausable`，避免原生暂停停用对象后中断 FRP 更新、心跳和握手。

## 在线玩家延迟名单

- 官方 Steam 大厅和 FRP Direct 都复用原生 `Interface.OnlinePlayerList`，显示 `xxxms | 玩家名`。首个样本尚未产生时显示灰色 `--ms`；`0-80ms` 为绿色、`81-150ms` 为黄色、`151ms` 以上为红色。
- 房主由 `PID.ServerID` 或 FRP Host 身份识别，显示 `HOST | 房主名`；房主名使用 4 秒一轮的动态暖色到青色渐变。名字中的尖括号会转义，避免注入 Unity Rich Text。
- Steam 使用游戏原生 `PingController` 暴露的 `PID.Ping`，按秒换算为毫秒。名单按 PID 映射而不是玩家名关联；核心 PID 尚未建立时回退原生 Steam 大厅名单，远端 PID 同步期间持续格式化已有成员并在后续刷新补齐。
- Steam 名单格式结果缓存 0.1 秒，原生 `SteamLayer.Update` 仍每帧请求名单，因此渐变以 10 FPS 更新而不会每帧重新分配富文本。Steam 显示是本地 UI 改动，不需要额外协议，也不要求其他玩家安装 Mod。
- FRP RTT 表示每台机器到房主的往返时间；Steam Ping 是当前机器通过游戏原生采样得到的对应 PID 延迟，不同玩家视角的数值可能不同。

## 进出房通知

“多人游戏选项”中的普通进出房通知默认关闭，各端独立控制本机显示。加入房间及开启通知时以当前成员建立初始名单，已有成员不触发进房通知，地图重载也不重复提示。

加载期间，新成员的身份登记可能早于姓名同步。进房通知会等名字到达后显示一次，避免出现空名字。成员在名字到达前离开会取消该次待显示通知。

## Esc 返回大厅

原生 Workshop 返回链为：

```text
GameModeController.LoadNextScene(VictoryCustomCampaignSteam)
VictoryCustomCampaignSteam
CustomLevelRatingMenuSteam
MainMenu
```

有效 Workshop 线上会话从暂停菜单返回时，Mod 将目标直接改为 `MainMenu`，清除 `loadCustomCampaign`/`immediatelyGoToCustomCampaign`，跳过通关时间和评分界面。`MainMenu.InitializeMenu` 完成后清理陈旧暂停状态，再调用原生 `TryToGoToLobby(Online)`。

返回主菜单的 Logo 动画复用原生 `Lobby.GoBackToMainMenu -> MainMenu.Show -> ShowRoutine`；菜单文字、高亮和 Renderer 在动画完成后恢复。打开大厅失败时恢复完整主菜单，最长等待 30 秒，避免隐藏或不可操作状态。

## 相关实现文件

- `src/FrpDirectTransport.cs`、`src/FrpDirectLayer.cs`、`src/FrpDirectNetworkManager.cs`：传输、原生连接层和生命周期。
- `src/FrpDirectRoomInfo.cs`：FRP 房间信息和 Workshop 阶段元数据。
- `src/OnlinePlayerListFormatter.cs`：Steam/FRP 在线名单格式化。
