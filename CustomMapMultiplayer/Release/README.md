# Custom Map Multiplayer

Play Steam Workshop maps with friends in Broforce using the game's existing Steam lobbies and invitations. Browse your subscribed maps, follow the host's map selection, and use additional multiplayer fixes and options.

**The host and every joining player must install the same release of this mod. Every joining player must also subscribe to and download the exact same Steam Workshop map as the host before joining.**

**Complete installation, configuration, and usage instructions are available on [GitHub (English)](https://github.com/GJKen/Broforce-Mods/blob/main/CustomMapMultiplayer/README.en.md).** [中文完整说明](https://github.com/GJKen/Broforce-Mods/blob/main/CustomMapMultiplayer/README.md) | [Report a bug](https://github.com/GJKen/Broforce-Mods/issues)

## Requirements

- The Steam version of Broforce.
- [Unity Mod Manager (UMM)](https://thunderstore.io/c/broforce/p/UMM/UMM/) and [RocketLib](https://thunderstore.io/c/broforce/p/RocketLib/RocketLib/) are required. **Every player must install and enable both dependencies; this mod cannot run without them.**

## Quick Start

1. In r2modman, select Broforce and install **UMM**, **RocketLib**, and **CustomMapMultiplayer** in your chosen profile. Make sure all three are enabled, then launch the game with **Start modded**.
2. The host shares the map's Steam Workshop link or ID. **Every joining player must subscribe to that same map and wait for its download to finish before joining.** The host must have it subscribed and downloaded too.
3. Open Custom Map Multiplayer's settings in UMM. On each machine, select **Workshop Map Settings** and enable Workshop map injection.
4. The host selects a subscribed map in the map browser or enters its numeric Workshop ID. Joining players do not need to enter the ID in the mod settings: it is filled from the host's selection. This does not subscribe to or transfer the map for them.
5. The host opens **Arcade** in the game's main menu and creates an **online** room. Other players join that room from the game's room list or accept the host's Steam invitation.

Usually, leave the campaign name empty and the scene set to `Test Evan2`. Change these only when the map requires different settings. Selecting a map in the browser changes its Workshop ID; it does not change the campaign or scene fields.

The mod does not automatically subscribe to Workshop maps. Steam and Broforce handle map downloads. A missing-subscription notice lasts 10 seconds. Click it to open the host map's Workshop page in the Steam overlay and subscribe. The mod detects the subscription and automatically rejoins the same room. No manual rejoin or game restart is needed. The Steam in-game overlay must be enabled.

## Features

- **Subscribed-map browser:** Search by title or ID, save favorites, and revisit recently played multiplayer maps.
- **Switch maps in the same room:** Once everyone has entered a Workshop map, the host can select another map in CMM and click **Switch to selected map**. All members must have the target map installed; a failed readiness check keeps the current map.
- **Follow the host's map settings:** Joining players use the host's Workshop map ID automatically. They must still subscribe to and download the host's map themselves.
- **Player latency:** View connection latency in the in-game Esc player list.
- **Optional join/leave notifications:** Enable in Multiplayer Options to show who entered or left the room. Off by default; each player controls their own notifications.
- **Improved chat:** Chinese text input and support for long messages.
- **Multiplayer options:** Prioritize melee over automatic high fives when players overlap, and correct selected abnormal Workshop respawn positions.
- **AFK spectator mode:** Temporarily step away and return. Automatic AFK is a separate setting controlled by each player; returning from AFK does not revive a player who was already dead.
- **English and Chinese settings:** Choose a language or follow the system language.

### Multiplayer Fixes

Includes targeted fixes for selected cases of:

- Missing or duplicate damage across players, and incorrect damage/death ordering.
- Mine detonation and countdown differences.
- Missing grenade and hit effects, and mismatched damaged scenery or collision states.
- Persistent statuses and active effects not restoring correctly when a player joins mid-game.
- Invisible captives after cage destruction, gun-emplacement driver state differences, and spear impact-position or ending-effect differences.
- Desperabro's companions not ending their performance or updating their positions correctly for other players.
- BroveHeart's skill failing to activate for other players, including when using the last charge.
- Bone worm head/body divergence, flesh terrain regeneration and destruction effects, boss fire rain, and red boss-laser ground impacts, width, and eye glow.

See the [issue records](https://github.com/GJKen/Broforce-Mods/blob/main/CustomMapMultiplayer/issues/README.en.md) for details and verification scope.

### FRP Direct

When official multiplayer has very high latency, FRP Direct is an alternative to consider.

The host selects **Host** and joining players select **Client**. A working server-side UDP forward and the correct address, ports, and room password are required. Maps must still be subscribed to and downloaded through Steam.

Clients do not connect to the saved server address at startup. Open or refresh the room list, or click `↻` beside the address, to connect. After three consecutive failed attempts, an error notification appears and automatic retry stops; refresh manually once the host is online. The address button uses the current address and password. For LAN play, leave the address empty and discover the host through the room list.

Three-machine basic FRP multiplayer has been verified; four-machine play and player-limit edge cases remain unverified. **FRP does not support host migration:** the host leaving ends the FRP room. This restriction applies to FRP Direct, not ordinary Steam rooms.

See the [FRP setup guide on GitHub (Chinese)](https://github.com/GJKen/Broforce-Mods/blob/main/CustomMapMultiplayer/docs/NETWORKING.md) for configuration.

## 0.5.19 Release Notes / 更新说明

Version **0.5.19**, world protocol **40**. All players need matching versions and builds.

- Restored the offline Workshop cache for FRP Direct. The user confirmed cached-map multiplayer after both normal Steam startup and startup without Steam; this does not verify every cache failure or map combination.
- Improved Desperabro slide, cross-owner projectile deflection, and performance-effect synchronization. Fixed brief simultaneous expiry of replica dance and linked stun timers; ending snapshots clear them immediately, and interrupted renewals still expire within a bounded time.
- Restored GR666 resurrection, shields, and resurrection flashes; aligned Mook blind/fear timers and prevented repeated blindness on dead Mooks.
- Reduced death-notification waiting for ready hero replicas while preserving native ordering for incomplete spawns.
- Fixed FRP end-of-campaign return and residual input after closing chat. Existing Workshop subscription recovery, Steam auto-rejoin, map-load retries, and member notices remain.
- Reused world snapshots and decompression buffers, reduced copying before compression, and consolidated repeated state reads. No FPS or GC improvement is claimed.

Desperabro and death notifications have controlled two-peer runtime results over FRP Direct on a LAN. Those results used the repaired sources before the version bump. Version 0.5.19 was rebuilt and checked for source, DLL, and ZIP consistency without another two-peer runtime test. Public-network, high-latency, long-session, all-character, and frame-by-frame visual coverage remain incomplete; runtime state checks do not replace user visual acceptance. Existing boss-laser, flesh terrain, bone worm, boss fire rain, and fireball timeline fixes and user acceptance remain. Heroes retain native projectiles and muzzle flashes. Compatibility with custom characters is not guaranteed. See the [issue records](https://github.com/GJKen/Broforce-Mods/blob/main/CustomMapMultiplayer/issues/README.en.md) for verification scope.

当前版本 **0.5.19**，世界协议 **40**。所有玩家须使用相同版本与构建。

- 接回 FRP Direct 的 Workshop 离线缓存。用户已确认通过正常 Steam 启动和绕过 Steam 启动均可使用缓存联机；不代表所有缓存异常或地图组合均已验证。
- 完善 Desperabro 膝滑、跨端弹丸反弹及演奏效果同步，修复副本舞蹈与关联眩晕短暂同时归零；结束快照立即清除状态，停止续传后也会有限归零。
- 恢复 GR666 复活、护盾与复活白闪同步，对齐 Mook 失明、恐惧计时，并保护死亡 Mook 不被重复施加失明。
- 减少已就绪英雄副本的死亡通知等待，保留未完成出生对象的原生处理顺序。
- 修复 FRP 通关返回与聊天关闭后残留输入，保留既有 Workshop 缺图订阅恢复、Steam 自动重入、地图加载重试及成员通知。
- 复用世界快照和解压缓冲，减少压缩前复制及重复状态读取；未据此宣称 FPS 或 GC 改善。

Desperabro 与死亡通知已有 FRP Direct 内网双端受控实机结果。这些结果来自升级版本号前的修复源码；0.5.19 重新构建后核对源码、DLL 和 ZIP 一致性，未新增双端实机复验。公网、高延迟、长时间、全部角色与逐帧视觉一致性仍未完整覆盖，实机状态检查不代替用户人工视觉验收。既有首领激光、血肉地形、骨虫、首领火雨及火球时间线修复与用户验收继续保留，英雄继续使用原生弹体与原生枪口，不保证自定义角色兼容性。验收边界见[问题索引](https://github.com/GJKen/Broforce-Mods/blob/main/CustomMapMultiplayer/issues/README.md)。

## Troubleshooting and Support

- **Joining or loading fails:** Check that everyone has the same mod release and has subscribed to and downloaded the host's map. Check for a missing-subscription notice, and avoid repeatedly clicking Join while the map is loading.
- **Returning to official maps:** Disable Workshop map injection and FRP Direct, leave the room, and create a new official Arcade online lobby. Changing the settings does not immediately switch the current map.
- **Disabling automatic AFK:** Each player must turn it off on their own client under **Multiplayer Options**. The manual AFK option remains available independently.

To [report a problem on GitHub](https://github.com/GJKen/Broforce-Mods/issues), include:

- Your mod version and Workshop map link or ID.
- Which player hosted, the characters used, and the steps to reproduce the issue.
- What the host and joining players each saw.
- Logs from the same reproduction on both machines. Open their location through UMM's **Diagnostic Logs** page.
