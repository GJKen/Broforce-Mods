# Test Mod

`Test Mod` 是 Broforce 的测试辅助 UMM Mod，用于清除当前屏幕内的敌人，以及调速、暂停和逐帧查看角色动作，并提供 AI / Unity Inspector MCP 运行时调用入口。

## 当前功能

0.3.8 在“HUD调整 → 头像提示”加入“启用头像闲置闪烁”，默认关闭，可随时恢复原版闪烁，设置保存到下次启动。作用于本机所有玩家，独立于 HUD 缩放开关；保留玩家标记、开火表情、复活和额外生命等其它头像通知。MCP API：`TestMod.Plugin.SetAvatarIdleFlashEnabled(true/false)`。

0.3.8 已编译打包并部署本机。MCP 在实际新版上验证 The Boondock Bros 两名角色、1秒／2.5秒提示及开关共8组，另外核对其它通知与开火表情不受拦截；测试后恢复并保存为关闭。双头像在50%缩放下保持本地偏移 `(12,-2)`，实际显示偏移 `(6,-1)`。

0.3.7 修复双头像在 HUD 缩放后间距不随比例变化的问题：The Boondock Bros 等双头像保持原版相对位置，包含左右展开及0%隐藏。

本机 MCP 已核对双头像层级，并用修正后的布局源码验证左右展开、0%／10%／50%／100%缩放及位置偏移，共8组通过；50%缩放时头像实际偏移为 `(6,-1)`，恢复原版相对间距。测试后恢复原设置。

