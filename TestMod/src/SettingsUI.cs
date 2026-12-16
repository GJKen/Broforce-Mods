using System.Collections.Generic;
using UnityEngine;
using UnityModManagerNet;

namespace TestMod
{
    public static partial class Plugin
    {
        private static SettingsUiStyles _uiStyles;
        private static List<Resolution> _availableResolutions;
        private static Vector2 _resolutionScroll;
        private static Vector2 _hudScroll;
        private static Vector2 _editorScroll;
        private static string _targetFrameRateText;
        private static int _cheatPlayerNumber;
        private static int _hudPlayerNumber;
        private static readonly float[] SpeedPresets = { 0.1f, 0.25f, 0.5f, 1f, 2f, 4f };
        private static readonly int[] FrameRatePresets = { 30, 60, 120, 144, 240, -1 };

        private static void DrawSettingsUI(UnityModManager.ModEntry modEntry)
        {
            if (_uiStyles == null) _uiStyles = new SettingsUiStyles();
            var chinese = IsChinese();
            GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true));
            GUILayout.BeginVertical(_uiStyles.NavigationPanel, GUILayout.Width(180f), GUILayout.MinHeight(500f));
            GUILayout.Label("Test Mod", _uiStyles.Title);
            GUILayout.Label(chinese ? "游戏测试工具" : "Game testing tools", _uiStyles.Help);
            GUILayout.Space(14f);
            DrawNavigation(modEntry, "speed", chinese ? "速度与动作帧" : "Speed & Frames");
            DrawNavigation(modEntry, "enemies", chinese ? "敌人清理" : "Enemy Cleanup");
            DrawNavigation(modEntry, "cheats", chinese ? "作弊" : "Cheats");
            DrawNavigation(modEntry, "camera", chinese ? "镜头设置" : "Camera Settings");
            DrawNavigation(modEntry, "resolution", chinese ? "分辨率" : "Resolution");
            DrawNavigation(modEntry, "fps", chinese ? "帧率设置" : "Frame Rate Settings");
            DrawNavigation(modEntry, "hud", chinese ? "HUD调整" : "HUD Settings");
            DrawNavigation(modEntry, "bossrush", "Boss Rush");
            DrawNavigation(modEntry, "editor", chinese ? "地图编辑器增强" : "Editor Enhancements");
            DrawNavigation(modEntry, "language", chinese ? "语言设置" : "Language");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(chinese ? "退出游戏" : "Quit Game", _uiStyles.SelectedNavigation,
                GUILayout.ExpandWidth(true)))
                Application.Quit();
            GUILayout.EndVertical();
            GUILayout.Space(8f);
            GUILayout.BeginVertical(_uiStyles.ContentPanel, GUILayout.ExpandWidth(true), GUILayout.MinHeight(500f));
            switch (Settings.SettingsPanel)
            {
                case "enemies": DrawEnemySettings(chinese); break;
                case "cheats": DrawCheatSettings(chinese); break;
                case "camera": DrawCameraSettings(chinese); break;
                case "resolution": DrawResolutionSettings(chinese); break;
                case "fps": DrawFrameRateSettings(modEntry, chinese); break;
                case "hud": DrawSmallerHudSettings(chinese); break;
                case "bossrush": DrawBossRushSettings(chinese); break;
                case "editor": DrawEditorSettings(modEntry, chinese); break;
                case "language": DrawLanguageSettings(modEntry, chinese); break;
                default: DrawGameSpeed(modEntry, chinese); break;
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        private static void DrawNavigation(UnityModManager.ModEntry modEntry, string panel, string label)
        {
            if (GUILayout.Button(label, Settings.SettingsPanel == panel ? _uiStyles.SelectedNavigation :
                _uiStyles.Navigation, GUILayout.ExpandWidth(true)))
            {
                Settings.SettingsPanel = panel;
                _bindingTarget = 0;
                SaveSettings(modEntry);
            }
            GUILayout.Space(3f);
        }

        private static void DrawPageHeading(string title, string intro)
        {
            GUILayout.Label(title, _uiStyles.Title);
            GUILayout.Label(intro, _uiStyles.Help);
            GUILayout.Space(10f);
        }

        private static void BeginSettingsSection(string title)
        {
            GUILayout.BeginVertical(_uiStyles.SectionPanel, GUILayout.ExpandWidth(true));
            GUILayout.Label(title, _uiStyles.SectionTitle);
            GUILayout.Space(5f);
        }

        private static void DrawBossRushSettings(bool chinese)
        {
            DrawPageHeading("Boss Rush", chinese ?
                "从离线主菜单启动游戏内置的 Boss Rush 演示战役。" :
                "Start the built-in Boss Rush demo campaign from the offline main menu.");

            BeginSettingsSection(chinese ? "Boss Rush 战役" : "Boss Rush Campaign");
            GUILayout.Label("BossRushCampaign · 11 " + (chinese ? "关" : "levels"), _uiStyles.Label);
            if (BossRushLauncher.CanLaunch)
            {
                if (GUILayout.Button(chinese ? "启动 Boss Rush" : "Launch Boss Rush",
                    _uiStyles.Button, GUILayout.ExpandWidth(true)))
                    BossRushLauncher.Launch();
            }
            else
            {
                GUILayout.Label(chinese ? "请先返回离线主菜单，再从这里启动。" :
                    "Return to the offline main menu to launch Boss Rush.", _uiStyles.Help);
            }
            GUILayout.EndVertical();
        }

        private static void DrawGameSpeed(UnityModManager.ModEntry modEntry, bool chinese)
        {
            DrawPageHeading(chinese ? "速度与动作帧" : "Speed & Frames",
                chinese ? "调整播放速度，暂停画面，逐帧查看角色动作。" :
                "Adjust playback speed, freeze the picture and inspect character motion frame by frame.");

            BeginSettingsSection(chinese ? "播放速度" : "Playback speed");
            var enabled = GUILayout.Toggle(Settings.EnableGameSpeed,
                chinese ? "启用游戏速度控制" : "Enable game speed control", _uiStyles.Toggle);
            if (enabled != Settings.EnableGameSpeed) SetGameSpeedEnabled(enabled);
            GUILayout.BeginHorizontal();
            GUILayout.Label(chinese ? "播放倍率" : "Speed multiplier", _uiStyles.Label);
            GUILayout.FlexibleSpace();
            GUILayout.Label(Settings.GameSpeed.ToString("0.00") + "x", _uiStyles.SectionTitle);
            GUILayout.EndHorizontal();
            var speed = GUILayout.HorizontalSlider(Settings.GameSpeed, 0.01f, 4f);
            if (Mathf.Abs(speed - Settings.GameSpeed) > 0.001f)
            {
                SetPlaybackSpeed(speed);
            }
            GUILayout.Space(5f);
            GUILayout.BeginHorizontal();
            foreach (var preset in SpeedPresets)
            {
                var selected = Settings.EnableGameSpeed && Mathf.Abs(Settings.GameSpeed - preset) < 0.001f;
                if (GUILayout.Button(preset.ToString("0.##") + "x", selected ? _uiStyles.SelectedButton :
                    _uiStyles.Button, GUILayout.ExpandWidth(true))) SetGameSpeed(preset);
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(chinese ? "范围 0.01x～4x。选择常用倍率会直接恢复播放。" :
                "Range: 0.01x–4x. Choosing a preset starts playback at that speed.", _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(10f);

            BeginSettingsSection(chinese ? "暂停与逐帧查看" : "Pause & frame stepping");
            var status = _speedController == null ? (chinese ? "Mod 未启用" : "Mod inactive") :
                IsGamePaused ? (chinese ? "已暂停" : "Paused") :
                Settings.EnableGameSpeed ? (chinese ? "正在播放" : "Playing") :
                (chinese ? "原生游戏速度" : "Native game speed");
            GUILayout.Label((chinese ? "当前状态：" : "Current state: ") + status, _uiStyles.Label);
            if (IsGamePaused)
                GUILayout.Label((chinese ? "已推进帧数：" : "Stepped frames: ") + SteppedFrames, _uiStyles.Help);
            GUILayout.Space(5f);
            var guiEnabled = GUI.enabled;
            GUI.enabled = guiEnabled && _speedController != null;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(IsGamePaused ? (chinese ? "恢复播放" : "Resume") :
                (chinese ? "暂停当前画面" : "Pause"), _uiStyles.SelectedButton, GUILayout.ExpandWidth(true)))
                SetGamePaused(!IsGamePaused);
            GUI.enabled = guiEnabled && _speedController != null && CanStepGameFrame;
            if (GUILayout.Button(chinese ? "下一帧" : "Next frame", _uiStyles.Button, GUILayout.ExpandWidth(true))) StepOneFrame();
            GUI.enabled = guiEnabled && _speedController != null;
            if (GUILayout.Button(chinese ? "恢复正常速度" : "Normal speed", _uiStyles.Button, GUILayout.ExpandWidth(true)))
                SetGameSpeed(1f);
            GUILayout.EndHorizontal();
            GUI.enabled = guiEnabled;
            GUILayout.Label(chinese ? "每次推进 1/60 秒，之后保持暂停。动画贴图可能需要推进多次才切换。" :
                "Advance 1/60 second, then stay paused. A sprite animation frame may span several steps.", _uiStyles.Help);
            if (!CanStepGameFrame)
                GUILayout.Label(chinese ? "请先关闭游戏原生暂停菜单，再执行下一帧。" :
                    "Close the game's pause menu before stepping.", _uiStyles.Help);
            if (_speedController == null)
                GUILayout.Label(chinese ? "启用 Test Mod 后即可操作暂停与下一帧。" :
                    "Enable Test Mod to use pause and frame stepping.", _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(10f);

            BeginSettingsSection(chinese ? "快捷键" : "Hotkeys");
            DrawHotkey(modEntry, chinese, 1, chinese ? "暂停 / 恢复" : "Pause / resume", Settings.PauseKey);
            DrawHotkey(modEntry, chinese, 2, chinese ? "下一帧" : "Next frame", Settings.FrameStepKey);
            GUILayout.Label(chinese ? "点击按钮后按目标键绑定，Esc 取消。单按推进一帧。" :
                "Click a binding, then press a key. Esc cancels. A tap advances one frame.", _uiStyles.Help);
            GUILayout.Space(6f);
            var holdToStep = GUILayout.Toggle(Settings.HoldToStep,
                chinese ? "长按下一帧快捷键时连续推进" : "Hold the next-frame key to repeat", _uiStyles.Toggle);
            if (holdToStep != Settings.HoldToStep)
            {
                Settings.HoldToStep = holdToStep;
                SaveSettings(modEntry);
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(chinese ? "连续推进速度" : "Repeat rate", _uiStyles.Label);
            GUILayout.FlexibleSpace();
            GUILayout.Label(Settings.FrameStepRepeatRate + (chinese ? " 帧 / 秒" : " frames / second"),
                _uiStyles.SectionTitle);
            GUILayout.EndHorizontal();
            var repeatRate = Mathf.RoundToInt(GUILayout.HorizontalSlider(Settings.FrameStepRepeatRate, 1f, 60f));
            if (repeatRate != Settings.FrameStepRepeatRate)
                Settings.FrameStepRepeatRate = repeatRate;
            GUILayout.Label(chinese ? "长按 0.35 秒后开始连发，松开后保持暂停。速度按真实时间计时，范围 1～60 帧/秒。" :
                "Repeat starts after holding for 0.35 seconds. Release to stay paused. Rate: 1–60 frames per real second.",
                _uiStyles.Help);
            GUILayout.Label(chinese ? "连续推进速度不超过实际渲染帧率；每次仍推进 1/60 秒游戏时间。" :
                "Repeat is limited by the render frame rate. Each step still advances 1/60 second of game time.",
                _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(8f);
            GUILayout.Label(chinese ? "联机所有玩家需启用新版 TestMod；任意一端操作会同步慢放、暂停和步进。关闭控制会同步恢复。" :
                "All peers need the current TestMod enabled. Either peer can control shared speed, pause and stepping. Disabling control releases all peers.", _uiStyles.Help);
        }

        private static void DrawCheatSettings(bool chinese)
        {
            DrawPageHeading(chinese ? "作弊" : "Cheats",
                chinese ? "选择玩家，设置无敌、无限技能和复活功能。可同时对多名玩家启用。" :
                "Choose a player to control invincibility, specials and revival. Multiple players can be enabled.");
            BeginSettingsSection(chinese ? "指定玩家" : "Target player");
            DrawPlayerButtons(_cheatPlayerNumber, delegate(int player) { _cheatPlayerNumber = player; },
                chinese ? "（未加入）" : " (inactive)");
            GUILayout.EndVertical();
            GUILayout.Space(10f);

            BeginSettingsSection("P" + (_cheatPlayerNumber + 1));
            var guiEnabled = GUI.enabled;
            GUI.enabled = guiEnabled && _behaviour != null;
            var invincible = IsPlayerInvincibleEnabled(_cheatPlayerNumber);
            var newInvincible = GUILayout.Toggle(invincible, chinese ? "无敌" : "Invincibility", _uiStyles.Toggle);
            if (newInvincible != invincible) SetPlayerInvincible(_cheatPlayerNumber, newInvincible);
            GUILayout.Label(chinese ? "免疫常规伤害，不消耗复活次数。坠出地图仍按原流程重生；不会复活已死亡的角色。" :
                "Block normal damage and preserve lives. Falling out of bounds uses native respawning; dead characters are not revived.", _uiStyles.Help);
            GUILayout.Space(8f);
            var special = IsPlayerInfiniteSpecialEnabled(_cheatPlayerNumber);
            var newSpecial = GUILayout.Toggle(special, chinese ? "无限技能" : "Unlimited specials", _uiStyles.Toggle);
            if (newSpecial != special) SetPlayerInfiniteSpecial(_cheatPlayerNumber, newSpecial);
            GUILayout.Label(chinese ? "自动补充技能次数，保留特殊弹药；技能自身的动画、持续时间与冷却仍然生效。" :
                "Refill special uses and preserve pocketed ammo. Native animations, durations and cooldowns still apply.", _uiStyles.Help);
            GUILayout.Space(8f);
            var autoRevive = IsPlayerAutoReviveEnabled(_cheatPlayerNumber);
            var newAutoRevive = GUILayout.Toggle(autoRevive, chinese ? "自动复活" : "Auto revive", _uiStyles.Toggle);
            if (newAutoRevive != autoRevive) SetPlayerAutoRevive(_cheatPlayerNumber, newAutoRevive);
            GUILayout.Label(chinese ? "死亡后立即在死亡位置重新生成，不消耗复活次数。与无敌独立，可单独开启。" :
                "Respawn at the death position immediately without spending lives. Can be enabled independently of invincibility.", _uiStyles.Help);
            GUILayout.Space(8f);
            GUI.enabled = guiEnabled && CanRevivePlayer(_cheatPlayerNumber);
            if (GUILayout.Button(chinese ? "立即原地复活" : "Revive here now", _uiStyles.Button))
                RevivePlayer(_cheatPlayerNumber);
            GUILayout.Label(chinese ? "手动复活只在所选玩家死亡且本关尚未结束时可用；复活位置仍有危险时可能再次死亡。" :
                "Manual revival is available while the selected player is dead and the level is still active. A dangerous death position can kill them again.", _uiStyles.Help);
            GUI.enabled = guiEnabled;
            GUILayout.EndVertical();
            GUILayout.Space(10f);
            GUILayout.Label(chinese ? "联机各端需启用新版 TestMod，任意一端可修改任意玩家，由房主同步。换人、重生和换关后继续生效。离开联机、房主变更或停用 Mod 后清除，作弊开关不保存。" :
                "All peers need the current TestMod enabled. Either peer can change any player via the host. Cheats survive swaps, respawns and level changes, and reset on disconnect, host change or mod disable. Toggles are not saved.", _uiStyles.Help);
        }

        private static void DrawEnemySettings(bool chinese)
        {
            DrawPageHeading(chinese ? "敌人清理" : "Enemy Cleanup",
                chinese ? "快速清理当前屏幕的敌人，方便准备角色动作测试环境。" :
                "Clear visible enemies to prepare a character animation test.");
            BeginSettingsSection(chinese ? "自动清理" : "Automatic cleanup");
            var enabled = GUILayout.Toggle(Settings.EnableAutoKill,
                chinese ? "启用自动击杀" : "Enable automatic killing", _uiStyles.Toggle);
            if (enabled != Settings.EnableAutoKill) SetAutoKillEnabled(enabled);
            GUILayout.Label(chinese ? "进入关卡后，发现屏幕内符合条件的敌人时自动清理一次。" :
                "After entering a level, automatically clear eligible visible enemies once.", _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(10f);

            BeginSettingsSection(chinese ? "手动清理" : "Manual cleanup");
            var guiEnabled = GUI.enabled;
            GUI.enabled = guiEnabled && Settings.EnableAutoKill && _behaviour != null;
            if (GUILayout.Button(chinese ? "立即清除当前屏幕敌人" : "Kill visible enemies now", _uiStyles.Button))
                KillVisibleEnemiesNow();
            GUI.enabled = guiEnabled;
            GUILayout.Label((chinese ? "上次清除数量：" : "Last kill count: ") + LastKillCount, _uiStyles.Label);
            if (!Settings.EnableAutoKill)
                GUILayout.Label(chinese ? "自动击杀开关关闭时，手动清理也会禁用。" :
                    "Turning automatic killing off also disables manual cleanup.", _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(10f);

            BeginSettingsSection(chinese ? "清理范围" : "Cleanup scope");
            GUILayout.Label(chinese ? "仅处理当前屏幕可见、属于本机、仍然存活的敌方 Mook。英雄不会被清理。" :
                "Only living enemy Mooks that are visible and owned by this instance are cleared. Heroes are excluded.",
                _uiStyles.Help);
            GUILayout.EndVertical();
        }

        private static void DrawEditorSettings(UnityModManager.ModEntry modEntry, bool chinese)
        {
            DrawPageHeading(chinese ? "地图编辑器增强" : "Editor Enhancements",
                chinese ? "管理编辑器语言、隐藏功能、悬浮预览和地图物件名称显示。" :
                "Manage the editor language, hidden options, hover previews and map object names.");
            _editorScroll = GUILayout.BeginScrollView(_editorScroll);
            BeginSettingsSection(chinese ? "中文界面" : "Editor language");
            GUILayout.Label(chinese ? "当前使用中文。菜单、地形、物件、触发器和帮助已汉化，搜索支持中文或原英文名称。" :
                "The editor currently uses English. Select Chinese on the Language page to translate menus, terrain, objects, triggers and help.",
                _uiStyles.Help);
            GUILayout.Label(chinese ? "地图名称、标签和自填文字保留原文。" :
                "Map names, tags and authored text retain their original content.",
                _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(10f);
            BeginSettingsSection(chinese ? "隐藏编辑器功能" : "Hidden editor options");
            var smokingGun = GUILayout.Toggle(Settings.EnableSmokingGun,
                chinese ? "自动启用 smokinggun（静默）" : "Automatically enable smokinggun (silent)", _uiStyles.Toggle);
            if (smokingGun != Settings.EnableSmokingGun) SetSmokingGunEnabled(smokingGun);
            GUILayout.Label(chinese ? "开放隐藏物件、关卡选项和执行函数动作。开关会保存，下次启动自动启用，不播放提示音。" :
                "Unlock hidden objects, level options and execute-function actions. Saves this setting and activates it automatically without a sound.",
                _uiStyles.Help);
            GUILayout.Label(chinese ? "若已进入编辑器，请重新进入以刷新物件列表。" :
                "Re-enter an already open editor to refresh its object lists.", _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(10f);
            BeginSettingsSection(chinese ? "物件与地形预览" : "Object and terrain previews");
            var preview = GUILayout.Toggle(Settings.EnableEditorPreview,
                chinese ? "启用左上角悬浮预览" : "Enable top-left hover previews", _uiStyles.Toggle);
            if (preview != Settings.EnableEditorPreview)
            {
                Settings.EnableEditorPreview = preview;
                LevelEditorPreview.Release();
                SaveSettings(modEntry);
            }
            GUILayout.Label(chinese ? "悬停物件或地形名称可预览；悬停物件上方的数字可查看对应变体。编号从 0 开始，5 个变体对应 0～4。" :
                "Hover an object or terrain name to preview it. Hover a numbered object button for that variant. Five variants are numbered 0 to 4.",
                _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(10f);
            BeginSettingsSection(chinese ? "实战地图对象名称" : "In-game map object names");
            var names = GUILayout.Toggle(Settings.ShowMapObjectNames,
                chinese ? "显示实战地图对象名称" : "Show map object names during gameplay", _uiStyles.Toggle);
            if (names != Settings.ShowMapObjectNames) SetMapObjectNamesVisible(names);
            DrawHotkey(modEntry, chinese, 4, chinese ? "显示 / 隐藏名称" : "Show / hide names", Settings.MapObjectNamesKey);
            GUILayout.Label(chinese ? "在实际游玩或编辑器试玩中显示屏幕内地图物件的名称、变体和标签。名称跟随物件移动；编辑器内继续使用原生名称显示。默认关闭，快捷键可自行绑定。" :
                "Show visible map objects' names, variants and tags during gameplay or editor playtests. Labels follow objects. Disabled by default; bind a key to toggle them.",
                _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
        }

        private static void DrawLanguageSettings(UnityModManager.ModEntry modEntry, bool chinese)
        {
            DrawPageHeading(chinese ? "语言设置" : "Language",
                chinese ? "选择 Test Mod 和游戏地图编辑器的显示语言。" :
                "Choose the language for Test Mod and the level editor.");
            BeginSettingsSection(chinese ? "界面语言 / Language" : "Interface language / 语言");
            var languageIndex = GetLanguageIndex(Settings.Language);
            var choices = new[] { chinese ? "跟随系统" : "Follow System", "English", "中文" };
            GUILayout.BeginHorizontal();
            for (var index = 0; index < choices.Length; index++)
            {
                if (GUILayout.Button(choices[index], index == languageIndex ? _uiStyles.SelectedButton :
                    _uiStyles.Button, GUILayout.ExpandWidth(true)))
                {
                    Settings.Language = index == 1 ? "en" : index == 2 ? "zh" : "system";
                    SaveSettings(modEntry);
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(chinese ? "选择后立即生效，并在下次启动时保留。跟随系统会根据系统语言选择中文或英文。" :
                "Changes apply immediately and are saved. Follow System chooses Chinese or English from the system language.",
                _uiStyles.Help);
            GUILayout.EndVertical();
        }

        private static void DrawCameraSettings(bool chinese)
        {
            DrawPageHeading(chinese ? "镜头设置" : "Camera Settings",
                chinese ? "调整角色跟随和画面震动。" :
                "Configure player focus and screen shake.");
            BeginSettingsSection(chinese ? "画面震动" : "Screen shake");
            var shakeControl = GUILayout.Toggle(Settings.EnableScreenShakeControl,
                chinese ? "由 Mod 接管画面震动" : "Let the Mod control screen shake", _uiStyles.Toggle);
            if (shakeControl != Settings.EnableScreenShakeControl) SetScreenShakeControlEnabled(shakeControl);
            GUILayout.Label((chinese ? "震动强度：" : "Shake intensity: ") +
                Mathf.RoundToInt(Settings.ScreenShakeAmount * 100f) + "%", _uiStyles.Label);
            var percent = Mathf.RoundToInt(GUILayout.HorizontalSlider(Settings.ScreenShakeAmount * 100f, 0f, 100f));
            if (percent != Mathf.RoundToInt(Settings.ScreenShakeAmount * 100f))
                SetScreenShakeAmount(percent / 100f);
            GUILayout.Label(chinese ? "0% 完全关闭，100% 为正常强度。开启接管后优先使用此值，切换场景和重启后保留；关闭接管恢复原生设置。" :
                "0% disables shake; 100% is normal intensity. While enabled, this saved value overrides the game's setting across scenes and restarts. Turn control off to use the native setting.",
                _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(8f);
            BeginSettingsSection(chinese ? "角色跟随" : "Player focus");
            var enabled = GUILayout.Toggle(Settings.EnableFocusedCamera,
                chinese ? "启用角色跟随" : "Enable player focus", _uiStyles.Toggle);
            if (enabled != Settings.EnableFocusedCamera) SetFocusedCameraEnabled(enabled);

            if (Connect.IsOffline)
            {
                GUILayout.Label(chinese ? "本地玩家" : "Local player", _uiStyles.Label);
                DrawPlayerButtons(Settings.CameraPlayerNumber, SetCameraFollowPlayer, "");
                GUILayout.Label(chinese ? "离线本地玩家共用同一画面；选择后，镜头只跟随所选玩家。" :
                    "Local players share one view. The camera follows the selected player.", _uiStyles.Help);
            }
            else
            {
                GUILayout.Label(chinese ? "联机时自动跟随本机控制的第一名玩家，并保护未开启此功能的队友画面。遥控技能期间暂时让出镜头目标。" :
                    "Online, follow the first local player and protect teammates' views, even without this feature. Native remote-control skills temporarily take priority.", _uiStyles.Help);
                GUILayout.Label(chinese ? "此兼容方式可能暂停跌出画面后的原生自动回位。" :
                    "This compatibility mode may suspend the game's automatic recovery below the screen.", _uiStyles.Help);
            }

            GUILayout.Label(chinese ? "关闭此选项会恢复游戏原有的多人镜头跟随。关卡脚本控制镜头时仍由游戏接管。" :
                "Turn this off to restore the game's shared camera. Scripted camera actions remain in control.",
                _uiStyles.Help);
            GUILayout.EndVertical();
        }

        private static void DrawFrameRateSettings(UnityModManager.ModEntry modEntry, bool chinese)
        {
            DrawPageHeading(chinese ? "帧率设置" : "Frame Rate Settings",
                chinese ? "设置帧率显示、渲染帧率上限和垂直同步。" :
                "Configure the FPS display, render frame rate limit and VSync.");
            BeginSettingsSection(chinese ? "显示与快捷键" : "Visibility & hotkey");
            var visible = GUILayout.Toggle(Settings.ShowFrameRate,
                chinese ? "显示帧率" : "Show FPS", _uiStyles.Toggle);
            if (visible != Settings.ShowFrameRate) SetFrameRateVisible(visible);
            GUILayout.Label(chinese ? "每半秒更新一次，慢放和暂停时仍按真实时间计算。" :
                "Updates every half second using real time, including during slow motion and pause.", _uiStyles.Help);
            GUILayout.Space(8f);
            DrawHotkey(modEntry, chinese, 3, chinese ? "显示 / 隐藏帧率" : "Show / hide FPS", Settings.FrameRateToggleKey);
            GUILayout.Label(chinese ? "点击按钮后按目标键绑定，Esc 取消，清除可取消绑定。与暂停、下一帧使用同一个键时，会清除旧绑定。" :
                "Click to bind a key. Esc cancels; Clear removes the binding. Reusing a pause or step key clears its previous binding.",
                _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(10f);

            BeginSettingsSection(chinese ? "渲染帧率上限" : "Render frame rate limit");
            var enabled = GUILayout.Toggle(Settings.EnableFrameRateLimit,
                chinese ? "启用帧率控制" : "Enable frame rate control", _uiStyles.Toggle);
            if (enabled != Settings.EnableFrameRateLimit) SetFrameRateLimitEnabled(enabled);
            GUILayout.BeginHorizontal();
            foreach (var frameRate in FrameRatePresets)
            {
                var label = frameRate == -1 ? (chinese ? "不限制" : "Unlimited") : frameRate.ToString();
                if (GUILayout.Button(label, Settings.EnableFrameRateLimit && Settings.TargetFrameRate == frameRate ?
                    _uiStyles.SelectedButton : _uiStyles.Button, GUILayout.ExpandWidth(true)))
                    SetTargetFrameRate(frameRate);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(5f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(chinese ? "自定义上限" : "Custom limit", _uiStyles.Label, GUILayout.Width(135f));
            if (_targetFrameRateText == null)
                _targetFrameRateText = (Settings.TargetFrameRate > 0 ? Settings.TargetFrameRate : 60).ToString();
            var edited = GUILayout.TextField(_targetFrameRateText, 4, GUILayout.Width(90f));
            if (edited != _targetFrameRateText)
            {
                _targetFrameRateText = edited;
                int frameRate;
                if (int.TryParse(edited, out frameRate) && frameRate >= 1 && frameRate <= 1000)
                    SetTargetFrameRate(frameRate);
            }
            GUILayout.Label("FPS (1-1000)", _uiStyles.Label);
            GUILayout.EndHorizontal();
            GUILayout.Label(chinese ? "选择上限会立即启用控制。关闭后恢复接管前的帧率和 VSync 设置。" :
                "Selecting a limit enables control immediately. Turning it off restores the previous FPS and VSync settings.",
                _uiStyles.Help);
            GUILayout.Space(5f);
            var disableVSync = GUILayout.Toggle(Settings.DisableVSync,
                chinese ? "帧率控制启用时关闭 VSync" : "Disable VSync while frame rate control is enabled", _uiStyles.Toggle);
            if (disableVSync != Settings.DisableVSync) SetVSyncDisabled(disableVSync);
            GUILayout.Label(chinese ? "VSync 可减少画面撕裂，但可能增加输入延迟，并覆盖自定义帧率上限。取消勾选后使用接管前的 VSync 设置。" :
                "VSync reduces screen tearing, but can add input latency and override the FPS limit. Uncheck to use the original VSync setting.",
                _uiStyles.Help);
            if (IsFrameRateLimitEnabled)
                GUILayout.Label((chinese ? "当前目标：" : "Active target: ") +
                    (Application.targetFrameRate == -1 ? (chinese ? "不限制" : "Unlimited") :
                        Application.targetFrameRate + " FPS") + "; VSync=" + QualitySettings.vSyncCount, _uiStyles.Label);
            GUILayout.EndVertical();
        }

        private static void DrawSmallerHudSettings(bool chinese)
        {
            _hudScroll = GUILayout.BeginScrollView(_hudScroll, GUILayout.ExpandWidth(true), GUILayout.Height(460f));
            DrawPageHeading(chinese ? "HUD调整" : "HUD Settings",
                chinese ? "选择 P1～P4，分别调整每名玩家 HUD 的大小和位置。" :
                "Select P1–P4 to adjust each player's HUD size and position independently.");
            BeginSettingsSection(chinese ? "头像提示" : "Portrait notifications");
            var idleFlash = GUILayout.Toggle(Settings.EnableAvatarIdleFlash,
                chinese ? "启用头像闲置闪烁" : "Enable idle portrait flashing", _uiStyles.Toggle);
            if (idleFlash != Settings.EnableAvatarIdleFlash) SetAvatarIdleFlashEnabled(idleFlash);
            GUILayout.Label(chinese ? "默认关闭。控制所有玩家的原版闲置头像闪烁，独立于 HUD 缩放开关；开火表情和玩家标记仍保留。仅影响本机，设置会保存。" :
                "Off by default. Controls native idle portrait flashing for all players, independently of HUD scaling. Firing expressions and player markers are preserved. Local display only; saved between sessions.", _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.Space(10f);
            BeginSettingsSection(chinese ? "玩家 HUD 大小与位置" : "Player HUD size and position");
            var enabled = GUILayout.Toggle(Settings.EnableSmallerHud,
                chinese ? "启用 HUD 调整" : "Enable HUD adjustment", _uiStyles.Toggle);
            if (enabled != Settings.EnableSmallerHud) SetSmallerHudEnabled(enabled);
            DrawPlayerButtons(_hudPlayerNumber, delegate(int player) { _hudPlayerNumber = player; }, "");
            var hud = Settings.PlayerHuds[_hudPlayerNumber];
            GUILayout.Label((chinese ? "当前调整：P" : "Editing: P") + (_hudPlayerNumber + 1), _uiStyles.Label);
            GUILayout.Space(5f);
            var percent = Mathf.RoundToInt(hud.ScaleLevel * 10f);
            GUILayout.Label((chinese ? "缩放比例：" : "Scale: ") + percent + "%",
                _uiStyles.SectionTitle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("−", _uiStyles.Button, GUILayout.Width(40f)))
                SetHudScaleLevel(Mathf.Max(0, percent - 1) / 10f);
            if (GUILayout.Button("+", _uiStyles.Button, GUILayout.Width(40f)))
                SetHudScaleLevel(Mathf.Min(100, percent + 1) / 10f);
            percent = Mathf.RoundToInt(hud.ScaleLevel * 10f);
            var newPercent = Mathf.RoundToInt(GUILayout.HorizontalSlider(percent, 0f, 100f));
            if (newPercent != percent) SetHudScaleLevel(newPercent / 10f);
            GUILayout.EndHorizontal();
            GUILayout.Space(5f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(chinese ? "默认 50%" : "Default 50%", _uiStyles.Button)) SetHudScaleLevel(5);
            if (GUILayout.Button(chinese ? "原尺寸 100%" : "Full size 100%", _uiStyles.Button)) SetHudScaleLevel(10);
            GUILayout.EndHorizontal();
            GUILayout.Label(chinese ? "范围 0%～100%，滑块和 − / + 按钮每次调整 1%；0% 隐藏玩家 HUD。" :
                "Range: 0%–100% in 1% steps using the slider or − / + buttons; 0% hides player HUDs.",
                _uiStyles.Help);
            GUILayout.Space(8f);
            GUILayout.Label(chinese ? "排列方向" : "Layout direction", _uiStyles.SectionTitle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(chinese ? "原版" : "Original", hud.LayoutDirection == 0 ? _uiStyles.SelectedButton : _uiStyles.Button))
                SetHudLayoutDirection(_hudPlayerNumber, 0);
            if (GUILayout.Button(chinese ? "向右展开（P1式）" : "Expand right (P1)", hud.LayoutDirection == 1 ? _uiStyles.SelectedButton : _uiStyles.Button))
                SetHudLayoutDirection(_hudPlayerNumber, 1);
            if (GUILayout.Button(chinese ? "向左展开（P2式）" : "Expand left (P2)", hud.LayoutDirection == -1 ? _uiStyles.SelectedButton : _uiStyles.Button))
                SetHudLayoutDirection(_hudPlayerNumber, -1);
            GUILayout.EndHorizontal();
            var range = GetHudOffsetRange();
            GUILayout.Label((chinese ? "左右位置：" : "Horizontal offset: ") + hud.OffsetX,
                _uiStyles.SectionTitle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("←", _uiStyles.Button, GUILayout.Width(40f)))
                SetHudOffset(Mathf.Max(-10000, hud.OffsetX - 1), hud.OffsetY);
            if (GUILayout.Button("→", _uiStyles.Button, GUILayout.Width(40f)))
                SetHudOffset(Mathf.Min(10000, hud.OffsetX + 1), hud.OffsetY);
            var horizontal = Mathf.RoundToInt(GUILayout.HorizontalSlider(hud.OffsetX,
                -Mathf.Max(range.x, Mathf.Abs(hud.OffsetX)), Mathf.Max(range.x, Mathf.Abs(hud.OffsetX))));
            if (horizontal != hud.OffsetX) SetHudOffset(horizontal, hud.OffsetY);
            GUILayout.EndHorizontal();
            GUILayout.Label((chinese ? "上下位置：" : "Vertical offset: ") + hud.OffsetY,
                _uiStyles.SectionTitle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("↓", _uiStyles.Button, GUILayout.Width(40f)))
                SetHudOffset(hud.OffsetX, Mathf.Max(-10000, hud.OffsetY - 1));
            if (GUILayout.Button("↑", _uiStyles.Button, GUILayout.Width(40f)))
                SetHudOffset(hud.OffsetX, Mathf.Min(10000, hud.OffsetY + 1));
            var vertical = Mathf.RoundToInt(GUILayout.HorizontalSlider(hud.OffsetY,
                -Mathf.Max(range.y, Mathf.Abs(hud.OffsetY)), Mathf.Max(range.y, Mathf.Abs(hud.OffsetY))));
            if (vertical != hud.OffsetY) SetHudOffset(hud.OffsetX, vertical);
            GUILayout.EndHorizontal();
            if (GUILayout.Button(chinese ? "重置位置" : "Reset position", _uiStyles.Button)) SetHudOffset(0, 0);
            GUILayout.Label(chinese ? "可跨越整个画面，并移到画面外；0 为原位，箭头每次微调 1 单位。左右负值向左、正值向右，上下负值向下、正值向上。排列方向同时调整文字对齐、头像和图标布局。只影响选中的玩家。" :
                "Move across the whole screen or beyond its edges; 0 keeps the original position. Arrows adjust by 1 unit. Negative X moves left, positive X right; negative Y down, positive Y up. Layout direction adjusts text alignment, portraits and icons for the selected player.",
                _uiStyles.Help);
            GUILayout.Label(chinese ? "启用后立即生效，切关及新加入的玩家也会应用。关闭功能后恢复原大小和位置。" :
                "Applies immediately and to new levels and players. Turning it off restores the original size and position.",
                _uiStyles.Help);
            GUILayout.Label(chinese ? "仅调整本机显示，不影响队友画面。设置会保存。" :
                "Only affects this computer's display. Settings are saved.", _uiStyles.Help);
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
        }

        private static void DrawPlayerButtons(int selected, System.Action<int> select, string inactiveSuffix)
        {
            GUILayout.BeginHorizontal();
            for (var playerNumber = 0; playerNumber < 4; playerNumber++)
            {
                var label = "P" + (playerNumber + 1) + (HeroController.IsPlaying(playerNumber) ? "" : inactiveSuffix);
                if (GUILayout.Button(label, selected == playerNumber ? _uiStyles.SelectedButton :
                    _uiStyles.Button, GUILayout.ExpandWidth(true)))
                {
                    select(playerNumber);
                    selected = playerNumber;
                }
            }
            GUILayout.EndHorizontal();
        }

        private static void DrawResolutionSettings(bool chinese)
        {
            _resolutionScroll = GUILayout.BeginScrollView(_resolutionScroll, GUILayout.ExpandWidth(true),
                GUILayout.Height(460f));
            DrawPageHeading(chinese ? "分辨率" : "Resolution",
                chinese ? "选择游戏当前显示器支持的分辨率。" :
                "Choose a resolution supported by the current display.");
            BeginSettingsSection(chinese ? "当前分辨率" : "Current resolution");
            GUILayout.Label(Screen.width + " x " + Screen.height, _uiStyles.Label);

            if (_availableResolutions == null)
                _availableResolutions = GetAvailableResolutions();

            GUILayout.Space(8f);
            for (var index = 0; index < _availableResolutions.Count; index++)
            {
                if (index % 3 == 0) GUILayout.BeginHorizontal();
                var resolution = _availableResolutions[index];
                var selected = resolution.width == Screen.width && resolution.height == Screen.height;
                var style = selected ? _uiStyles.SelectedButton : _uiStyles.Button;
                if (GUILayout.Button(resolution.width + " x " + resolution.height, style,
                    GUILayout.ExpandWidth(true)))
                    ApplyResolution(resolution);
                if (index % 3 == 2 || index == _availableResolutions.Count - 1)
                    GUILayout.EndHorizontal();
            }

            GUILayout.EndVertical();
            GUILayout.EndScrollView();
        }

        private static List<Resolution> GetAvailableResolutions()
        {
            var available = new List<Resolution>();
            foreach (var resolution in Screen.resolutions)
            {
                if (!available.Exists(delegate(Resolution item) {
                    return item.width == resolution.width && item.height == resolution.height;
                })) available.Add(resolution);
            }
            return available;
        }

        private static void ApplyResolution(Resolution resolution)
        {
            var options = PlayerOptions.Instance;
            options.resolutionW = resolution.width;
            options.resolutionH = resolution.height;
            options.fullscreen = Screen.fullScreen;
            Screen.SetResolution(resolution.width, resolution.height, options.fullscreen);
            FileIO.SaveOptions(options);
        }

        private static void DrawHotkey(UnityModManager.ModEntry modEntry, bool chinese,
            int target, string label, KeyCode key)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _uiStyles.Label, GUILayout.Width(135f));
            var listening = _bindingTarget == target;
            var caption = listening ? (chinese ? "请按键（Esc 取消）" : "Press a key (Esc cancels)") :
                key == KeyCode.None ? (chinese ? "未绑定：点击绑定" : "Unbound: click to bind") : key.ToString();
            if (GUILayout.Button(caption, listening ? _uiStyles.SelectedButton : _uiStyles.Button,
                GUILayout.ExpandWidth(true))) _bindingTarget = listening ? 0 : target;
            if (GUILayout.Button(chinese ? "清除" : "Clear", _uiStyles.Button, GUILayout.Width(60f)))
            {
                SetHotkey(target, KeyCode.None);
                _bindingTarget = 0;
                SaveSettings(modEntry);
            }
            GUILayout.EndHorizontal();

            var currentEvent = Event.current;
            if (_bindingTarget != target || currentEvent.type != EventType.KeyDown ||
                currentEvent.keyCode == KeyCode.None) return;
            if (currentEvent.keyCode != KeyCode.Escape)
            {
                SetHotkey(target, currentEvent.keyCode);
                SaveSettings(modEntry);
            }
            _bindingTarget = 0;
            _ignoreHotkeysThroughFrame = Time.frameCount + 1;
            currentEvent.Use();
        }

        private static void SetHotkey(int target, KeyCode key)
        {
            if (key != KeyCode.None)
            {
                if (Settings.PauseKey == key) Settings.PauseKey = KeyCode.None;
                if (Settings.FrameStepKey == key) Settings.FrameStepKey = KeyCode.None;
                if (Settings.FrameRateToggleKey == key) Settings.FrameRateToggleKey = KeyCode.None;
                if (Settings.MapObjectNamesKey == key) Settings.MapObjectNamesKey = KeyCode.None;
            }
            if (target == 1) Settings.PauseKey = key;
            else if (target == 2) Settings.FrameStepKey = key;
            else if (target == 3) Settings.FrameRateToggleKey = key;
            else Settings.MapObjectNamesKey = key;
        }

        private static void ReleaseSettingsUI()
        {
            _availableResolutions = null;
            _targetFrameRateText = null;
            if (_uiStyles == null) return;
            _uiStyles.Release();
            _uiStyles = null;
        }

        // Match CustomMapMultiplayer's dark panels, orange actions and warm text.
        private sealed class SettingsUiStyles
        {
            private readonly List<Texture2D> _textures = new List<Texture2D>();
            internal readonly GUIStyle NavigationPanel, ContentPanel, SectionPanel;
            internal readonly GUIStyle Title, SectionTitle, Label, Help, Toggle;
            internal readonly GUIStyle Button, SelectedButton, Navigation, SelectedNavigation;

            internal SettingsUiStyles()
            {
                var primary = new Color(1f, 0.97f, 0.92f, 1f);
                var secondary = new Color(0.96f, 0.78f, 0.57f, 1f);
                var accent = new Color(1f, 0.68f, 0.24f, 1f);
                NavigationPanel = Panel(new Color(0.05f, 0.07f, 0.12f, 1f), 10);
                ContentPanel = Panel(new Color(0.08f, 0.11f, 0.17f, 1f), 14);
                SectionPanel = Panel(new Color(0.12f, 0.16f, 0.23f, 1f), 12);
                Title = Text(18, primary, true);
                SectionTitle = Text(14, accent, true);
                Label = Text(14, primary, false);
                Help = Text(13, secondary, false);
                Toggle = new GUIStyle(GUI.skin.toggle);
                Toggle.fontSize = 14;
                Toggle.fixedHeight = 30f;
                Toggle.normal.textColor = primary;
                Toggle.onNormal.textColor = new Color(0.72f, 1f, 1f, 1f);
                Button = ActionButton(new Color(0.32f, 0.16f, 0.07f, 1f),
                    new Color(0.50f, 0.25f, 0.08f, 1f), new Color(0.70f, 0.36f, 0.09f, 1f), primary);
                SelectedButton = ActionButton(new Color(0.72f, 0.27f, 0.06f, 1f),
                    new Color(0.90f, 0.42f, 0.08f, 1f), new Color(1f, 0.58f, 0.14f, 1f), Color.white);
                Navigation = new GUIStyle(Button);
                Navigation.fixedHeight = 42f;
                Navigation.wordWrap = true;
                SelectedNavigation = new GUIStyle(SelectedButton);
                SelectedNavigation.fixedHeight = 42f;
                SelectedNavigation.wordWrap = true;
                SelectedNavigation.fontStyle = FontStyle.Bold;
                SelectedNavigation.normal.background = Background(
                    new Color(0.62f, 0.25f, 0.06f, 1f), new Color(0.82f, 0.40f, 0.09f, 1f), 18);
                SelectedNavigation.hover.background = Background(
                    new Color(0.78f, 0.34f, 0.07f, 1f), new Color(0.96f, 0.54f, 0.13f, 1f), 18);
                SelectedNavigation.active.background = Background(
                    new Color(0.88f, 0.44f, 0.10f, 1f), new Color(1f, 0.66f, 0.20f, 1f), 18);
                SelectedNavigation.focused.background = SelectedNavigation.hover.background;
            }

            private GUIStyle Panel(Color color, int padding)
            {
                var style = new GUIStyle(GUI.skin.box);
                style.normal.background = Background(color);
                style.border = new RectOffset(7, 7, 7, 7);
                style.padding = new RectOffset(padding, padding, 10, 12);
                style.margin = new RectOffset(0, 0, 0, 0);
                return style;
            }

            private static GUIStyle Text(int size, Color color, bool bold)
            {
                var style = new GUIStyle(GUI.skin.label);
                style.fontSize = size;
                style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                style.wordWrap = true;
                style.normal.textColor = color;
                return style;
            }

            private GUIStyle ActionButton(Color normal, Color hover, Color active, Color text)
            {
                var style = new GUIStyle(GUI.skin.button);
                style.fontSize = 14;
                style.fixedHeight = 32f;
                style.alignment = TextAnchor.MiddleCenter;
                style.padding = new RectOffset(6, 6, 0, 0);
                style.border = new RectOffset(7, 7, 7, 7);
                style.normal.background = Background(normal);
                style.hover.background = Background(hover);
                style.active.background = Background(active);
                style.focused.background = style.hover.background;
                style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = text;
                return style;
            }

            private Texture2D Background(Color color)
            {
                return Background(color, color, 24);
            }

            // Use the same radius and nine-slice borders as CustomMapMultiplayer.
            // The transparent corners remain round when a panel or button stretches.
            private Texture2D Background(Color color, Color highlight, int textureSize)
            {
                const float cornerRadius = 7f;
                var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
                texture.hideFlags = HideFlags.HideAndDontSave;
                for (var y = 0; y < textureSize; y++)
                {
                    for (var x = 0; x < textureSize; x++)
                    {
                        var centerX = x + 0.5f;
                        var centerY = y + 0.5f;
                        var distanceX = centerX < cornerRadius ? cornerRadius - centerX :
                            centerX > textureSize - cornerRadius ? centerX - (textureSize - cornerRadius) : 0f;
                        var distanceY = centerY < cornerRadius ? cornerRadius - centerY :
                            centerY > textureSize - cornerRadius ? centerY - (textureSize - cornerRadius) : 0f;
                        var outsideCorner = distanceX > 0f && distanceY > 0f &&
                            distanceX * distanceX + distanceY * distanceY > cornerRadius * cornerRadius;
                        var highlightAmount = y >= textureSize - 4 ? (y - (textureSize - 4) + 1) / 4f : 0f;
                        texture.SetPixel(x, y, outsideCorner ? Color.clear : Color.Lerp(color, highlight, highlightAmount));
                    }
                }
                texture.Apply();
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                _textures.Add(texture);
                return texture;
            }

            internal void Release()
            {
                foreach (var texture in _textures) Object.Destroy(texture);
                _textures.Clear();
            }
        }
    }
}
