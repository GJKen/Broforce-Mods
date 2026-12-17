using System;
using UnityEngine;

namespace CustomMapMultiplayer
{
    internal sealed class SettingsUiText
    {
        internal string MultiplayerOptions;
        internal string MultiplayerOptionsIntro;
        internal string WorkshopMapSettings;
        internal string FrpDirect;
        internal string Language;
        internal string DiagnosticLogs;
        internal string WorkshopIntro;
        internal string WorkshopHostLabel;
        internal string WorkshopHostHelp;
        internal string WorkshopJoinLabel;
        internal string WorkshopJoinHelp;
        internal string WorkshopEnabled;
        internal string WorkshopDisabled;
        internal string WorkshopEnabledHelp;
        internal string WorkshopDisabledHelp;
        internal string AfkEnabled;
        internal string AfkDisabled;
        internal string AfkHelp;
        internal string OverlapMeleeEnabled;
        internal string OverlapMeleeDisabled;
        internal string OverlapMeleeHelpEnabled;
        internal string OverlapMeleeHelpDisabled;
        internal string WorkshopDropInRespawnFixEnabled;
        internal string WorkshopDropInRespawnFixDisabled;
        internal string WorkshopDropInRespawnFixHelp;
        internal string OnlineKickFixEnabled;
        internal string OnlineKickFixDisabled;
        internal string OnlineKickFixHelp;
        internal string RoomMemberNotificationsEnabled;
        internal string RoomMemberNotificationsDisabled;
        internal string RoomMemberNotificationsHelp;
        internal string RoomMemberJoinedNotice;
        internal string RoomMemberLeftNotice;
        internal string ManualAfkButton;
        internal string LeaderboardTitle, LeaderboardClose, LeaderboardLocalMap, LeaderboardMapInput;
        internal string LeaderboardView, LeaderboardCurrentMap, LeaderboardInvalidId, LeaderboardBestOnly;
        internal string LeaderboardGlobal, LeaderboardMine, LeaderboardRefresh, LeaderboardParticipants;
        internal string LeaderboardEmpty, LeaderboardProfileHelp, LeaderboardPrevious, LeaderboardNext;
        internal string LeaderboardPage, LeaderboardJump;
        internal string LeaderboardPickMap, LeaderboardOpenSelected, LeaderboardMapPickerIntro;
        internal string LeaderboardFriends, LeaderboardFriendsHelp, LeaderboardFriendsParticipants, LeaderboardFriendsEmpty;
        internal string LeaderboardFirst, LeaderboardLast;
        internal string[] LeaderboardColumns, LeaderboardStates;
        internal string AfkEnteredNotice;
        internal string ManualAfkSinglePlayerNotice;
        internal string WorkshopNotice;
        internal string WorkshopSubscriptionMissingNotice;
        internal string WorkshopSubscriptionRecoveredNotice;
        internal string WorkshopOverlayUnavailableNotice;
        internal string WorkshopId;
        internal string WorkshopCampaignName;
        internal string WorkshopCampaignNameHelp;
        internal string WorkshopScene;
        internal string WorkshopSceneHelp;
        internal string WorkshopStatusRefreshingKicker;
        internal string WorkshopStatusRefreshing;
        internal string WorkshopStatusRefreshingDetail;
        internal string WorkshopStatusEmptyKicker;
        internal string WorkshopStatusEmpty;
        internal string WorkshopStatusUnavailableKicker;
        internal string WorkshopStatusUnavailable;
        internal string WorkshopStatusUnavailableDetail;
        internal string WorkshopTitleReadFailed;
        internal string WorkshopRefreshTooltip;
        internal string WorkshopMapSelectLabel;
        internal string WorkshopMapSelectionIntro;
        internal string WorkshopSwitchButton;
        internal string WorkshopSwitchHelp;
        internal string WorkshopSwitchChecking;
        internal string WorkshopSwitchPreparing;
        internal string WorkshopSwitchLoading;
        internal string WorkshopSwitchFailed;
        internal string WorkshopSwitchNotReady;
        internal string WorkshopSwitchMissingSubscription;
        internal string WorkshopSwitchDetailsFailed;
        internal string WorkshopSwitchDownloadFailed;
        internal string WorkshopSwitchReadFailed;
        internal string WorkshopSwitchLeft;
        internal string WorkshopSwitchJoined;
        internal string WorkshopSwitchTimedOut;
        internal string WorkshopSwitchSessionChanged;
        internal string WorkshopMapCloseTooltip;
        internal string WorkshopMapSelectionCurrent;
        internal string WorkshopMapSelectionManual;
        internal string WorkshopMapSelectionNone;
        internal string WorkshopMapSearch;
        internal string WorkshopMapFilterAll;
        internal string WorkshopMapFilterRecent;
        internal string WorkshopMapFilterFavorites;
        internal string WorkshopMapSelectionCount;
        internal string WorkshopMapSelectionEmpty;
        internal string WorkshopMapFavoriteTooltip;
        internal string WorkshopMapUnfavoriteTooltip;
        internal string WorkshopMapClearFavoritesTooltip;
        internal string WorkshopMapSearchClearTooltip;
        internal string WorkshopMapManualSelection;
        internal string WorkshopMapNoSelection;
        internal string WorkshopMapEnterId;
        internal string WorkshopMapTitleLoading;
        internal string WorkshopMapTitleUnavailable;
        internal string WorkshopManualIdHelpReady;
        internal string WorkshopManualIdHelpRefreshing;
        internal string WorkshopManualIdHelpEmpty;
        internal string WorkshopMapStatusInstalledReadable;
        internal string WorkshopMapStatusNotInstalled;
        internal string WorkshopMapStatusCampaignUnreadable;
        internal string WorkshopIdPrefix;
        internal string WorkshopAdvancedTitle;
        internal string FrpIntro;
        internal string FrpEnabled;
        internal string FrpDisabled;
        internal string FrpEnabledHelp;
        internal string FrpDisabledHelp;
        internal string FrpRole;
        internal string FrpRoleHelp;
        internal string FrpClientCannotHost;
        internal string FrpRoomFullNotice;
        internal string FrpRoomUnavailableNotice;
        internal string FrpJoinFailedNotice;
        internal string FrpJoinTimedOutNotice;
        internal string Host;
        internal string Client;
        internal string LocalUdpPort;
        internal string FrpPlayerLimit;
        internal string FrpServerEndpoint;
        internal string FrpRefreshTooltip;
        internal string FrpRoomPassword;
        internal string FrpStatus;
        internal string FrpStatusLanReady;
        internal string FrpStatusDisabled;
        internal string FrpStatusListening;
        internal string FrpStatusWaiting;
        internal string LanguageIntro;
        internal string[] LanguageChoices;
        internal string DiagnosticsIntro;
        internal string DiagnosticSessionId;
        internal string DiagnosticLabel;
        internal string OpenLogDirectory;
        internal string PerformanceTelemetryEnabled;
        internal string PerformanceTelemetryDisabled;
        internal string PerformanceTelemetryHelp;
        internal string DiagnosticLogPreset;
        internal string[] DiagnosticPresets;
        internal string DiagnosticCategories;
        internal string[] DiagnosticCategoryLabels;
    }