- 分类界面：参考 CustomMapMultiplayer 的左侧导航、右侧分组内容、深色圆角面板、圆角按钮和橙色选中高亮。
- 语言：`跟随系统`、`English`、`中文`。
- 自动击杀：进入关卡后，Mod 在游戏内自动检测敌人；发现当前屏幕内符合条件的敌人后立即执行一次清除。
- 手动击杀：UMM 面板按钮，或通过 MCP 调用公开 API。
- 作弊：为 P1～P4 分别开关无敌、无限技能、自动原地复活，并提供死亡后手动原地复活按钮；支持联机指定任意玩家。
- 游戏速度：启用后可设为 `0.01x` 到 `4x`，提供常用倍率按钮。
- 镜头跟随：联机时只把本机控制的第一名玩家纳入镜头跟随，并通过原版临时跟随目标保护未安装 Mod 或未启用此功能的队友画面；离线时可选择 P1～P4，所有本地玩家仍共用同一画面。角色死亡时恢复原生多人镜头，复活后重新聚焦。默认关闭。
- 分辨率设置：列出当前显示器支持的不同宽高，一键切换并保存到游戏选项；保留当前窗口或全屏模式。
- HUD调整：左侧独立页面，选择 `P1～P4` 后分别调整各玩家 HUD，缩放范围 `0%～100%`，滑块精度为 `1%`，相邻的 `− / +` 按钮每次微调 `1%`，预设 `50%`。左右、上下滑块按当前 UI 摄像机覆盖范围提供正负两个画面的移动距离，可跨边换位或移出画面；每组方向按钮相邻排列在滑块左侧，每次微调 `1` 游戏 HUD 单位，默认偏移 `0`，正值向右／向上，负值向左／向下。排列方向可选“原版”“向右展开（P1式）”“向左展开（P2式）”，使用原生文字对齐和头像、图标、背景布局，文字不镜像。滑块和预设按钮仅影响选中的玩家，“重置位置”仅清零该玩家偏移，不改变缩放或排列方向；尚未加入的槽位也可提前设置。总开关默认关闭，启用后立即应用，切关、新玩家加入和游戏重新定位 HUD 后继续按对应槽位生效，关闭功能或停用 Mod 恢复所有 HUD 的原大小、位置和排列。仅影响本机显示，各玩家设置分别保存，保留已有位置数值。功能参考 [Gorzontrok/SmallerHUD](https://github.com/Gorzontrok/Mods-Broforce/tree/main/SmallerHUD)，本项目重新实现了缩放与恢复逻辑。
- 帧率显示：默认在画面顶部正中显示 `FPS`，每半秒按真实时间更新，不受慢放和暂停影响；可在设置中开关或绑定显示／隐藏快捷键。
- 帧率限制：在“帧率设置”页启用，可选 `30`、`60`、`120`、`144`、`240` FPS、自定义 `1～1000` FPS 或“不限制”；支持关闭 VSync，关闭控制或停用 Mod 时恢复原设置。限制功能默认关闭，预设目标为 `60` FPS。
- 暂停与单帧推进：每次推进 `1/60` 秒的游戏时间，之后继续暂停，不受实际渲染帧率影响。
- 暂停 / 恢复、下一帧可分别绑定键盘按键，默认均未绑定，不占用 F8；单按推进一帧，长按可连续推进。
- 连续推进：长按下一帧快捷键 0.35 秒后开始，默认每秒 10 帧，可调为每秒 1～60 帧；可关闭长按连发。
- “启用自动击杀”设置由 UMM 保存；关闭后自动击杀和手动击杀都会被禁用。

## 击杀范围

每次清除只处理同时满足以下条件的对象：

- 当前屏幕可见；
- 属于当前游戏实例（`IsMine`）；
- 存活的敌方 `Mook`；
- 不是英雄。

执行的是游戏原生 `Mook.Death()`，不直接销毁 GameObject，以保留游戏自己的死亡流程和联机同步行为。

## UMM 设置

在 UMM 中启用 `Test Mod` 后：

1. 左侧“速度与动作帧”页包含播放速度、暂停与逐帧查看、快捷键三个分组。
2. “敌人清理”页包含自动清理、手动清理和清理范围；关闭“启用自动击杀”后，自动和手动清敌都会禁用。
3. “镜头跟随”页可启用角色跟随；联机自动选本机第一名玩家，离线可指定 P1～P4。
4. “分辨率”页列出当前显示器支持的宽高，点击按钮立即切换并保存。
5. “帧率设置”页可开关顶部正中的 FPS、绑定显示／隐藏快捷键，并设置帧率上限和 VSync。默认显示 FPS、快捷键未绑定、帧率控制关闭；设置会保存。
6. “作弊”页选择 P1～P4，分别开关无敌、无限技能、自动复活；所选玩家死亡后可点击“立即原地复活”。作弊开关只在本次运行期间生效，不写入配置文件。
7. “语言设置”页可选择 `跟随系统`、`English` 或 `中文`，立即切换显示语言。
8. 侧栏仅保留通用导航；播放状态、暂停时的推进帧数和“恢复播放”操作集中在“速度与动作帧”页。
9. 记住上次使用的分类；除作弊开关外，功能设置会在 UMM 保存时持久化，下一次启动仍然保留。

当前默认设置为启用自动击杀，以便测试；不需要时可以在 UMM 中关闭，也可以通过下面的 MCP API 关闭。

## AI / MCP 调用接口

### 指定玩家作弊

“作弊”页按玩家槽位 P1～P4 分别控制，可提前为尚未加入的槽位启用。“无限生命”现改名为“无敌”，保留免疫常规伤害及粉碎、不消耗复活次数的行为；坠出地图和脚本强制死亡仍可发生。无限技能按当前角色的初始技能次数补充（至少一次），并保留拾取的特殊弹药；不跳过技能动画、持续时间或冷却。

“自动复活”独立于无敌，开启后仍可正常受伤死亡，但不消耗复活次数；死亡后在下一次游戏更新中于死亡位置重新生成该角色。死亡位置按本关首次死亡记录保留，尸体移动不会改变位置，即使尸体已销毁也可复活。“立即原地复活”按钮不要求开启自动复活，只在所选玩家死亡、没有等待原生重生且关卡尚未结束时可用。联机由房主转发请求给目标玩家所属端，角色生成与位置通过原版流程同步。复活仍经过已安装角色 Mod 的生成流程。危险位置（包括地图外）可能导致再次死亡；已经结算的关卡无法通过此按钮恢复。

联机各端需要安装并启用新版 TestMod。任意一端可以修改任意玩家的开关，请求交给房主，通过可靠 RPC 同步。技能和生命次数由玩家所属端通过原版接口更新；房主每秒补发开关状态，供后加入或重新启用 Mod 的队友同步。换人、重生和切换关卡后继续对同一槽位生效。离开联机、房主变更或正常停用任意一端 Mod 时清除作弊开关，下一次启动默认全关。关闭作弊后立即恢复原版消耗规则，已经补充的次数保留。

```csharp
TestMod.Plugin.SetPlayerInvincible(1, true)     // P2：无敌；编号范围 0～3
TestMod.Plugin.SetPlayerInfiniteSpecial(1, true) // P2：无限技能
TestMod.Plugin.SetPlayerAutoRevive(1, true)     // P2：自动原地复活
TestMod.Plugin.RevivePlayer(1)                 // 请求 P2 手动原地复活；返回是否接受请求
TestMod.Plugin.CanRevivePlayer(1)
TestMod.Plugin.IsPlayerInvincibleEnabled(1)
TestMod.Plugin.IsPlayerInfiniteSpecialEnabled(1)
TestMod.Plugin.IsPlayerAutoReviveEnabled(1)
TestMod.Plugin.SetPlayerInvincible(1, false)
TestMod.Plugin.SetPlayerInfiniteSpecial(1, false)
TestMod.Plugin.SetPlayerAutoRevive(1, false)
```

旧的 `SetPlayerInfiniteLives` / `IsPlayerInfiniteLivesEnabled` API 保留为无敌的兼容入口。

### 调速和逐帧查看

在 UMM 的“速度与动作帧”页启用速度控制，选择倍率，然后用“暂停当前画面”和“下一帧”查看动作。“快捷键”分组内点击绑定按钮后按目标键，`Esc` 取消；“清除”取消绑定。暂停、下一帧和显示／隐藏帧率不能使用同一个按键，新绑定会清除其它动作的同键绑定；切换分类会取消尚未完成的绑定。

“快捷键”分组中可开启“长按下一帧快捷键时连续推进”，通过“连续推进速度”滑块设置每秒推进次数，设置会保存。每次按下立即推进一帧，持续按住 0.35 秒后开始按设定速度连续推进；松开后保持暂停。该速度按真实时间计时，独立于播放倍率，每次推进仍为 `1/60` 秒游戏时间，最高受实际渲染帧率限制。切出窗口、开始绑定按键、打开游戏原生暂停菜单、恢复播放或关闭速度控制都会停止长按连发，需要重新按下才能继续。

暂停不会打开游戏暂停菜单。离线时若游戏原生暂停菜单已经打开，需要先关闭再推进；联机的玩家列表菜单不阻止队友发起的步进。每次推进的是一个游戏更新帧，角色动画的一张贴图可能持续多个游戏帧，需要多按几次才能切换动作帧。

暂停时阻止游戏玩法的 `Update`、`LateUpdate`、`FixedUpdate` 回调，保留 UMM、Mod、Steam 回调和网络收发。远端对象仍接收并应用已经到达的同步状态，让单次步进的结果可以在队友画面中显示。速度控制启用时接管原生慢动作；关闭控制、禁用或卸载 Mod 会恢复接管前的时间倍率和步长。暂停状态不保存，下一次启动从设置的倍率播放；倍率、速度开关和按键会保存。

联机所有玩家都需要安装并启用新版 TestMod。任意一端的倍率、暂停、恢复、单帧或长按步进操作都会交给房主，再通过可靠 RPC 广播；房主每秒补发当前状态，供后加入的队友同步。联机连续步进请求逐条排队，低帧率端收到一批请求时也会逐帧执行。关闭速度控制或正常停用任意一端 Mod 会通知各端解除控制。离开联机、切换网络会话或房主变更时取消暂停和待执行步进。

原版联机按对象所有权异步同步，并非锁步模拟；双端操作生效存在网络延迟，暂停后远端显示可能短暂收敛到最后收到的状态。同步的是倍率、暂停和步进请求，不保证跨机器同一时刻更新或完全确定性的逐帧回放；未安装或未启用新版 TestMod 的队友不受控制。

公开 API（游戏内主线程调用）：

```csharp
TestMod.Plugin.SetGameSpeed(0.25f)   // 启用控制并以四分之一速度播放
TestMod.Plugin.SetGamePaused(true)  // 暂停，保留恢复时使用的倍率
TestMod.Plugin.StepOneFrame()       // 请求推进一帧，返回是否接受；之后仍暂停
TestMod.Plugin.SetGamePaused(false) // 按保存的倍率恢复
TestMod.Plugin.SetGameSpeedEnabled(false) // 释放速度控制
TestMod.Plugin.IsGamePaused
TestMod.Plugin.SteppedFrames        // 当前 Mod 实例已完成的推进帧数
```

### 帧率设置

在“帧率设置”页选择常用上限或输入 `1～1000`，会立即启用帧率控制；“不限制”使用 Unity 的无上限目标。帧率显示和帧率控制相互独立，隐藏数字后仍按设置限制帧率。

VSync 可减少画面撕裂，但可能增加输入延迟并覆盖自定义上限。帧率控制默认关闭；启用时默认关闭 VSync，取消勾选则沿用接管前的 VSync 设置。关闭控制、禁用或卸载 TestMod 都会恢复接管前的帧率与 VSync。

```csharp
TestMod.Plugin.SetTargetFrameRate(120)       // 启用控制并设为 120 FPS
TestMod.Plugin.SetTargetFrameRate(-1)        // 不限制帧率
TestMod.Plugin.SetVSyncDisabled(false)       // 使用接管前的 VSync 设置
TestMod.Plugin.SetFrameRateLimitEnabled(false) // 关闭控制并恢复原设置
TestMod.Plugin.SetFrameRateVisible(false)    // 仅隐藏帧率数字
```

### 镜头跟随

```csharp
TestMod.Plugin.SetFocusedCameraEnabled(true) // 启用本机角色跟随
TestMod.Plugin.SetCameraFollowPlayer(1)      // 离线选择 P2；参数范围为 0～3
TestMod.Plugin.IsFocusedCameraEnabled
```

离线玩家编号从 `0` 开始（`0` 为 P1）。联机时设置的玩家编号不参与目标选择，镜头会自动选本机控制的第一名玩家。目标角色死亡时恢复游戏原有的多人镜头行为，角色复活后继续跟随；关闭镜头跟随后也会恢复原生多人镜头，关卡脚本控制镜头时仍由游戏接管。

联机启用时，Mod 使用原版 `AddTemporaryPlayerTarget` RPC，分别把自己在各队友端的镜头跟随贡献指向该端的第一名存活角色；队友端不需要安装 Mod 或开启角色跟随。角色真实坐标和存活状态保持不变。同一端有多名本地玩家时保留该端的多人构图；队友使用原生遥控弹时改为指向其弹体目标。关闭功能、禁用 Mod、角色死亡、关卡完成或脚本镜头接管时清理临时覆盖，角色复活或换人后重新绑定；本机遥控技能优先，并保留其原生临时目标。

已知限制：原版 `CanLookForReposition()` 在存在临时跟随目标时会暂停寻找屏幕下方的自动回位位置，因此此方案不能保证所有玩法行为完全不变。用户已实测一端开启、另一端关闭镜头跟随时各自画面正常，原镜头被拉走问题已结案；完全未加载 TestMod、特殊关卡和原生技能等场景未单独验收，详见镜头问题记录。

`SetGameSpeed(0f)` 等同暂停。倍率 API 接受 `0` 到 `4`，正倍率最小为 `0.01`；非法数值会抛出参数异常。重复请求在同一帧内合并为一次推进。

前提：游戏已经启动、Unity Inspector Mod 已连接、`Test Mod` 已启用。以下 C# 调用会改变游戏状态，只应在用户明确要求测试时执行。

本机游戏使用 `mcp__unity_inspector__execute_code`；5700G 内网游戏使用 `mcp__unity_inspector_remote__execute_code`。两者的 C# 表达式完全相同。

### 查询自动击杀开关

```csharp
TestMod.Plugin.IsAutoKillEnabled
```

返回 `true` 表示允许击杀，返回 `false` 表示功能已关闭。

### 通过 MCP 开关自动击杀

启用：

```csharp
TestMod.Plugin.SetAutoKillEnabled(true)
```

禁用：

```csharp
TestMod.Plugin.SetAutoKillEnabled(false)
```

该设置会立即生效并保存。禁用后，自动清敌不会执行，手动调用也会返回 `0`。

### 立即清除一次

使用对应端点的 `execute_code`，只调用这一条表达式：

```csharp
TestMod.Plugin.KillVisibleEnemiesNow()
```

返回值是本次实际调用 `Mook.Death()` 的数量。返回 `0` 可能表示：开关关闭、Mod 尚未启用、当前没有可见且符合条件的敌人，或调用发生在地图过渡尚未完成时。

### 读取最近一次结果

```csharp
TestMod.Plugin.LastKillCount
```

该值是最近一次清除调用处理的数量；进入新场景时会重置为 `0`。

## 推荐的快速三方图流程

对于已经配置好的本机测试：

1. 启动目标游戏端并等待 Unity Inspector 连接。
2. 使用一次 `quick-online-workshop.cs` 进入预设 Workshop 三方图。
3. 不要在地图刚加载后连续调用 `list_enemies`、`game_state` 等查询；自动击杀由 `Test Mod` 在游戏帧内自行执行。
4. 如果测试需要手动补杀，只调用一次 `TestMod.Plugin.KillVisibleEnemiesNow()`。
5. 需要证据时，再读取 `TestMod.Plugin.LastKillCount` 或 `TestMod.Plugin.IsAutoKillEnabled`。

自动击杀存在的目的就是避开“地图已经进入，但 AI 还在等待 MCP 查询”的延迟窗口。MCP 负责启动、联机和必要的最终确认，不应成为自动清敌的关键路径。

## 稳定对象与程序集名称

- Mod ID：`TestMod`
- 程序集：`TestMod.dll`
- 入口：`TestMod.Plugin.Load`
- 常驻 GameObject：`TestMod`
- 行为组件：`TestMod.TestModBehaviour`
- 项目目录：`D:\Study\C#\Broforce-Mods\TestMod`

## 本机安装目录

```text
E:\SteamLibrary\steamapps\common\Broforce\r2mod\Broforce\profiles\Broforce\UMM\Mods\TestMod
```

发布目录：

```text
D:\Study\C#\Broforce-Mods\TestMod\Release\UMM\Mods\TestMod
```

完整安装包为 `Release/TestMod.zip`，包内保留 `UMM/Mods/TestMod/` 安装层级，包含 `TestMod.dll`、`Info.json` 与独立的安装说明。安装步骤见 [Release/README.md](Release/README.md)。`obj/`、`bin/` 仅供编译与测试，不作为最终安装物。

## 维护提示

使用 `powershell -File .\TestMod\BuildAndDeploy.ps1` 编译、打包并部署到本机及 `5700G` 的 `UMM\Mods\TestMod`；加 `-SkipDeploy` 只编译和打包。脚本读取本地 `LocalBroforcePath.props` 的依赖路径，使用 .NET 3.5 编译器。项目构建也会生成同样的发布包；仅重打现有 DLL 可执行 `powershell -File .\TestMod\Package.ps1`，不会部署或启动游戏。

问题、实现和验收记录见[问题记录索引](issues/README.md)。

原 FrameRateLimiter 功能已整合进“帧率设置”，只需安装 TestMod。历史材料、旧路径映射和独立项目清理状态见[帧率限制迁移说明](docs/FRAME-RATE-MIGRATION.md)。

- 修改源码后需要重新编译 `TestMod.dll`，并覆盖本机或目标测试端 UMM 目录中的 DLL。
- DLL 更新后需要重启游戏，正在运行的 Unity 进程不会自动加载新程序集。
- 不要同时保留旧的 `ScreenEnemyKiller` 部署，否则旧 Mod 可能继续执行旧的自动击杀逻辑。
