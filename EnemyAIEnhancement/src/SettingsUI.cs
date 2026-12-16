using System;
using System.Collections.Generic;
using UnityEngine;
using UnityModManagerNet;

namespace EnemyAIEnhancement
{
    internal static partial class SettingsUI
    {
        private static readonly Enhancement[] enhancements = (Enhancement[])Enum.GetValues(typeof(Enhancement));
        private static readonly List<EnemyDefinition> groupEnemies = new List<EnemyDefinition>();
        private static readonly List<EnemyDefinition> applicableEnemies = new List<EnemyDefinition>();
        private static readonly List<Texture2D> backgrounds = new List<Texture2D>();
        private static readonly Dictionary<string, string> valueInputs = new Dictionary<string, string>();
        private static GUIStyle navigationPanel, contentPanel, sectionPanel;
        private static GUIStyle navigation, selectedNavigation, enemyButton, selectedEnemyButton, toolbar;
        private static GUIStyle title, label, help, rangeLabel, toggle, numberInput;
        private static int selectedPanel;
        private static EnemyId selectedEnemy = EnemyId.Unsupported;
        private static Vector2 enemyScroll;
        private static Vector2 scrollPosition;
        private static bool behaviorChanged;
        private static bool pendingValueChange;
        private static bool styleChanged, pendingStyleChange;

        internal static void Draw(UnityModManager.ModEntry entry)
        {
            EnsureStyles();
            Settings settings = Plugin.Settings;
            SettingsUiText text = SettingsUiLocalization.Get(settings.SettingsLanguage);
            string language = settings.SettingsLanguage;
            behaviorChanged = false;
            styleChanged = false;

            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.BeginHorizontal(navigationPanel, GUILayout.ExpandWidth(true), GUILayout.Height(52f));
            string[] groups = text.Groups;
            for (int i = 0; i < groups.Length; i++) DrawTopTab(i, groups[i]);
            DrawTopTab(7, text.Pick("血条设置", "Boss HUD"));
            DrawTopTab(6, text.LanguageLabel);
            GUILayout.EndHorizontal();
            if (selectedPanel < 6)
            {
                GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true), GUILayout.MinHeight(500f));
                GUILayout.BeginVertical(navigationPanel, GUILayout.Width(175f), GUILayout.Height(500f));
                if (GUILayout.Button(text.BulkLabel, selectedEnemy == EnemyId.Unsupported ? selectedEnemyButton : enemyButton, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
                { selectedEnemy = EnemyId.Unsupported; scrollPosition = Vector2.zero; }
                GUILayout.Space(8f);
                enemyScroll = GUILayout.BeginScrollView(enemyScroll, GUILayout.Height(425f));
                foreach (EnemyDefinition enemy in EnemyCatalogue.All)
                {
                    if (enemy.Group != selectedPanel) continue;
                    if (GUILayout.Button(enemy.Name(text.Chinese), selectedEnemy == enemy.Id ? selectedEnemyButton : enemyButton, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
                    { selectedEnemy = enemy.Id; scrollPosition = Vector2.zero; }
                }
                GUILayout.EndScrollView();
                GUILayout.EndVertical();
                GUILayout.Space(8f);
                GUILayout.BeginVertical(contentPanel, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true), GUILayout.MinHeight(500f));
                scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.Height(470f));
                if (selectedEnemy == EnemyId.Unsupported) DrawGroup(settings, text);
                else DrawEnemy(settings, text);
                GUILayout.EndScrollView();
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.BeginVertical(contentPanel, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true), GUILayout.MinHeight(500f));
                if (selectedPanel == 7) DrawBossPreview(text);
                scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.Height(470f));
                if (selectedPanel == 7) DrawBossHealthSettings(settings, text);
                else DrawLanguage(settings, text);
                GUILayout.EndScrollView();
                GUILayout.EndVertical();
            }
            GUILayout.EndVertical();

