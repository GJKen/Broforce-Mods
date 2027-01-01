# Custom Map Multiplayer

> [中文](README.md)

Makes it easier to play Workshop maps together in the Steam version of Broforce, with fixes for selected multiplayer damage, world-state, and visual issues.

<a id="current-status"></a>

Version **0.5.19**, world protocol **40**. All players need matching versions and builds.

### 0.5.19 Release Notes

- Restored the offline Workshop cache for FRP Direct. The user confirmed cached-map multiplayer after both normal Steam startup and startup without Steam; this does not verify every cache failure or map combination.
- Improved Desperabro slide, cross-owner projectile deflection, and performance-effect synchronization. Fixed brief simultaneous expiry of replica dance and linked stun timers; ending snapshots clear them immediately, and interrupted renewals still expire within a bounded time.
- Restored GR666 resurrection, shields, and resurrection flashes; aligned Mook blind/fear timers and prevented repeated blindness on dead Mooks.
- Reduced death-notification waiting for ready hero replicas while preserving native ordering for incomplete spawns.
- Fixed FRP end-of-campaign return and residual input after closing chat. Existing Workshop subscription recovery, Steam auto-rejoin, map-load retries, and member notices remain.
- Reused world snapshots and decompression buffers, reduced copying before compression, and consolidated repeated state reads. No FPS or GC improvement is claimed.

Desperabro and death notifications have controlled two-peer runtime results over FRP Direct on a LAN; see the [world-state record (Chinese)](issues/ISSUES-2026-11-12-联机世界对象状态对齐.md), [death-notification record (Chinese)](issues/ISSUES-2026-12-30-角色死亡通知延迟.md), and [Workshop record (Chinese)](issues/ISSUES-2026-09-04-Workshop缺图仍进入加载动画.md). Those runtime results used the repaired sources before the version bump. Version 0.5.19 was rebuilt and checked for source, DLL, and ZIP consistency without another two-peer runtime test. Public-network, high-latency, long-session, all-character, and frame-by-frame visual coverage remain incomplete; runtime state checks do not replace user visual acceptance. Existing boss-laser, flesh terrain, bone worm, boss fire rain, and fireball timeline fixes and user acceptance remain; see the [hell-object record (Chinese)](issues/ISSUES-2026-12-06-地狱骨虫血肉块与首领火雨分歧.md). Heroes retain native projectiles and muzzle flashes.

## Main Features

| Feature | What it does |
| --- | --- |
| Steam multiplayer | Uses the game's existing Steam rooms and invitations |
| Workshop maps | Select subscribed maps, search, save favorites, and view recently played maps |
| Follow the host's map | Joining players adopt the host's map settings without copying the map ID |
| Change maps in the same room | The host selects another map in CMM and switches everyone to its first level |
| Multiplayer information and chat | Shows player latency in the Esc menu and supports Chinese input and long messages |
| Multiplayer options | Prioritizes melee when players overlap and corrects selected abnormal respawn positions |
| AFK spectator mode | Lets you leave temporarily and return, with a separate automatic AFK setting |
| FRP Direct | An optional connection method, disabled by default |

## Installation and First Run

