using System;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal sealed class SettingsUiText
    {
        internal bool Chinese;
        internal string Pick(string zh, string en) { return Chinese ? zh : en; }
        internal string[] Groups { get { return Chinese ? new[] { "普通敌人", "异形", "地狱敌人", "蠕虫", "首领", "载具" } : new[] { "Normal", "Aliens", "Hell", "Worms", "Bosses", "Vehicles" }; } }
        internal string LanguageLabel { get { return Pick("语言与说明", "Language & help"); } }
        internal string BulkLabel { get { return Pick("批量调整", "Batch adjustments"); } }
        internal string LanguageIntro { get { return Pick("可进入类别置顶的批量调整统一修改支持的数值，也可逐敌人配置；更改立即保存。", "Use each category's pinned batch page or adjust enemies individually. Changes save immediately."); } }
        internal string[] LanguageChoices { get { return new[] { Pick("跟随系统", "Follow system"), Pick("英文", "English"), Pick("中文", "Chinese") }; } }
        internal string EnabledSuffix { get { return Pick(" · 已开启", " · On"); } }
        internal string DisabledSuffix { get { return Pick(" · 已关闭", " · Off"); } }
        internal string RulesLabel { get { return Pick("开关范围", "Switch scope"); } }
        internal string RulesInfo { get { return Pick("可进入分类置顶的批量调整统一修改数值，或选择具体敌人逐项开关增强；同类变体分别保存，批量修改保留各敌人独立开关。旧版开关仅用于首次迁移，原先关闭的功能保持关闭。关闭该敌人全部选项后，后续决策回到原生。有效目标、拥有权、原生阶段和同步是启用增强的基础约束。修改设置会清理本端计划，受保护攻击和冷却继续完成。UMM 总开关停用整个插件。", "Use the pinned batch page to adjust values or select an enemy to manage switches; variants save separately and batch changes preserve individual switches. Initial migration preserves disabled legacy features. Turn all of an enemy's options Off for native future decisions. Valid targets, ownership, native phases and synchronization remain required. Changes clear local plans while protected attacks and recovery finish. UMM's switch disables the plugin."); } }
        internal string SynchronizationLabel { get { return Pick("联机说明", "Multiplayer"); } }
        internal string SynchronizationInfo { get { return Pick("各端使用相同版本与一致设置，配置仅保存在本端。敌人所属端决策，其他端消费原生动作与目标消息。此插件不替代 CMM 的 Workshop 效果修复。", "Use matching versions and settings on all peers; settings are local. The owner decides and peers consume native actions and target messages. This does not replace CMM Workshop effect fixes."); } }

        internal string KopterCooldownLabel(float value)
        { return Pick("机枪每轮冷却：", "Chaingun burst cooldown: ") + value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + Pick(" 秒", " s"); }

        internal string KopterWarmupLabel(float value)
        { return Pick("机枪首发预热：", "Chaingun warmup before first shot: ") + value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + Pick(" 秒", " s"); }

        internal string KopterAttackDistanceLabel(float value)
        { return Pick("机枪扫射站位距离：", "Chaingun firing distance: ") + value.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + Pick(" 像素", " px"); }

        internal string KopterCloseRetreatLabel(float value)
        { return Pick("近距回撤触发范围：", "Close-range retreat trigger: ") + value.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + Pick(" 像素", " px"); }

        internal string TuningLabel(EnemyId enemy, Enhancement feature, float value)
        {
            if (enemy == EnemyId.CR666 && feature == Enhancement.Pursuit && value > 0f)
                return Pick("遮挡时单次追击最多 ", "Maximum pursuit step while sight is blocked ") +
                    value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + Pick(" 格", " tiles");
            return TuningLabel(feature, value);
        }

        internal string TuningDefault(EnemyId enemy, Enhancement feature)
        { return Pick("默认值 ", "Default ") + TuningAmount(feature, EnemyTuning.Default(enemy, feature)); }

        internal string TuningLabel(Enhancement feature, float value)
        {
            if (feature == Enhancement.ResponseTime)
                return Pick("新增反应延迟：", "Added response delay: ") + value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + Pick(" 秒", " s");
            if (value == 0f) return Pick("当前：原版（本项增强不介入）", "Current: native (this enhancement does not intervene)");
            string number = value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            switch (feature)
            {
                case Enhancement.Reaction: return Pick("原生发现等待缩短 ", "Native discovery wait reduced by ") + (value * 100f).ToString("0") + "%";
                case Enhancement.Memory: return Pick("记忆时间：", "Memory duration: ") + number + Pick(" 秒", " s");
                case Enhancement.Pursuit: return Pick("出生点左右最多 ", "Maximum distance either side of spawn: ") + number + Pick(" 格", " tiles");
                case Enhancement.GrenadeAvoidance: return Pick("引爆前 ", "Start evading with ") + number + Pick(" 秒开始避险", " s left on the fuse");
                case Enhancement.Intel: return Pick("情报水平距离：", "Horizontal intel range: ") + number + Pick(" 格（垂直为一半）", " tiles (half vertically)");
                case Enhancement.Hover: return Pick("相对原悬停高度最多调整 ", "Maximum shift from native hover height: ") + number + Pick(" 像素", " px");
                case Enhancement.Targeting: return Pick("当前可见目标的距离优先：", "Current visible target distance preference: ") + (value * 100f).ToString("0") + "%";
                case Enhancement.MovementSpeed: return Pick("移动速度：", "Movement speed: ") + number + "×";
                default: return Pick("最大预判领先：", "Maximum prediction lead: ") + number + Pick(" 像素", " px");
            }
        }
        internal string TuningMinimum(EnemyId enemy, Enhancement feature)
        {
            float minimum = EnemyTuning.Minimum(enemy, feature);
            if (feature == Enhancement.ResponseTime) return Pick("0 秒（无额外延迟）", "0 s (no added delay)");
            return minimum <= 0f ? Pick("原版", "Native") : TuningAmount(feature, minimum);
        }
        internal string TuningMaximum(EnemyId enemy, Enhancement feature)
        { return Pick("上限：", "Maximum: ") + TuningAmount(feature, EnemyTuning.Maximum(enemy, feature)); }

        private string TuningAmount(Enhancement feature, float value)
        {
            if (feature == Enhancement.Reaction || feature == Enhancement.Targeting) return (value * 100f).ToString("0") + "%";
            string number = value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            switch (feature)
            {
                case Enhancement.MovementSpeed: return number + "×";
                case Enhancement.Memory: case Enhancement.GrenadeAvoidance: case Enhancement.ResponseTime: return number + Pick(" 秒", " s");
                case Enhancement.Pursuit: case Enhancement.Intel: return number + Pick(" 格", " tiles");
                default: return number + Pick(" 像素", " px");
            }
        }

        internal string FeatureName(EnemyId enemy, Enhancement feature)
        {
            switch (feature)
            {
                case Enhancement.Memory: return Pick("目标记忆", "Target memory");
                case Enhancement.Pursuit: return enemy == EnemyId.Terrorkopter ? Pick("实时追击至攻击位置", "Follow into attack range") : enemy == EnemyId.CR666 ? Pick("追击与拉开距离", "Pursuit and spacing") : Pick("追击与接近走位", "Pursuit and positioning");
                case Enhancement.Evasion: return enemy == EnemyId.CR666 ? Pick("攻击避让与安全落点", "Evade attacks and choose safe landings") : Pick("预判攻击并避让", "Anticipate and evade attacks");
                case Enhancement.GrenadeAvoidance: return Pick("手雷与技能避险", "Grenade and skill avoidance");
                case Enhancement.Intel: return Pick("分享与接收友军情报", "Share and receive allied intel");
                case Enhancement.Coordination: return Pick("协作站位", "Coordinated positioning");
                case Enhancement.Reaction: return Pick("发现玩家立即反应", "Immediate discovery response");
                case Enhancement.AttackPrediction: return Pick("攻击预判", "Attack prediction");
                case Enhancement.PursuitPrediction: return Pick("追击预判", "Pursuit prediction");
                case Enhancement.Detonation: return Pick("有效范围立即引爆", "Immediate blast-range detonation");
                case Enhancement.Hover: return Pick("调整悬停高度", "Adjust hover height");
                case Enhancement.EscapeRoute: return Pick("优先选择可达逃跑点", "Reachable escape-point selection");
                case Enhancement.EscapeReplan: return Pick("逃跑路线失效时重选", "Replan invalid escape routes");
                case Enhancement.Targeting: return Pick("优先维持当前可见目标", "Prefer current visible target");
                case Enhancement.MovementSpeed: return Pick("移动速度倍率", "Movement speed multiplier");
                case Enhancement.ResponseTime: return Pick("动态反应延迟", "Dynamic response delay");
                case Enhancement.AimPrediction: return Pick("提前瞄准", "Lead aim");
                case Enhancement.Deployment: return Pick("尽快部署", "Prompt deployment");
                case Enhancement.ThrowDirection: return Pick("向目标方向投兵", "Throw troops toward the target");
                case Enhancement.Guard: return Pick("朝向目标保持警戒", "Face the observed threat");
            }
            switch (enemy)
            {
                case EnemyId.AttackDog: case EnemyId.Hellhound: case EnemyId.Xenomorph: case EnemyId.XenomorphBrainbox: return Pick("有机会立即扑击", "Lunge at a clear opportunity");
                case EnemyId.Brute: return Pick("有机会立即冲锋", "Charge at a clear opportunity");
                case EnemyId.Facehugger: case EnemyId.Snake: return Pick("尽快咬击或蓄力跳扑", "Prompt bite or windup leap");
                case EnemyId.SkinnedMook: case EnemyId.Screecher: return Pick("近身主动接触", "Close-contact approach");
                case EnemyId.Baneling: case EnemyId.LostSoul: return Pick("有效位置立即俯冲", "Dive from a valid position");
                case EnemyId.Warlock: return Pick("有效机会尽快施法", "Cast at a clear opportunity");
                case EnemyId.Boomer: return Pick("有效机会立即喷吐", "Spit at a clear opportunity");
                case EnemyId.Executioner: return Pick("有效机会立即施放火墙", "Use the fire wall at a clear opportunity");
                case EnemyId.MookGeneral: return Pick("有效机会尽快召援", "Call reinforcements at an opportunity");
                case EnemyId.EliteBruiser: return Pick("安全技能机会决策", "Safe native skill opportunities");
                case EnemyId.Terrorkopter: return Pick("升降扫射与有效投弹", "Vertical strafing and aimed bomb drops");
                case EnemyId.CR666: return Pick("移动导弹与攻击机会", "Mobile rockets and attack opportunities");
                case EnemyId.SatanMiniboss: case EnemyId.StealthTank: case EnemyId.Terrorbot: case EnemyId.Megacockter: return Pick("攻击周期锁点与机会决策", "Cycle target lock and attack opportunities");
                case EnemyId.Motorbike: case EnemyId.MotorbikeNuclear: return Pick("有效距离立即触发攻击", "Trigger attack at effective range");
                default: return Pick("有机会立即开火", "Fire at a clear opportunity");
            }
        }

        internal string FeatureHelp(EnemyDefinition enemy, Enhancement feature)
        {
            string detail;
            switch (feature)
            {
                case Enhancement.Memory: detail = Pick("记住最后可见位置，失去视线后不读取玩家新位置。默认 ", "Remember the last visible position without tracking hidden movement. Default ") +
                    EnemyTuning.Default(enemy.Id, feature).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + Pick(" 秒。", " s."); break;
                case Enhancement.Pursuit: detail = enemy.Id == EnemyId.CR666 ? Pick("扩大原生感知后持续锁定目标，沿有支撑的地面接近或后撤以保持距离。遮挡时沿安全地面追到最后观察位置，不触发原生随机超级跳。", "Keep a target locked with the native wide search, then approach or back away on supported ground to manage spacing. When sight is blocked, follow the last observed point along safe ground without triggering the native random super jump.") : enemy.Group < 3 ? Pick("在出生点两侧的指定距离内接近、追击和拉距，默认 16 格；攻击自带位移另行处理。", "Approach, pursue and keep spacing within the set distance either side of spawn. Default 16 tiles; attack movement is separate.") : Pick("在安全通路上接近目标，保留原生车速和出口要求。", "Approach on clear routes, preserving native speed and exit requirements."); break;
                case Enhancement.GrenadeAvoidance: detail = Pick("依据来袭弹体、危险装置、火焰与气体传播、反弹区和近战冲刺寻找安全撤离通路；下方秒数只控制定时手雷。独立像素伤害区域沿用精确识别，没有通路时保留原生反应。", "Seek clear retreat routes from incoming projectiles, harmful devices, fire and gas propagation, return zones and melee rushes. The seconds below control timed grenades only. Pixel damage regions keep exact detection; preserve native reactions when no route is clear."); break;
                case Enhancement.Intel: detail = Pick("与同拥有端附近友军分享直接观察。双方须开启情报和目标记忆，转述不延长记忆。", "Share direct observations with nearby allies on the same owner. Both need intel and memory; reports do not extend memory."); break;
                case Enhancement.Coordination: detail = Pick("增强追击时避让友军占用的站位，保持适用间距；独立于情报共享。", "Avoid allied occupied positions during enhanced pursuit and keep appropriate spacing, independently of intel sharing."); break;
                case Enhancement.Reaction: detail = enemy.Group == 4 ? Pick("直接看到玩家时启用本首领的发现入口；保留原生入场与阶段保护。", "Use this boss's discovery opportunity, preserving native intro and phase protections.") : Pick("按比例缩短当次原生发现队列中的等待：0% 保留原版，50% 等待减半，100% 立即响应。原版秒数因敌人及当次状态而异；已提交攻击和恢复继续完成。", "Reduce waits in the actual native discovery queue: 0% keeps native behavior, 50% halves the wait, 100% responds immediately. Native seconds vary by enemy and state; committed attacks and recovery finish."); break;
                case Enhancement.AttackPrediction: detail = Pick("按可见采样速度预判攻击，领先上限由下方设置；需要攻击增强。关闭后使用观察位置。", "Lead attacks using visible motion samples, up to the limit below. Requires attack enhancement; Off uses the observed point."); break;
                case Enhancement.PursuitPrediction: detail = Pick("追击时预判拦截，领先上限由下方设置；需要追击增强。关闭后追到观察位置。", "Intercept during enhanced pursuit, up to the lead limit below. Requires pursuit; Off follows the observed point."); break;
                case Enhancement.Detonation: detail = Pick("逐帧核对玩家身体中心、视线与原生伤害半径，进入有效范围就提交原生引爆。独立于追击，不改变伤害和范围。", "Check body center, sight and native damage radius every frame and request native detonation. Independent of pursuit; damage and radius stay native."); break;
                case Enhancement.Hover: detail = Pick("根据可见目标调整喷气高度并核对身体净空，下方限制相对原高度的调整幅度；独立于水平追击，关闭时恢复原高度。", "Adjust hover height toward the visible target with body clearance, within the maximum shift below. Independent of horizontal pursuit; Off restores the original height."); break;
                case Enhancement.EscapeRoute: detail = Pick("首次警觉或重新选点时优先选择完整可达路线，保留警告和进门动作。", "Choose fully reachable escape routes at discovery or reselection, preserving warning and door-entry actions."); break;
                case Enhancement.EscapeReplan: detail = Pick("逃跑点或路线失效时重新选择；可达选点关闭时使用原生选点规则。", "Reselect invalid escape points or routes, using native selection if reachable-point selection is Off."); break;
                case Enhancement.Targeting: detail = Pick("给当前可见目标距离优先，减少频繁换人，默认 15%；关闭后选择最近可见玩家。", "Prefer the current visible target to reduce switching. Default 15%; Off selects the nearest visible player."); break;
                case Enhancement.MovementSpeed: detail = Pick("1 倍为原生移动速度；只调整自主移动，不改变弹速和攻击冷却。固定路线与固定单位不提供此项。", "1× is native movement speed. Scale autonomous movement without changing projectile speed or attack cooldowns. Fixed-route and stationary enemies are excluded."); break;
                case Enhancement.ResponseTime: detail = Pick("原版没有统一的固定反应秒数，由敌人的动作队列和状态决定。本项只增加增强决策与移动预判的更新间隔，0 秒不额外延迟；数值越大，跟随转向和处理威胁越慢。", "Native reaction has no single fixed duration; it depends on the enemy's action queue and state. This setting adds time between enhanced decisions and motion predictions. 0 s adds no delay; higher values slow responses to turns and threats."); break;
                case Enhancement.AimPrediction: detail = Pick("按已观察位移与弹速提前瞄准，领先上限由下方设置；关闭后使用观察位置，武器节奏保持原生。", "Lead aim from observed motion and projectile speed, up to the limit below. Off uses the observed point; weapon timing stays native."); break;
                case Enhancement.Deployment: detail = enemy.Id == EnemyId.Blimp ? Pick("发现有效目标后尽快完成原生一次下降并投兵，不增加水平飞行。", "Use the native one-time descent and troop drop after spotting a valid target, without horizontal steering.") : Pick("安全停车和出口条件满足就停车投兵；接近由追击控制，投兵数量保持原生。", "Stop and deploy when parking and exit clearance allow. Approach uses pursuit; troop counts stay native."); break;
                case Enhancement.ThrowDirection: detail = Pick("原生投兵阶段选择朝向已观察目标且出口通畅的一侧，不改变投兵数量。", "Choose a clear exit toward the observed target during native troop throwing, without changing troop counts."); break;
                case Enhancement.Guard: detail = Pick("没有追击动作时朝向观察到的威胁保持警戒；独立于追击。", "Face the observed threat when no enhanced pursuit action is selected, independently of pursuit."); break;
                default: detail = Pick("在有效机会提交本敌人的原生动作，保留通路、净空、完整攻击和冷却；关闭后由原生决定攻击。", "Commit this enemy's native actions at a valid opportunity, preserving clearance, full attacks and cooldown. Off lets native AI decide attacks."); break;
            }
            if (enemy.Id == EnemyId.Terrorkopter)
            {
                if (feature == Enhancement.AimPrediction) detail = Pick("结合弹道飞行、剩余预热和机体响应提前瞄准，下方限制弹道领先距离。动态反应延迟会减慢位置与速度采样，转向后可能沿用上一趋势；关闭后使用观察位置。", "Lead aim using projectile flight, remaining warmup and aircraft response; the limit below caps flight lead. Response delay slows motion sampling and can retain the previous trend after a turn. Off uses the observed point.");
                if (feature == Enhancement.Pursuit) detail = Pick("发现后持续锁定存活玩家，按完整机身净空绕障。下方可调机枪扫射站位距离和近距回撤触发范围；回撤范围设为 0 可关闭近距回撤。玩家站上机体支撑面后会被吸向顶部螺旋桨，接触桨叶后绞杀，直升机继续追击。", "Keep pursuing a discovered living player with full hull clearance. Set the chaingun firing distance and close-range retreat trigger below; 0 disables close retreat. Riders on the hull are pulled toward the top rotor and crushed on blade contact while pursuit continues.");
                if (feature == Enhancement.Attack) detail = Pick("接近、绕侧和避让中保留有效预热、扫射及投弹机会，持续修正机体高度；保持原生水平子弹、预热、收枪及下方冷却。失效射路的弹槽跳过。", "Keep useful preheat, strafing and bomb opportunities while approaching, flanking and evading. Correct aircraft height with native horizontal bullets, windup, spin-down and the cooldown below. Skip blocked shot slots.");
                if (feature == Enhancement.Evasion) detail = Pick("预测攻击动作、弹体和已识别伤害区域，选择机身能通过的避让方向。遥控火箭和锁定本机的追踪弹会提前触发重规划，并计入转向或爆炸范围；完全自定义伤害仍可能需要区域适配。", "Predict attacks, projectiles and recognized damage areas, then evade along clear hull routes. Remote rockets and guided bullets targeting the aircraft can trigger early replanning, including turns or blast reach. Fully custom damage may need an area adapter.");
            }
            if (enemy.Id == EnemyId.Megacockter && feature == Enhancement.AimPrediction) detail += Pick(" 榴弹调整仅用于已启用榴弹的 ShootAtBottom 阶段。", " Grenade adjustment only applies with the launcher enabled in ShootAtBottom.");
            if (enemy.Id == EnemyId.CR666 && feature == Enhancement.Attack) detail = Pick("追击或后撤时持续发射原生火箭，近身时沿有支撑的地面拉开距离，后退仍朝向观察到的玩家。发射点跟随枪口，首发等待可调，保留展开动画、原生弹道、后续射速、地面恢复与远距离轰炸。", "Fire native rockets while pursuing or backing away. At close range, create distance along supported ground while facing the observed player. Launch from the moving muzzle with an adjustable first-shot wait, preserving deployment animation, native trajectories, subsequent fire rate, ground recovery and distant bombardment.");
            if (enemy.Id == EnemyId.CR666 && feature == Enhancement.Evasion) detail = Pick("与直升机共用来袭弹体和技能区域预测，计入遥控火箭、追踪转向、玩家射击火线及爆炸范围，急迫威胁会提前重规划。优先沿有支撑的路线侧移或后撤，并可同时发射导弹。增强接管时抑制会伤害地块的跳跃，避免高速落地冲击；坑边移动保留支撑检查。尸体推力和复活仍沿用原生。", "Share projectile and skill prediction with the helicopter, including remote rockets, guided turns, player firing lanes and blast reach. Urgent threats trigger early replanning. Prefer supported sidesteps or retreat while continuing to fire. Enhanced control suppresses jumps that damage ground blocks and cause destructive landings. Ledge movement checks support. Corpse knockback and revival stay native.");
            return detail;
        }
    }

    internal static class SettingsUiLocalization
    {
        private static readonly SettingsUiText Chinese = new SettingsUiText { Chinese = true }, English = new SettingsUiText();
        internal static SettingsUiText Get(string preference)
        {
            if (string.Equals(preference, "zh", StringComparison.OrdinalIgnoreCase)) return Chinese;
            if (string.Equals(preference, "en", StringComparison.OrdinalIgnoreCase)) return English;
            return Application.systemLanguage.ToString().StartsWith("Chinese", StringComparison.OrdinalIgnoreCase) ? Chinese : English;
        }
    }
}