            if (pendingValueChange && GUIUtility.hotControl == 0) { behaviorChanged = true; pendingValueChange = false; }
            if (pendingStyleChange && GUIUtility.hotControl == 0) { styleChanged = true; pendingStyleChange = false; }
            if (behaviorChanged) Controller.Reset(true);
            if (behaviorChanged || styleChanged || language != settings.SettingsLanguage) settings.Save(entry);
        }

        private static void DrawTopTab(int panel, string caption)
        {
            if (GUILayout.Button(caption, selectedPanel == panel ? selectedNavigation : navigation, GUILayout.ExpandWidth(true)))
            {
                selectedPanel = panel;
                scrollPosition = Vector2.zero;
                enemyScroll = Vector2.zero;
                selectedEnemy = EnemyId.Unsupported;
            }
            GUILayout.Space(4f);
        }

        private static void DrawGroup(Settings settings, SettingsUiText text)
        {
            DrawHeading(text.Groups[selectedPanel] + " · " + text.BulkLabel,
                text.Pick("拖动滑块或直接输入数值，统一修改本类别支持该项的敌人；保留各敌人的独立开关。数值不一致时显示第一个适用敌人的值。",
                    "Use sliders or enter values to update applicable enemies in this category. Individual switches stay unchanged. Mixed values show the first applicable enemy's value."));
            groupEnemies.Clear();
            foreach (EnemyDefinition enemy in EnemyCatalogue.All)
                if (enemy.Group == selectedPanel) groupEnemies.Add(enemy);
            DrawGroupSlider(settings, text, groupEnemies, Enhancement.None);
            foreach (Enhancement feature in enhancements)
            {
                applicableEnemies.Clear();
                foreach (EnemyDefinition enemy in groupEnemies)
                    if (EnemyTuning.Supports(enemy.Id, feature)) applicableEnemies.Add(enemy);
                if (applicableEnemies.Count > 0) DrawGroupSlider(settings, text, applicableEnemies, feature);
            }
        }

        private static void DrawGroupSlider(Settings settings, SettingsUiText text, List<EnemyDefinition> enemies, Enhancement feature)
        {
            bool health = feature == Enhancement.None, mixed = false;
            float amount = health ? settings.HealthMultiplier(enemies[0].Id) : settings.Value(enemies[0].Id, feature);
            float maximum = health ? Settings.MaximumHealthMultiplier : 0f;
            float minimum = health ? Settings.MinimumHealthMultiplier : 0f;
            foreach (EnemyDefinition enemy in enemies)
            {
                float value = health ? settings.HealthMultiplier(enemy.Id) : settings.Value(enemy.Id, feature);
                if (!Mathf.Approximately(amount, value)) mixed = true;
                if (!health)
                {
                    maximum = Mathf.Max(maximum, EnemyTuning.Maximum(enemy.Id, feature));
                    minimum = Mathf.Max(minimum, EnemyTuning.Minimum(enemy.Id, feature));
                }
            }
            GUILayout.BeginVertical(sectionPanel);
            GUILayout.Label((health ? text.Pick("血量倍数", "Health multiplier") : text.FeatureName(EnemyId.Unsupported, feature)) +
                text.Pick(" · 适用敌人：", " · Applicable enemies: ") + enemies.Count, label);
            GUILayout.Label(health ? amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "×" :
                text.TuningLabel(enemies.Count == 1 ? enemies[0].Id : EnemyId.Unsupported, feature, amount), help);
            if (mixed) GUILayout.Label(text.Pick("当前值不一致；调整后统一。", "Current values differ; adjust to unify."), help);
            float step = health ? 0.25f : EnemyTuning.Step(feature);
            float adjusted = DrawValueSlider("group:" + selectedPanel + ":" + feature, amount, minimum, maximum, step,
                feature == Enhancement.Reaction || feature == Enhancement.Targeting ? 100f : 1f);
            if (!Mathf.Approximately(amount, adjusted))
            {
                if (health) foreach (EnemyDefinition enemy in enemies) settings.SetHealthMultiplier(enemy.Id, adjusted);
                else settings.SetGroupValue(selectedPanel, feature, adjusted);
                pendingValueChange = true;
            }
            GUILayout.Label(health ? text.Pick("0.25～100 倍，默认 1 倍；仅对新生成的敌人及可受伤部件生效。", "0.25–100×, default 1×; applies to newly spawned enemies and damageable parts.") :
                feature == Enhancement.MovementSpeed ? text.Pick("0.5～5 倍，默认值按敌人分别保存。只调整原生自主移动，固定路线与固定单位不适用。", "0.5–5×, defaults vary by enemy. Scales native autonomous movement. Fixed-route and stationary enemies are excluded.") :
                feature == Enhancement.ResponseTime ? text.Pick("0 秒不额外延迟；原版反应时间由各敌人的动作队列和状态决定，没有统一固定值。", "0 s adds no delay. Native reaction time depends on each enemy's action queue and state; there is no single fixed value.") :
                text.Pick("0 为原版；各敌人按自身上限保存，已关闭的功能保持关闭。", "0 keeps native behavior. Each enemy uses its own limit; disabled features stay Off."), help);
            if (GUILayout.Button(text.Pick("恢复本项默认值", "Reset this value to defaults"), toolbar))
            {
                foreach (EnemyDefinition enemy in enemies)
                    if (health) settings.SetHealthMultiplier(enemy.Id, 1f);
                    else settings.SetValue(enemy.Id, feature, EnemyTuning.Default(enemy.Id, feature));
                behaviorChanged = true;
            }
            GUILayout.EndVertical();
            GUILayout.Space(8f);
        }

        private static void DrawEnemy(Settings settings, SettingsUiText text)
        {
            EnemyDefinition enemy = EnemyCatalogue.ById[selectedEnemy];
            DrawHeading(enemy.Name(text.Chinese), text.Pick("拖动滑块或直接输入数值；仅影响本敌人，修改自动保存。", "Use sliders or enter values. Changes affect only this enemy and save automatically."));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(text.Pick("本敌人全部开启", "Enable all for this enemy"), toolbar))
            { settings.Set(enemy.Id, enemy.Features, true); behaviorChanged = true; }
            if (GUILayout.Button(text.Pick("本敌人全部关闭", "Disable all for this enemy"), toolbar))
            { settings.Set(enemy.Id, enemy.Features, false); behaviorChanged = true; }
            GUILayout.EndHorizontal();
            if (GUILayout.Button(text.Pick("恢复本敌人默认数值", "Reset this enemy's values"), toolbar))
            {
                foreach (Enhancement feature in enhancements) settings.SetValue(enemy.Id, feature, EnemyTuning.Default(enemy.Id, feature));
                if (enemy.Id == EnemyId.CR666) settings.CR666RocketWarmup = Settings.DefaultCR666RocketWarmup;
                if (enemy.Id == EnemyId.Terrorkopter)
                {
                    settings.KopterAttackCooldown = Settings.DefaultKopterAttackCooldown;
                    settings.KopterWarmupTime = Settings.DefaultKopterWarmupTime;
                    settings.KopterAttackDistance = Settings.DefaultKopterAttackDistance;
                    settings.KopterCloseRetreatDistance = Settings.DefaultKopterCloseRetreatDistance;
                }
                settings.SetHealthMultiplier(enemy.Id, 1f);
                behaviorChanged = true;
            }
            GUILayout.Space(10f);
            GUILayout.BeginVertical(sectionPanel);
            float health = settings.HealthMultiplier(enemy.Id);
            GUILayout.Label(text.Pick("血量倍数：", "Health multiplier: ") + health.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "×", label);
            float multiplier = DrawValueSlider("health:" + enemy.Id, health, Settings.MinimumHealthMultiplier, Settings.MaximumHealthMultiplier, 0.25f, 1f);
            if (!Mathf.Approximately(health, multiplier)) { settings.SetHealthMultiplier(enemy.Id, multiplier); pendingValueChange = true; }
            GUILayout.Label(text.Pick("0.25～100 倍，默认 1 倍。对新生成的敌人及可受伤部件生效，整数血量至少为 1；独立于 AI 开关。", "0.25–100×, default 1×. Applies to newly spawned enemies and damageable parts; integer health is at least 1. Independent of AI switches."), help);
            GUILayout.EndVertical();
            GUILayout.Space(8f);
            foreach (Enhancement feature in enhancements)
            {
                if (feature == Enhancement.None || (enemy.Features & feature) == 0) continue;
                bool value = settings.SwitchedOn(enemy.Id, feature);
                bool next = DrawOption(value, text.FeatureName(enemy.Id, feature), text.FeatureHelp(enemy, feature), text, settings, enemy.Id, feature);
                if (value != next) settings.Set(enemy.Id, feature, next);
            }
            if (EnemyTuning.Supports(enemy.Id, Enhancement.ResponseTime))
            {
                float response = settings.Value(enemy.Id, Enhancement.ResponseTime);
                GUILayout.BeginVertical(sectionPanel);
                GUILayout.Label(text.FeatureName(enemy.Id, Enhancement.ResponseTime), label);
                GUILayout.Label(text.TuningLabel(Enhancement.ResponseTime, response), help);
                float adjusted = DrawValueSlider("response:" + enemy.Id, response, EnemyTuning.Minimum(enemy.Id, Enhancement.ResponseTime),
                    EnemyTuning.Maximum(enemy.Id, Enhancement.ResponseTime), EnemyTuning.Step(Enhancement.ResponseTime), 1f);
                if (!Mathf.Approximately(response, adjusted)) { settings.SetValue(enemy.Id, Enhancement.ResponseTime, adjusted); pendingValueChange = true; }
                DrawRangeLabels(text.TuningMinimum(enemy.Id, Enhancement.ResponseTime), text.TuningMaximum(enemy.Id, Enhancement.ResponseTime));
                GUILayout.Label(text.Pick("增强默认：", "Enhancement default: ") + EnemyTuning.Default(enemy.Id, Enhancement.ResponseTime).ToString("0.##",
                    System.Globalization.CultureInfo.InvariantCulture) + text.Pick(" 秒", " s"), help);
                GUILayout.Label(text.FeatureHelp(enemy, Enhancement.ResponseTime), help);
                GUILayout.EndVertical();
            }
        }

        private static void DrawInfo(string heading, string description)
        {
            GUILayout.BeginVertical(sectionPanel);
            GUILayout.Label(heading, label);
            GUILayout.Label(description, help, GUILayout.ExpandWidth(true));
            GUILayout.EndVertical();
            GUILayout.Space(8f);
        }

        private static float DrawValueSlider(string control, float amount, float minimum, float maximum, float step, float displayScale)
        {
            GUILayout.BeginHorizontal();
            float raw = GUILayout.HorizontalSlider(amount, minimum, maximum, GUILayout.ExpandWidth(true));
            float adjusted = Mathf.Approximately(raw, amount) ? amount : Mathf.Clamp(Mathf.Round(raw / step) * step, minimum, maximum);
            string input;
            if (!valueInputs.TryGetValue(control, out input) || GUI.GetNameOfFocusedControl() != control || !Mathf.Approximately(amount, adjusted))
                input = (adjusted * displayScale).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            GUI.SetNextControlName(control);
            string typed = GUILayout.TextField(input, 12, numberInput, GUILayout.Width(76f));
            bool point = false;
            for (int index = 0; index < typed.Length; index++)
            {
                char character = typed[index];
                if (character >= '0' && character <= '9') continue;
                if (character == '-' && index == 0 && minimum < 0f) continue;
                if (character == '.' && !point) { point = true; continue; }
                typed = input; break;
            }
            float parsed;
            if (typed != input && float.TryParse(typed, System.Globalization.NumberStyles.AllowDecimalPoint | System.Globalization.NumberStyles.AllowLeadingSign,
                System.Globalization.CultureInfo.InvariantCulture, out parsed))
                adjusted = Mathf.Clamp(parsed / displayScale, minimum, maximum);
            valueInputs[control] = typed;
            GUILayout.EndHorizontal();
            return adjusted;
        }

        private static bool DrawOption(bool value, string heading, string description, SettingsUiText text, Settings settings, EnemyId enemy, Enhancement feature)
        {
            GUILayout.BeginVertical(sectionPanel);
            bool next = GUILayout.Toggle(value,
                heading + (value ? text.EnabledSuffix : text.DisabledSuffix), toggle);
            if (next != value) behaviorChanged = true;
            GUILayout.Label(description, help, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
            if (EnemyTuning.Supports(enemy, feature))
            {
                float amount = settings.Value(enemy, feature);
                GUILayout.Label(text.TuningLabel(enemy, feature, amount), help);
                if (enemy == EnemyId.CR666) GUILayout.Label(text.TuningDefault(enemy, feature), help);
                bool previousEnabled = GUI.enabled;
                GUI.enabled = previousEnabled && next;
                float step = EnemyTuning.Step(feature);
                float adjusted = DrawValueSlider("feature:" + enemy + ":" + feature, amount, EnemyTuning.Minimum(enemy, feature), EnemyTuning.Maximum(enemy, feature), step,
                    feature == Enhancement.Reaction || feature == Enhancement.Targeting ? 100f : 1f);
                GUI.enabled = previousEnabled;
                if (!Mathf.Approximately(amount, adjusted)) { settings.SetValue(enemy, feature, adjusted); pendingValueChange = true; }
                DrawRangeLabels(text.TuningMinimum(enemy, feature), text.TuningMaximum(enemy, feature));
            }
            if (enemy == EnemyId.Terrorkopter && feature == Enhancement.Pursuit)
            {
                DrawKopterValue(ref settings.KopterAttackDistance, "kopter:distance", text.KopterAttackDistanceLabel(settings.KopterAttackDistance),
                    text.Pick("32～280 像素，默认 56；在有效射程内选择可达站位。", "32–280 px, default 56; choose a reachable position within firing range."),
                    next, Settings.MinimumKopterAttackDistance, Settings.MaximumKopterAttackDistance, 8f);
                DrawKopterValue(ref settings.KopterCloseRetreatDistance, "kopter:retreat", text.KopterCloseRetreatLabel(settings.KopterCloseRetreatDistance),
                    text.Pick("0 关闭额外回撤，最大 512 像素；玩家进入该半径时尝试侧向撤离。", "0 disables extra retreat, maximum 512 px; attempt a lateral retreat when a player enters this radius."),
                    next, Settings.DefaultKopterCloseRetreatDistance, Settings.MaximumKopterCloseRetreatDistance, 8f);
            }
            if (enemy == EnemyId.Terrorkopter && feature == Enhancement.Attack)
            {
                DrawKopterValue(ref settings.KopterWarmupTime, "kopter:warmup", text.KopterWarmupLabel(settings.KopterWarmupTime),
                    text.Pick("0 取消预热，默认 0.5 秒，最长 10 秒；只调整首发前旋转时间。", "0 skips warmup, default 0.5 s, maximum 10 s; changes the spin before the first shot."),
                    next, 0f, Settings.MaximumKopterWarmupTime, 0.05f);
                DrawKopterValue(ref settings.KopterAttackCooldown, "kopter:cooldown", text.KopterCooldownLabel(settings.KopterAttackCooldown),
                    text.Pick("0 秒无冷却，默认 0.35 秒，最长 30 秒；每轮收枪后开始计时。", "0 s: no cooldown, default 0.35 s, maximum 30 s; starts after spin-down."),
                    next, 0f, Settings.MaximumKopterAttackCooldown, 0.05f);
            }
            if (enemy == EnemyId.CR666 && feature == Enhancement.Attack)
                DrawKopterValue(ref settings.CR666RocketWarmup, "cr666:warmup",
                    text.Pick("火箭筒预热等待 ", "Rocket launcher warmup ") + settings.CR666RocketWarmup.ToString("0.##") + text.Pick(" 秒", " s"),
                    text.Pick("0～2 秒，默认 0.2 秒。调整展开后的首发等待，保留展开动画和后续射速。", "0–2 s, default 0.2 s. Adjusts the first-shot wait after deployment while preserving deployment animation and subsequent fire rate."),
                    next, 0f, Settings.MaximumCR666RocketWarmup, 0.05f);
            GUILayout.EndVertical();
            GUILayout.Space(8f);
            return next;
        }

        private static void DrawKopterValue(ref float amount, string control, string heading, string description, bool enabled,
            float minimum, float maximum, float step)
        {
            GUILayout.Space(18f);
            GUILayout.Label(heading, label);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && enabled;
            float adjusted = DrawValueSlider(control, amount, minimum, maximum, step, 1f);
            GUI.enabled = previousEnabled;
            if (!Mathf.Approximately(amount, adjusted)) { amount = adjusted; pendingValueChange = true; }
            GUILayout.Label(description, help);
        }

        private static void DrawRangeLabels(string minimum, string maximum)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(minimum, rangeLabel, GUILayout.ExpandWidth(false));
            GUILayout.FlexibleSpace();
            GUILayout.Label(maximum, rangeLabel, GUILayout.ExpandWidth(false));
            GUILayout.EndHorizontal();
        }

        private static void DrawLanguage(Settings settings, SettingsUiText text)
        {
            DrawHeading(text.LanguageLabel, text.LanguageIntro);
            int current = string.Equals(settings.SettingsLanguage, "en", StringComparison.OrdinalIgnoreCase) ? 1 :
                string.Equals(settings.SettingsLanguage, "zh", StringComparison.OrdinalIgnoreCase) ? 2 : 0;
            int next = GUILayout.SelectionGrid(current, text.LanguageChoices, 3, toolbar,
                GUILayout.ExpandWidth(true));
            if (next != current)
                settings.SettingsLanguage = next == 1 ? "en" : next == 2 ? "zh" : "system";
            GUILayout.Space(12f);
            DrawInfo(text.RulesLabel, text.RulesInfo);
            DrawInfo(text.SynchronizationLabel, text.SynchronizationInfo);
        }

        private static void DrawHeading(string heading, string description)
        {
            GUILayout.Label(heading, title);
            GUILayout.Label(description, help, GUILayout.ExpandWidth(true));
            GUILayout.Space(10f);
        }

        private static void EnsureStyles()
        {
            if (navigationPanel != null) return;
            navigationPanel = CreatePanel(new Color(0.05f, 0.07f, 0.12f, 1f), new RectOffset(8, 8, 10, 10));
            contentPanel = CreatePanel(new Color(0.08f, 0.11f, 0.17f, 1f), new RectOffset(14, 14, 12, 14));
            sectionPanel = CreatePanel(new Color(0.12f, 0.16f, 0.23f, 1f), new RectOffset(12, 12, 10, 12));

            Color primary = Color.white;
            title = new GUIStyle(GUI.skin.label);
            title.fontSize = 18;
            title.fontStyle = FontStyle.Bold;
            title.wordWrap = true;
            title.normal.textColor = primary;
            label = new GUIStyle(GUI.skin.label);
            label.fontSize = 14;
            label.fontStyle = FontStyle.Bold;
            label.wordWrap = true;
            label.normal.textColor = Color.white;
            help = new GUIStyle(GUI.skin.label);
            help.fontSize = 13;
            help.wordWrap = true;
            help.stretchWidth = true;
            help.normal.textColor = new Color(1f, 0.65f, 0.25f, 1f);
            rangeLabel = new GUIStyle(help);
            rangeLabel.wordWrap = false;
            rangeLabel.stretchWidth = false;
            toggle = new GUIStyle(GUI.skin.toggle);
            toggle.fontSize = 14;
            toggle.wordWrap = true;
            toggle.fixedHeight = 0f;
            toggle.padding.top = 5;
            toggle.padding.bottom = 5;
            numberInput = new GUIStyle(GUI.skin.textField);
            foreach (GUIStyle style in new[] { toggle, numberInput })
                foreach (GUIStyleState state in new[] { style.normal, style.hover, style.active, style.focused,
                    style.onNormal, style.onHover, style.onActive, style.onFocused }) state.textColor = Color.white;

            Texture2D normal = CreateBackground(new Color(0.32f, 0.16f, 0.07f, 1f), null);
            Texture2D hover = CreateBackground(new Color(0.50f, 0.25f, 0.08f, 1f), null);
            Texture2D active = CreateBackground(new Color(0.70f, 0.36f, 0.09f, 1f), null);
            Texture2D selected = CreateBackground(new Color(0.62f, 0.25f, 0.06f, 1f),
                new Color(0.82f, 0.40f, 0.09f, 1f));
            Texture2D selectedHover = CreateBackground(new Color(0.78f, 0.34f, 0.07f, 1f),
                new Color(0.96f, 0.54f, 0.13f, 1f));
            Texture2D selectedActive = CreateBackground(new Color(0.88f, 0.44f, 0.10f, 1f),
                new Color(1f, 0.66f, 0.20f, 1f));
            toolbar = new GUIStyle(GUI.skin.button);
            toolbar.border = new RectOffset(7, 7, 7, 7);
            toolbar.padding = new RectOffset(4, 4, 5, 5);
            toolbar.fontSize = 14;
            toolbar.fixedHeight = 38f;
            toolbar.wordWrap = true;
            toolbar.alignment = TextAnchor.MiddleCenter;
            toolbar.contentOffset = Vector2.zero;
            SetState(toolbar.normal, normal, primary);
            SetState(toolbar.hover, hover, primary);
            SetState(toolbar.active, active, primary);
            SetState(toolbar.focused, hover, primary);
            SetState(toolbar.onNormal, selected, Color.white);
            SetState(toolbar.onHover, selectedHover, Color.white);
            SetState(toolbar.onActive, selectedActive, Color.white);
            SetState(toolbar.onFocused, selectedHover, Color.white);
            navigation = new GUIStyle(toolbar);
            selectedNavigation = new GUIStyle(navigation);
            selectedNavigation.fontStyle = FontStyle.Bold;
            SetState(selectedNavigation.normal, selected, Color.white);
            SetState(selectedNavigation.hover, selectedHover, Color.white);
            SetState(selectedNavigation.active, selectedActive, Color.white);
            SetState(selectedNavigation.focused, selectedHover, Color.white);
            enemyButton = new GUIStyle(navigation);
            enemyButton.fixedHeight = 0f;
            enemyButton.stretchHeight = false;
            enemyButton.padding.top = enemyButton.padding.bottom = 9;
            selectedEnemyButton = new GUIStyle(selectedNavigation);
            selectedEnemyButton.fixedHeight = 0f;
            selectedEnemyButton.stretchHeight = false;
            selectedEnemyButton.padding.top = selectedEnemyButton.padding.bottom = 9;
        }

        private static void SetState(GUIStyleState state, Texture2D background, Color color)
        {
            state.background = background;
            state.textColor = color;
        }

        private static GUIStyle CreatePanel(Color color, RectOffset padding)
        {
            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.normal.background = CreateBackground(color, null);
            style.border = new RectOffset(7, 7, 7, 7);
            style.padding = padding;
            style.margin.left = style.margin.right = 0;
            return style;
        }

        private static Texture2D CreateBackground(Color fill, Color? highlight)
        {
            // Same rounded panels and warm selection highlight as CMM, without a CMM dependency.
            Texture2D texture = new Texture2D(24, 24, TextureFormat.RGBA32, false);
            for (int y = 0; y < 24; y++)
            {
                Color color = highlight.HasValue && y >= 20
                    ? Color.Lerp(fill, highlight.Value, (y - 19) / 4f) : fill;
                for (int x = 0; x < 24; x++)
                {
                    float dx = Mathf.Max(7f - x - 0.5f, x + 0.5f - 17f);
                    float dy = Mathf.Max(7f - y - 0.5f, y + 0.5f - 17f);
                    texture.SetPixel(x, y, dx > 0f && dy > 0f && dx * dx + dy * dy > 49f
                        ? Color.clear : color);
                }
            }
            texture.Apply();
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            backgrounds.Add(texture);
            return texture;
        }

        internal static void Release()
        {
            foreach (Texture2D texture in backgrounds) UnityEngine.Object.Destroy(texture);
            backgrounds.Clear();
            navigationPanel = contentPanel = sectionPanel = null;
            navigation = selectedNavigation = toolbar = null;
            title = label = help = toggle = null;
            selectedPanel = 0;
            selectedEnemy = EnemyId.Unsupported;
            enemyScroll = Vector2.zero;
            scrollPosition = Vector2.zero;
        }
    }
}