    internal static class SettingsUiLocalization
    {
        private static readonly SettingsUiText English = new SettingsUiText
        {
            MultiplayerOptions = "Multiplayer Options",
            MultiplayerOptionsIntro = "Configure player behavior in online games.",
            WorkshopMapSettings = "Workshop Map Settings",
            FrpDirect = "FRP Direct",
            Language = "Language",
            DiagnosticLogs = "Diagnostic Logs",
            WorkshopIntro = "Configure Workshop maps for online games.",
            WorkshopHostLabel = "Host:",
            WorkshopHostHelp = "Use the selected Workshop map when creating the room.",
            WorkshopJoinLabel = "Joining player:",
            WorkshopJoinHelp = "Use the host's published map when joining; the local ID does not override it.",
            WorkshopEnabled = "Enabled Workshop map injection",
            WorkshopDisabled = "Disabled Workshop map injection",
            WorkshopEnabledHelp = "Arcade online games use the configured Workshop map.",
            WorkshopDisabledHelp = "Official online map selection remains unchanged.",
            AfkEnabled = "Enabled automatic AFK spectator mode",
            AfkDisabled = "Disabled automatic AFK spectator mode",
            AfkHelp = "When disabled, online players are not sent to spectator mode by inactivity; manual AFK remains available.",
            OverlapMeleeEnabled = "Enabled melee overrides player-overlap high-five",
            OverlapMeleeDisabled = "Disabled player-overlap high-five",
            OverlapMeleeHelpEnabled = "Pressing melee while players overlap starts the selected bro's melee instead of an automatic high-five.",
            OverlapMeleeHelpDisabled = "Pressing melee while players overlap keeps Broforce's automatic high-five behavior.",
            WorkshopDropInRespawnFixEnabled = "Enabled Workshop drop-in respawn position fix",
            WorkshopDropInRespawnFixDisabled = "Disabled Workshop drop-in respawn position fix",
            WorkshopDropInRespawnFixHelp = "Corrects abnormal DropInDuringGame positions only after a stable direct Workshop spawn; transport, parachute, checkpoint, rescue, and cage spawns remain native.",
            OnlineKickFixEnabled = "Enabled native online kick fixes and optimizations",
            OnlineKickFixDisabled = "Disabled native online kick fixes and optimizations",
            OnlineKickFixHelp = "A joining player cannot kick the host through the native online kick flow. When enabled, the host's own kick prompt and kick explosion damage are removed; the host can still kick joining players, and the result is synchronized to everyone.",
            ManualAfkButton = "Enter AFK now",
            LeaderboardTitle = "Map leaderboard",
            LeaderboardClose = "Close · Esc",
            LeaderboardLocalMap = "Local custom map",
            LeaderboardMapInput = "Workshop ID or Steam Workshop link",
            LeaderboardView = "View",
            LeaderboardCurrentMap = "Current map",
            LeaderboardInvalidId = "Enter a valid Workshop ID or steamcommunity.com Workshop link.",
            LeaderboardBestOnly = "Each player's best total campaign time · Fastest first · 20 players per page",
            LeaderboardGlobal = "Global",
            LeaderboardFriends = "Friends",
            LeaderboardFriendsHelp = "Ranked Steam friends and you · Global ranks · 20 players per page",
            LeaderboardFriendsParticipants = "Friends leaderboard · {0:N0} ranked players",
            LeaderboardFriendsEmpty = "Neither you nor your Steam friends have a submitted time for this map.",
            LeaderboardPickMap = "Subscribed maps",
            LeaderboardOpenSelected = "View leaderboard",
            LeaderboardMapPickerIntro = "Choose a subscribed map to view its leaderboard. This does not switch the level or change your room's selected map.",
            LeaderboardFirst = "↑ / First",
            LeaderboardLast = "Last / ↓",
            LeaderboardMine = "Find my rank",
            LeaderboardRefresh = "Refresh",
            LeaderboardParticipants = "{0:N0} ranked players",
            LeaderboardEmpty = "No times have been submitted to this leaderboard yet.",
            LeaderboardProfileHelp = "Click anywhere on a player row to view their Steam profile in the Steam overlay",
            LeaderboardPrevious = "← / Previous",
            LeaderboardNext = "Next / →",
            LeaderboardPage = "Page {0:N0} / {1:N0}",
            LeaderboardJump = "Go",
            LeaderboardColumns = new[] { "Rank", "Player", "Best time" },
            LeaderboardStates = new[] {
                "This local map has no Workshop ID. Enter a Workshop ID or link to view a leaderboard.",
                "Loading leaderboard…", "", "No time leaderboard exists for this Workshop map.",
                "Steam is unavailable. Sign in to Steam, then refresh.",
                "Could not load the leaderboard. Please refresh to retry.",
                "You have no submitted time for this map. Browse the global pages to see other players.",
                "The request timed out. Check your Steam connection, then refresh." },
            AfkEnteredNotice = "Entered AFK spectator mode",
            ManualAfkSinglePlayerNotice = "AFK is unavailable while you are the only player in the room.",
            WorkshopNotice = "When using a Workshop map, all players must use the same Mod build and subscribe to the same map.\nThe host enters the numeric Workshop ID.\nAfter joining, the joining player uses the host's Workshop ID; this setting can be ignored.",
            WorkshopSubscriptionMissingNotice = "Host map {id} is not subscribed\nClick here to subscribe\nAuto-rejoin after subscribing. No restart needed.",
            WorkshopSubscriptionRecoveredNotice = "Subscribed to host map {id}\nAutomatically rejoining the room...",
            WorkshopOverlayUnavailableNotice = "Steam overlay is unavailable. Enable the Steam in-game overlay to open the Workshop page inside the game.",
            WorkshopId = "Workshop ID",
            WorkshopCampaignName = "Workshop campaign name (optional)",
            WorkshopCampaignNameHelp = "Optional override for the campaign name sent with the Workshop map. Usually leave it empty.",
            WorkshopScene = "Custom level scene",
            WorkshopSceneHelp = "Usually leave Test Evan2 unchanged.\nChange it only when the map author provides a different Unity scene name.",
            WorkshopStatusRefreshingKicker = "Refreshing subscribed items",
            WorkshopStatusRefreshing = "Checking subscribed items and local campaign files...",
            WorkshopStatusRefreshingDetail = "Workshop titles can be filled in after Steam details finish loading.",
            WorkshopStatusEmptyKicker = "No subscribed Workshop items",
            WorkshopStatusEmpty = "{subscribed} subscribed items returned.",
            WorkshopStatusUnavailableKicker = "Workshop data unavailable",
            WorkshopStatusUnavailable = "The local Workshop list could not be read.",
            WorkshopStatusUnavailableDetail = "Manual Workshop ID input remains available.",
            WorkshopTitleReadFailed = "Some Workshop titles could not be read; their full IDs remain available.",
            WorkshopRefreshTooltip = "Refresh subscribed Workshop maps",
            WorkshopMapSelectLabel = "Choose a subscribed map",
            WorkshopMapSelectionIntro = "Choose a subscribed Workshop map. In an active room, the host can then use Switch map to take everyone to it.",
            WorkshopSwitchButton = "Switch to selected map",
            WorkshopSwitchHelp = "After entering a Workshop map, only the host can switch everyone to the first level of another map. All members must have that map installed and readable.",
            WorkshopSwitchChecking = "Checking members and preparing map switch...",
            WorkshopSwitchPreparing = "The host is preparing to switch to Workshop map {id}. Checking all members...",
            WorkshopSwitchLoading = "All members are ready. Switching to Workshop map {id}...",
            WorkshopSwitchFailed = "Switch to Workshop map {id} cancelled: {reason}.",
            WorkshopSwitchNotReady = "{players} has not finished loading or changing the current level",
            WorkshopSwitchMissingSubscription = "{players} has not subscribed to this map",
            WorkshopSwitchDetailsFailed = "{players} could not retrieve this map's details",
            WorkshopSwitchDownloadFailed = "{players} could not download this map",
            WorkshopSwitchReadFailed = "{players} could not read this map's content",
            WorkshopSwitchLeft = "{players} left during the map check",
            WorkshopSwitchJoined = "{players} joined during the map check; please try again",
            WorkshopSwitchTimedOut = "no reply from {players} within 30 seconds",
            WorkshopSwitchSessionChanged = "the current map or host changed during the check",
            RoomMemberNotificationsEnabled = "Player join/leave notifications: on",
            RoomMemberNotificationsDisabled = "Player join/leave notifications: off",
            RoomMemberNotificationsHelp = "Show player names when others join or leave the room. This setting applies to this device and is off by default.",
            RoomMemberJoinedNotice = "{player} joined the room.",
            RoomMemberLeftNotice = "{player} left the room.",
            WorkshopMapCloseTooltip = "Back to map settings",
            WorkshopMapSelectionCurrent = "Selected map: {title} (Workshop ID: {id})",
            WorkshopMapSelectionManual = "Current Workshop ID: {id} (not in the subscribed list)",
            WorkshopMapSelectionNone = "No Workshop map selected yet.",
            WorkshopMapSearch = "Search",
            WorkshopMapFilterAll = "All",
            WorkshopMapFilterRecent = "Recent online maps",
            WorkshopMapFilterFavorites = "Starred",
            WorkshopMapSelectionCount = "{count} results",
            WorkshopMapSelectionEmpty = "No matching Workshop maps.",
            WorkshopMapFavoriteTooltip = "Star this map",
            WorkshopMapUnfavoriteTooltip = "Remove star",
            WorkshopMapClearFavoritesTooltip = "Clear all starred maps",
            WorkshopMapSearchClearTooltip = "Clear search",
            WorkshopMapManualSelection = "Manual Workshop ID",
            WorkshopMapNoSelection = "Workshop ID is empty",
            WorkshopMapEnterId = "",
            WorkshopMapTitleLoading = "Loading Workshop title",
            WorkshopMapTitleUnavailable = "Workshop title unavailable",
            WorkshopManualIdHelpReady = "Enter a numeric ID directly, or choose a subscribed map.",
            WorkshopManualIdHelpRefreshing = "The subscribed list is refreshing; manual ID input remains available.",
            WorkshopManualIdHelpEmpty = "The list is empty; manual numeric ID input remains available.",
            WorkshopMapStatusInstalledReadable = "Installed and readable.",
            WorkshopMapStatusNotInstalled = "Subscribed, but the map has not finished downloading locally.",
            WorkshopMapStatusCampaignUnreadable = "Downloaded, but no readable campaign file was found locally.",
            WorkshopIdPrefix = "Workshop ID:",
            WorkshopAdvancedTitle = "Other map settings",
            FrpIntro = "Direct networking with automatic LAN room discovery and optional FRP server address.",
            FrpEnabled = "Enabled FRP Direct networking",
            FrpDisabled = "Disabled FRP Direct networking",
            FrpEnabledHelp = "FRP Direct transport is active.",
            FrpDisabledHelp = "Native Steam networking is active.",
            FrpRole = "FRP Direct role",
            FrpRoleHelp = "Choose Host to create a room, or Client to join a room.",
            FrpClientCannotHost = "To create a room, set FRP Direct role to Host in Custom Map Multiplayer settings. Client can only join rooms.",
            FrpRoomFullNotice = "The room has reached the host's player limit. Please wait for a free slot.",
            FrpRoomUnavailableNotice = "The room is no longer available. Search for rooms again and check that the host is still online.",
            FrpJoinFailedNotice = "Could not join the room. Search for rooms again and retry.",
            FrpJoinTimedOutNotice = "Joining the room timed out. Check the host address and network, then retry.",
            Host = "Host",
            Client = "Client",
            LocalUdpPort = "Local UDP listen port",
            FrpPlayerLimit = "FRP room player limit (applies immediately)",
            FrpServerEndpoint = "FRP server endpoint (host:port, optional for LAN)",
            FrpRefreshTooltip = "Apply the current address and password, then retry connecting (up to 3 attempts)",
            FrpStatusLanReady = "Ready to discover LAN rooms in the online lobby",
            FrpRoomPassword = "FRP room password (optional)",
            FrpStatus = "FRP Direct status: ",
            FrpStatusDisabled = "Disabled",
            FrpStatusListening = "Listening on UDP ",
            FrpStatusWaiting = "Waiting to connect",
            LanguageIntro = "Choose how the UMM settings text is displayed.",
            LanguageChoices = new[] { "Follow system", "English", "中文" },
            DiagnosticsIntro = "Choose the session identity and diagnostic output categories.",
            DiagnosticSessionId = "Diagnostic session ID (use the same value on both clients; optional)",
            DiagnosticLabel = "Diagnostic label (optional; only used in log names)",
            OpenLogDirectory = "Open diagnostic log directory",
            PerformanceTelemetryEnabled = "Enabled performance telemetry",
            PerformanceTelemetryDisabled = "Disabled performance telemetry",
            PerformanceTelemetryHelp = "When enabled, writes a two-second aggregate summary of frame time and Mod hot paths to the diagnostic file. It does not change online behavior.",
            DiagnosticLogPreset = "Diagnostic log preset",
            DiagnosticPresets = new[] { "Basic", "Join / Rejoin", "AFK / Failure", "Workshop", "Full" },
            DiagnosticCategories = "Diagnostic categories (log output only; online behavior is unchanged.)",
            DiagnosticCategoryLabels = new[]
            {
                "Lobby and network session",
                "Workshop download/load/scenes",
                "Player join/spawn/dropout",
                "AFK and Dropout",
                "Lives/failure/level outcome",
                "Workshop items and object sync",
                "FRP Direct transport",
                "Optional Mod compatibility",
                "Harmony detailed tracing"
            },
        };