1. All players install `r2modman`, create or select the default Broforce profile, and install UMM in that profile. Start the game once to confirm that UMM loads.
2. Import this project's [CustomMapMultiplayer.zip](Release/CustomMapMultiplayer.zip) through r2modman > Settings > Profile > Import local mod. The ZIP includes the DLL and `Info.json` under `UMM\Mods\CustomMapMultiplayer`.
3. Configure the Workshop map and injection options:
   - Both players must subscribe to and download the same Workshop map beforehand. Enable Workshop map injection on the separate `Workshop Map Configuration` page in the left-hand list.
   - The host can enter a numeric Workshop ID or click the subscribed-map selection button. The campaign name may be left blank; the default scene is `Test Evan2`. Change it when using another scene.
   - The map selection page supports title/ID search, all maps, recent multiplayer maps, starred maps, refresh, and favorites. In the starred filter, an `×` appears beside the tab when starred maps exist; it clears all stars without unsubscribing from Steam. Selecting a map changes only the Workshop ID, leaving campaign and scene names unchanged. Use the upper-right `X` to return to configuration.
   - Joining players do not need to enter the Workshop ID. The host's published map ID is adopted when joining, even if a different ID is saved locally.
   - If a joining player has not subscribed to the host's map, a clickable notice appears in the upper-right corner for 10 seconds. Click it to open the host map's page in the Steam overlay and subscribe. The mod detects the subscription and automatically rejoins the same room. No manual rejoin or game restart is needed. The Steam in-game overlay must be enabled.
   - The Mod does not subscribe or search the community. Broforce and Steam APIs handle downloads; switching maps in a room first reads the subscribed map's content. To return to official maps, disable Workshop injection and FRP Direct, leave the current room, and create a new official Arcade online lobby.
   - Configuration illustration:

     ![UMM settings](https://github.com/user-attachments/assets/a39d9e2c-c5e0-48fd-a3a4-67731b9a61c8)

4. Either player creates an online lobby in Arcade mode; the other finds and joins the room.

## UMM Settings Panel

Use the list on the left to select a page; its options appear on the right.

- **Workshop Map Configuration**: Map injection, selection, search, favorites, and recently played maps.
- **Multiplayer Options**: Melee priority when players overlap, Workshop respawn-position repair, and automatic AFK.
- **Player join/leave notifications**: Enable in Multiplayer Options to show player names when others enter or leave. Off by default; each device controls its own display.
- **FRP Direct**: Host or Client role and direct-connection settings.
- **Language**: Follow system, English, or Chinese.
- **Diagnostic Logs**: Diagnostic session ID, log presets, and diagnostic categories.

Melee priority is enabled by default. When players overlap, pressing melee performs the character's melee action instead of an automatic high five. Disable it to restore native behavior.

The respawn-position repair addresses selected abnormal direct-entry positions while preserving native checkpoint, rescue, cage, transport, and parachute spawns.

### Map leaderboard

Open Map leaderboard from a custom map's Esc menu, or query the selected map from CMM's map settings or subscribed-map page without entering it. The window accepts subscribed maps, Workshop IDs, and Workshop links. Queries preserve the current level and room map configuration and never submit scores. A logged-in Steam client is required.

Global and Friends views show global rank, player name, and best total campaign time with millisecond precision, with 20 players per page, page jumps, Find my rank, and Refresh. Finding your rank scrolls to your highlighted row. Left / Right changes pages, Up / Down goes to the first / last page, and Enter submits the focused field; arrow keys retain normal editing behavior in text fields. In-game, Esc returns from map selection to the leaderboard, then to the pause menu.

In the 64-bit Windows game, hovering over a player row shows the system link hand. Clicking anywhere on that row opens the player's Community profile in the Steam overlay.

Targeted local tests passed through the settings entry and in a FRP host game. Joining players and additional scenarios remain untested; see the [issue record (Chinese)](issues/ISSUES-2026-12-08-排行榜定位闪退与玩家主页.md).

### AFK

The Esc menu offers an immediate AFK button when at least two participants are in the room. It affects only the local player and does not automatically return them to play.

Returning after entering AFK alive restores the character normally. Returning in the same level after entering AFK dead preserves the death state and portrait; normal rescue or the next round is still required.

Each player controls automatic AFK independently. If both players want to avoid automatic spectator mode while idle, both must disable automatic AFK on their own clients. This setting is independent of the manual AFK button.

See [AFK behavior](docs/AFK.md).

## FRP Direct

When official multiplayer has very high latency, FRP Direct is an alternative to consider.

The host selects **Host** and joining players select **Client**. A working server-side UDP forward and the correct address, ports, and room password are required. Maps must still be subscribed to and downloaded through Steam.

Joining players do not automatically connect to the saved server address on game startup. Open or refresh the room list, or click `↻` beside the address, to start connecting. After three consecutive failed attempts, an error notification appears and retries stop; refresh manually once the host is online. The `↻` button uses the address and password currently entered. For LAN play, the address can be left blank to discover the host through the room list.

Three-machine basic FRP multiplayer has been verified; four-machine play and complete capacity boundaries remain unverified. **FRP does not support host migration**: the host leaving ends the room. This FRP restriction does not describe ordinary Steam rooms.

See [networking and rooms](docs/NETWORKING.md) for configuration.

## Known Limits

Some skills, independent forms, attack directions, and mechanism combinations remain unverified. Some projectiles and follow-up skill effects also lack complete verification; untested cases are not necessarily defects.

Custom-character adaptation was outside this round; Aquabro's existing implementation and historical acceptance remain.

Historical level-transition, black-screen, and joining issues retain their records. They should be assessed against actual subsequent incidents, rather than assumed to reproduce in the current version. Complete coverage of every character, mechanism, or long session is not claimed.

## Common Questions

**What if I cannot join a room or load the map?**

First check that both players have the same Mod build and have subscribed to and downloaded the same map. Look for a missing-subscription message. Avoid repeatedly joining during map loading. If the issue continues, record the screen each player is on and the actions that led to it.

**How do I return to the original online Arcade mode?**

Each player should complete these steps on their own client:

1. Leave the current room and return to the main menu.
2. Open **CustomMapMultiplayer** in UMM. Disable **Workshop map injection** on the **Workshop Map Configuration** page, then disable direct connections on the **FRP Direct** page.
3. From the main menu, open **Arcade**, select a difficulty, then choose **Online**. Create or join a regular Steam room to play the original levels.

Disabling these options does not immediately switch the map being played. Leave the old room before entering the original online flow again.

**Where are the logs?**

1. Open **CustomMapMultiplayer** in UMM, select **Diagnostic Logs** in the left-hand list, and click **Open diagnostic log directory**. This opens the folder actually used by the local game; logs are stored separately from the Mod's DLL installation directory.
2. Sort by modification time and collect the matching pair for the incident: `diagnostics-*.log` contains ordinary events, and `diagnostics-*.trace.log` contains trace output. Include both files even if one is zero bytes.
3. Plugin startup and subsequent room creation or joining generate separate logs. Use the incident time and the host/client identifier in the filename to select the files for the affected room. For multiplayer issues, the host and joining player should each open their local folder and provide logs from the same reproduction.
4. When reproducing an issue again, first select a suitable **Diagnostic log preset**, such as **Join / Rejoin**, **AFK / Failure**, or **Workshop**. Use **Full** when more detailed tracing is requested. Both players can also enter the same **Diagnostic session ID** before creating or joining the room to make the files easier to correlate.

Include the map title or Workshop ID, level, each player's host/client role and character, reproduction steps, what each player saw, and the approximate incident time. See [diagnostic logs (Chinese)](docs/DIAGNOSTICS.md) for more details.

## Further Reading

- [Workshop maps and multiplayer](docs/WORKSHOP.md) · [Networking and rooms](docs/NETWORKING.md)
- [AFK spectator mode](docs/AFK.md) · [Chinese chat](docs/CHAT.md)
- [Diagnostic logs](docs/DIAGNOSTICS.md) · [Testing and acceptance](docs/TESTING.md)
- [Issue records](issues/README.en.md) · [World-sync fixes and verification scope](docs/TESTING.md#世界同步复核与验证范围)
- [Developer documentation index](docs/DEVELOPMENT.md) · [Architecture and code responsibilities](docs/ARCHITECTURE.md)
- [Custom menu button development](docs/CUSTOM-MENU-BUTTONS.md) · [Build and deployment](docs/BUILD.md)
- [Material index and historical path mappings](docs/MATERIALS.md)