        private static readonly SettingsUiText Chinese = new SettingsUiText
        {
            MultiplayerOptions = "多人游戏选项",
            MultiplayerOptionsIntro = "配置联机时的玩家行为。",
            WorkshopMapSettings = "Workshop 地图配置",
            FrpDirect = "FRP 直连",
            Language = "语言",
            DiagnosticLogs = "诊断日志",
            WorkshopIntro = "配置联机时使用的 Workshop 地图。",
            WorkshopHostLabel = "房主：",
            WorkshopHostHelp = "创建房间时使用选中的 Workshop 地图。",
            WorkshopJoinLabel = "加入方：",
            WorkshopJoinHelp = "加入房间时使用房主发布的地图，本地 ID 不会覆盖房主配置。",
            WorkshopEnabled = "已启用 Workshop 地图注入",
            WorkshopDisabled = "已禁用 Workshop 地图注入",
            WorkshopEnabledHelp = "使用街机模式创建线上游戏自动使用配置的 Workshop 地图。",
            WorkshopDisabledHelp = "官方联机选图流程保持不变。",
            AfkEnabled = "已启用 自动 AFK 旁观模式",
            AfkDisabled = "已禁用 自动 AFK 旁观模式",
            AfkHelp = "关闭后，联机玩家不会因长时间无操作自动进入观战；仍可手动进入 AFK。",
            OverlapMeleeEnabled = "已启用 玩家重叠时优先执行近战",
            OverlapMeleeDisabled = "已禁用 玩家重叠时仍会击掌",
            OverlapMeleeHelpEnabled = "玩家重叠时按近战会执行当前角色的近战动作，不再自动变成击掌。",
            OverlapMeleeHelpDisabled = "玩家重叠时按近战会保留 Broforce 原生的自动击掌行为。",
            WorkshopDropInRespawnFixEnabled = "已启用 Workshop 复活位置修复",
            WorkshopDropInRespawnFixDisabled = "已禁用 Workshop 复活位置修复",
            WorkshopDropInRespawnFixHelp = "修复部分 Workshop 地图中角色死亡后复活位置错误的问题；运输、降落伞、检查点、救援和笼子出生保持原生行为。",
            OnlineKickFixEnabled = "已启用 原生联机踢人机制修复与优化",
            OnlineKickFixDisabled = "已禁用 原生联机踢人机制修复与优化",
            OnlineKickFixHelp = "房主不会被联机玩家踢出；启用后隐藏房主自身踢人气泡以及踢人爆炸，同时保留房主正常踢出加入方且结果同步给所有玩家。",
            ManualAfkButton = "立即进入 AFK",
            LeaderboardTitle = "地图排行榜",
            LeaderboardClose = "关闭 · Esc",
            LeaderboardLocalMap = "本地自定义地图",
            LeaderboardMapInput = "创意工坊 ID 或创意工坊链接",
            LeaderboardView = "查看",
            LeaderboardCurrentMap = "当前地图",
            LeaderboardInvalidId = "请输入有效的工坊数字 ID 或 steamcommunity.com 创意工坊链接。",
            LeaderboardBestOnly = "每位玩家的最佳战役总用时 · 用时越短排名越高 · 每页 20 人",
            LeaderboardGlobal = "全球",
            LeaderboardFriends = "好友",
            LeaderboardFriendsHelp = "已上榜的 Steam 好友和你 · 保留全球名次 · 每页 20 人",
            LeaderboardFriendsParticipants = "好友榜共 {0:N0} 人上榜",
            LeaderboardFriendsEmpty = "你和 Steam 好友还没有这张地图的上榜成绩。",
            LeaderboardPickMap = "选择已订阅地图",
            LeaderboardOpenSelected = "查看排行榜",
            LeaderboardMapPickerIntro = "选择已订阅地图后直接查询排行榜，不切换当前关卡，也不修改开房地图配置。",
            LeaderboardFirst = "↑ / 首页",
            LeaderboardLast = "尾页 / ↓",
            LeaderboardMine = "定位我的排名",
            LeaderboardRefresh = "刷新",
            LeaderboardParticipants = "共 {0:N0} 位玩家上榜",
            LeaderboardEmpty = "这个排行榜还没有玩家提交成绩。",
            LeaderboardProfileHelp = "点击玩家所在整行在 Steam 浮层查看个人主页",
            LeaderboardPrevious = "← / 上一页",
            LeaderboardNext = "下一页 / →",
            LeaderboardPage = "第 {0:N0} / {1:N0} 页",
            LeaderboardJump = "跳转",
            LeaderboardColumns = new[] { "排名", "玩家", "最佳用时" },
            LeaderboardStates = new[] {
                "本地地图没有工坊 ID，可以输入其它地图的工坊 ID 或链接查询。",
                "正在加载排行榜…", "", "这张工坊地图尚未建立通关时间排行榜。",
                "Steam 当前不可用，请登录 Steam 后刷新。",
                "排行榜加载失败，请点击刷新重试。",
                "你还没有这张地图的上榜成绩，可以翻页查看其他玩家的排名。",
                "查询超时，请检查 Steam 连接后刷新。" },
            AfkEnteredNotice = "已进入旁观AFK模式",
            ManualAfkSinglePlayerNotice = "房间只有你一人时无法进入 AFK。",
            WorkshopNotice = "使用 Workshop 地图时，所有玩家必须使用相同的 Mod 构建，并订阅同一张地图。\n房主填写数字 Workshop ID；\n进入房间后，加入方则会使用房主的 Workshop ID，此项无需留意。",
            WorkshopSubscriptionMissingNotice = "未订阅房主地图 {id}\n点此订阅\n订阅后自动重试，无需重启",
            WorkshopSubscriptionRecoveredNotice = "已订阅房主地图 {id}\n正在自动重新加入房间……",
            WorkshopOverlayUnavailableNotice = "Steam 浮层当前不可用。请启用 Steam 游戏内浮层，才能在游戏内打开创意工坊页面。",
            WorkshopId = "Workshop ID",
            WorkshopCampaignName = "Workshop 战役名称（可选）",
            WorkshopCampaignNameHelp = "可选的战役名覆盖设置，通常留空即可。只有地图需要指定战役名时才填写。",
            WorkshopScene = "自定义关卡场景",
            WorkshopSceneHelp = "通常保持 Test Evan2。\n只有地图作者明确提供其他 Unity 场景名时才修改。",
            WorkshopStatusRefreshingKicker = "正在刷新已订阅项目",
            WorkshopStatusRefreshing = "正在检查订阅项目和本地战役文件……",
            WorkshopStatusRefreshingDetail = "Steam 详情加载完成后可以补充 Workshop 标题。",
            WorkshopStatusEmptyKicker = "没有已订阅 Workshop 项目",
            WorkshopStatusEmpty = "已订阅 {subscribed} 项。",
            WorkshopStatusUnavailableKicker = "Workshop 数据不可用",
            WorkshopStatusUnavailable = "无法读取本机 Workshop 列表。",
            WorkshopStatusUnavailableDetail = "仍可手工输入 Workshop ID。",
            WorkshopTitleReadFailed = "部分 Workshop 标题读取失败，仍可使用完整 ID。",
            WorkshopRefreshTooltip = "刷新已订阅 Workshop 地图",
            WorkshopMapSelectLabel = "选择已订阅地图",
            WorkshopMapSelectionIntro = "选择一张已订阅的 Workshop 地图。房间内由房主点击“切换到已选地图”，带全员前往。",
            WorkshopSwitchButton = "切换到已选地图",
            WorkshopSwitchHelp = "进入 Workshop 地图后，仅房主可带全员切换到另一张地图的第一关；所有成员须已安装且能读取该地图。",
            WorkshopSwitchChecking = "正在确认成员并准备切换地图…",
            WorkshopSwitchPreparing = "房主准备切换到 Workshop 地图 {id}，正在检查所有成员…",
            WorkshopSwitchLoading = "所有成员已就绪，正在切换到 Workshop 地图 {id}…",
            WorkshopSwitchFailed = "切换到 Workshop 地图 {id} 已取消：{reason}。",
            WorkshopSwitchNotReady = "玩家 {players} 尚未完成当前地图加载或切关",
            WorkshopSwitchMissingSubscription = "玩家 {players} 尚未订阅该地图",
            WorkshopSwitchDetailsFailed = "玩家 {players} 获取地图信息失败",
            WorkshopSwitchDownloadFailed = "玩家 {players} 下载地图失败",
            WorkshopSwitchReadFailed = "玩家 {players} 无法读取地图内容",
            WorkshopSwitchLeft = "玩家 {players} 在地图检查期间离开了房间",
            WorkshopSwitchJoined = "玩家 {players} 在地图检查期间加入了房间，请重新切换",
            WorkshopSwitchTimedOut = "等待玩家 {players} 回复超时（30 秒）",
            WorkshopSwitchSessionChanged = "检查期间当前地图或房主发生变化",
            RoomMemberNotificationsEnabled = "玩家进房／离房通知：开",
            RoomMemberNotificationsDisabled = "玩家进房／离房通知：关",
            RoomMemberNotificationsHelp = "其他玩家进入或离开房间时显示姓名通知，仅影响本机，默认关闭。",
            RoomMemberJoinedNotice = "玩家 {player} 进入了房间。",
            RoomMemberLeftNotice = "玩家 {player} 离开了房间。",
            WorkshopMapCloseTooltip = "返回配置",
            WorkshopMapSelectionCurrent = "当前已选择：{title}（Workshop ID：{id}）",
            WorkshopMapSelectionManual = "当前 Workshop ID：{id}（不在已订阅列表中）",
            WorkshopMapSelectionNone = "尚未选择 Workshop 地图。",
            WorkshopMapSearch = "搜索",
            WorkshopMapFilterAll = "全部",
            WorkshopMapFilterRecent = "最近联机地图",
            WorkshopMapFilterFavorites = "已标星",
            WorkshopMapSelectionCount = "{count} 个结果",
            WorkshopMapSelectionEmpty = "没有匹配的 Workshop 地图。",
            WorkshopMapFavoriteTooltip = "标星此地图",
            WorkshopMapUnfavoriteTooltip = "取消标星",
            WorkshopMapClearFavoritesTooltip = "取消全部星标",
            WorkshopMapSearchClearTooltip = "清除搜索",
            WorkshopMapManualSelection = "手工 Workshop ID",
            WorkshopMapNoSelection = "Workshop ID 当前为空",
            WorkshopMapEnterId = "",
            WorkshopMapTitleLoading = "正在读取 Workshop 标题",
            WorkshopMapTitleUnavailable = "Workshop 标题不可用",
            WorkshopManualIdHelpReady = "直接输入数字 ID，或从已订阅地图中选择。",
            WorkshopManualIdHelpRefreshing = "已订阅项目正在刷新，仍可手工输入 ID。",
            WorkshopManualIdHelpEmpty = "列表为空，仍可手工输入数字 ID。",
            WorkshopMapStatusInstalledReadable = "已安装，可以读取地图文件。",
            WorkshopMapStatusNotInstalled = "已订阅，但地图尚未完整下载到本机。",
            WorkshopMapStatusCampaignUnreadable = "已下载，但本机找不到或无法读取有效战役文件。",
            WorkshopIdPrefix = "Workshop ID：",
            WorkshopAdvancedTitle = "其它地图设置",
            FrpIntro = "支持内网自动发现房间，也可填写 FRP 地址跨网联机。",
            FrpEnabled = "已启用 FRP 直连网络",
            FrpDisabled = "已禁用 FRP 直连网络",
            FrpEnabledHelp = "当前使用 FRP 直连传输。",
            FrpDisabledHelp = "当前使用原生 Steam 联机。",
            FrpRole = "FRP 直连角色",
            FrpRoleHelp = "创建房间请选择“房主”，加入房间请选择“加入方”。",
            FrpClientCannotHost = "创建房间前，请在 Custom Map Multiplayer 的 FRP 设置中将角色改为“房主”；“加入方”只能加入房间。",
            FrpRoomFullNotice = "房间人数已达房主设置的上限，请等待空位后重试。",
            FrpRoomUnavailableNotice = "房间已不可用，请重新搜索房间，并确认房主仍在线。",
            FrpJoinFailedNotice = "加入房间失败，请重新搜索房间后重试。",
            FrpJoinTimedOutNotice = "加入房间超时，请检查房主地址和网络后重试。",
            Host = "房主",
            Client = "加入方",
            LocalUdpPort = "本地 UDP 监听端口",
            FrpPlayerLimit = "FRP 房间人数上限（立即生效）",
            FrpServerEndpoint = "FRP 服务器地址（host:port，内网可留空）",
            FrpRefreshTooltip = "使用当前地址和密码重新连接（最多尝试 3 次）",
            FrpStatusLanReady = "等待进入线上大厅搜索内网房间",
            FrpRoomPassword = "FRP 房间密码（可选）",
            FrpStatus = "FRP 直连状态：",
            FrpStatusDisabled = "已关闭",
            FrpStatusListening = "正在监听 UDP ",
            FrpStatusWaiting = "等待连接",
            LanguageIntro = "选择 UMM 设置界面的显示语言。",
            LanguageChoices = new[] { "跟随系统", "English", "中文" },
            DiagnosticsIntro = "设置会话标识和诊断日志输出分类。",
            DiagnosticSessionId = "诊断会话 ID（双方使用相同值；可选）",
            DiagnosticLabel = "诊断标签（可选；仅用于日志文件名）",
            OpenLogDirectory = "打开诊断日志目录",
            PerformanceTelemetryEnabled = "已启用性能观测",
            PerformanceTelemetryDisabled = "已禁用性能观测",
            PerformanceTelemetryHelp = "启用后每两秒向诊断文件写入一次帧时间和 Mod 热路径聚合摘要，不改变联机行为。",
            DiagnosticLogPreset = "诊断日志预设",
            DiagnosticPresets = new[] { "基础", "加入/重新加入", "AFK/失败", "Workshop", "完整" },
            DiagnosticCategories = "诊断分类（只筛选日志输出，不改变联机行为。）",
            DiagnosticCategoryLabels = new[]
            {
                "大厅和联机会话",
                "Workshop 下载/加载/场景",
                "玩家加入/生成/掉线",
                "AFK 和掉线",
                "生命/失败/关卡结果",
                "Workshop 道具和物件同步",
                "FRP 直连传输",
                "可选 Mod 兼容性",
                "Harmony 详细跟踪"
            },
        };

        internal static bool IsFrpStatusError(string status)
        {
            return status.StartsWith("Handshake rejected: ", StringComparison.Ordinal) ||
                status.StartsWith("Start failed: ", StringComparison.Ordinal) ||
                status.StartsWith("Transport error: ", StringComparison.Ordinal) ||
                status == "Version mismatch; waiting for rejection" ||
                status == "Connection attempts exhausted" ||
                status == "Disconnected; retrying" || status == "Connect failed; retrying";
        }

        internal static string FormatFrpStatus(string status, SettingsUiText text)
        {
            var chinese = text == Chinese;
            switch (status)
            {
                case "Disabled": return text.FrpStatusDisabled;
                case "Waiting to connect": return text.FrpStatusWaiting;
                case "Waiting for room search":
                    return chinese ? "等待点击地址右侧刷新按钮，或进入、刷新房间列表后连接" :
                        "Waiting for the endpoint refresh button, or for the room list to be opened or refreshed";
                case "Ready for LAN discovery": return text.FrpStatusLanReady;
                case "Restarting": return chinese ? "正在重启连接" : "Restarting connection";
                case "Connecting": return chinese ? "正在连接房主" : "Connecting to host";
                case "Peer connected; authenticating":
                    return chinese ? "加入方已连接，正在验证" : "Client connected; verifying connection";
                case "Connected; waiting for host handshake":
                    return chinese ? "已连接，等待房主验证" : "Connected; waiting for host verification";
                case "Authenticating":
                    return chinese ? "正在验证房主" : "Verifying host";
                case "Version mismatch; waiting for rejection":
                    return chinese ? "连接失败：双方 CMM 协议或构建不一致，请安装相同构建后重启游戏。" :
                        "Connection failed: CMM protocol or build differs. Install the same build and restart the game.";
                case "Handshake complete; heartbeat active":
                    return chinese ? "连接验证通过，正在保持连接" : "Connection verified; keepalive active";
                case "Disconnected; retrying":
                    return chinese ? "连接已断开，正在重试；请确认房主仍在线。" :
                        "Disconnected; retrying. Check that the host is still online.";
                case "Connection attempts exhausted":
                    return chinese ? "连续连接失败，已暂停自动重试。确认房主在线后，请点击地址右侧刷新按钮，或刷新房间列表重试。" :
                        "Connection attempts failed; automatic retry is paused. Check that the host is online, then use the endpoint refresh button or refresh the room list to retry.";
                case "Connect failed; retrying":
                    return chinese ? "连接失败，正在重试；请检查房主地址和网络。" :
                        "Connection failed; retrying. Check the host address and network.";
            }
            const string listening = "Listening on UDP ";
            if (status.StartsWith(listening, StringComparison.Ordinal))
                return text.FrpStatusListening + status.Substring(listening.Length);
            const string clients = "Authenticated clients: ";
            if (status.StartsWith(clients, StringComparison.Ordinal))
                return (chinese ? "已连接的加入方：" : "Verified clients: ") + status.Substring(clients.Length);
            if (status.StartsWith("Connected; heartbeat ", StringComparison.Ordinal))
                return chinese ? "已连接，连接正常" : "Connected; keepalive active";
            if (status.StartsWith("Start failed: ", StringComparison.Ordinal))
                return chinese ? "网络启动失败，请检查监听端口是否被占用。" :
                    "Network startup failed. Check whether the listen port is already in use.";
            if (status.StartsWith("Transport error: ", StringComparison.Ordinal))
                return chinese ? "网络传输发生错误，请重新启用 FRP 直连后重试。" :
                    "Network transport error. Re-enable FRP Direct and try again.";
            const string rejected = "Handshake rejected: ";
            if (status.StartsWith(rejected, StringComparison.Ordinal))
            {
                switch (status.Substring(rejected.Length))
                {
                    case "build_hash_mismatch":
                        return chinese ? "连接失败：双方 CMM 构建不一致，请安装相同构建后重启游戏。" :
                            "Connection failed: CMM builds differ. Install the same build and restart the game.";
                    case "protocol_mismatch":
                        return chinese ? "连接失败：双方 CMM 联机协议不一致，请安装相同构建后重启游戏。" :
                            "Connection failed: CMM protocols differ. Install the same build and restart the game.";
                    case "authentication_failed":
                        return chinese ? "连接失败：房间密码不一致，请检查双方的房间密码。" :
                            "Connection failed: room passwords differ. Check the password on both machines.";
                    case "duplicate_machine_id":
                    case "invalid_machine_id":
                        return chinese ? "连接失败：加入方身份无效或重复，请重启加入方游戏后重试。" :
                            "Connection failed: invalid or duplicate client identity. Restart the joining game and try again.";
                    default:
                        return chinese ? "连接被房主拒绝，请检查双方的联机设置。" :
                            "Connection rejected by the host. Check the network settings on both machines.";
                }
            }
            return status;
        }

        internal static SettingsUiText Get(string preference)
        {
            if (string.Equals(preference, "zh", StringComparison.OrdinalIgnoreCase))
            {
                return Chinese;
            }

            if (string.Equals(preference, "en", StringComparison.OrdinalIgnoreCase))
            {
                return English;
            }

            return Application.systemLanguage.ToString().StartsWith(
                "Chinese",
                StringComparison.OrdinalIgnoreCase)
                ? Chinese
                : English;
        }
    }
}
