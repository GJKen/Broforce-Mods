# Jotabro 机制与开发指南

[English](development.en.md)

[角色玩法](../README.md) · [安装说明](../Release/README.md) · [本体素材与槽位](../aseprite-source/Readme.md) · [替身素材](../aseprite-source/05_替身_白金之星/Readme.md)

本页维护构建流程、代码入口和实现约束。操作方法见角色玩法；逐次测试过程保留在本地材料中，已有覆盖统一列于文末。

## 目录与依赖

| 位置 | 用途 |
| --- | --- |
| `src/Character/` | 尼奥模板、角色输入、语音、搬运和击退 |
| `src/Combat/` | 受击部件路由、遮挡、去重及伤害提交 |
| `src/Animation/` | 图集合成、身体与手臂配对、绳索、搬运及立绘 |
| `src/Stand/` | 替身连打、追敌、显隐、语音、伤害回传及双头像 |
| `src/TimeStop/` | 行动许可、世界冻结、材质时钟、伤害帧及过关触发 |
| `src/TimeStop/Visuals/` | 白圈、原生扭曲、调色、保色和回收 |
| `aseprite-source/` | 正式 Aseprite 分层源稿 |
| `_Mod/` | 完整运行目录，共 29 个文件 |
| `Release/` | 当前安装包、展开目录和安装说明 |
| `tools/` | 构建、素材导出、版本信息及着色器生成；正式工具按白名单保留，其余本地脚本统一忽略 |

依赖 .NET Framework 3.5 编译器、Aseprite、BroMakerLib 2.6.2、RocketLib 2.4.4、Harmony 和 Unity Mod Manager。游戏及框架程序集由本机安装提供，不随角色发布。

## 构建与部署

### 本机配置与构建

复制 `LocalBroforcePath.props.example` 为 `LocalBroforcePath.props`，填写游戏 Managed、UMM Core、BroMakerLib 和 RocketLib 路径；本机配置不提交。在项目目录执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build.ps1
```

脚本依次导出正式源稿、按 `Jotabro.csproj` 清单编译、更新发行展开目录并生成 `Release/Jotabro.zip`。它使用游戏自带的 Unity 模块，不启动或部署游戏。DLL 开启优化、关闭调试信息，文件对齐为 512 字节。

单独导出素材可指定 Aseprite 路径：

```powershell
.\tools\Export-Art.ps1 -AsepritePath '你的Aseprite.exe路径'
```

### 版本与发布文件

`_Mod/gz.jotabro.mod.json` 是版本来源。`tools/Update-AssemblyInfo.ps1` 在普通构建与工程编译前生成本地 `bin/AssemblyInfo.g.cs`，该文件不提交。1.0.7 对应程序集和文件版本 `1.0.7.0`，产品版本 `1.0.7`。

部署前终止 Broforce 并确认退出，再直接复制完整 `_Mod/` 到当前配置的 `UMM/BroMaker_Storage/GJKen-Jotabro/`。DLL、JSON、图像、映射、声音和着色器须配套更新，文件清单见[安装包内容](../Release/README.md#安装包内容)。

只改文档不重建 DLL 或启动游戏；修改安装说明时，仅同步 ZIP 内的 `README.md` 和 `README.en.md`。

### Jotabro 更名与历史路径

1.0.3 将现用角色类和命名空间改为 `JotabroMod.Jotabro`，同步 `HeroPreset`、角色 JSON、介绍标题、Harmony ID、美术源稿文件名、导出工具、工程与安装包。旧名只用于升级说明、原始参考素材和历史记录。

| 旧路径或标识 | 当前路径或标识 |
| --- | --- |
| `CustomBro/Jotaro/` | `CustomBro/Jotabro/`，原有本地修改及材料随目录保留 |
| `Jotaro.csproj`、`Jotaro.dll`、`Jotaro.json`、`gz.jotaro.mod.json` | 对应的 `Jotabro.csproj`、`Jotabro.dll`、`Jotabro.json`、`gz.jotabro.mod.json` |
| 现用动作源稿中的 `jotaro_动作`、`白金之星_动作` | `英文动作名_中文动作名`，不带角色名；如 `run_跑步.aseprite`、`barrage-upper-body_出拳上半身.aseprite`，像素、图层和时长不变 |
| `Release/Jotaro.zip`、`GJKen-Jotaro/` | `Release/Jotabro.zip`、`GJKen-Jotabro/` |

`archive/`、`materials/` 和本地 `docs/history.md` 的原始正文与文件名保留，只将其所在项目根映射到新目录；历史绝对路径按首行映射查找。一次性工具读取旧稿时仍使用归档原名。第三方 `角色参考/` 原素材不随角色更名改写。本地排除规则同步到新路径，材料不会因改名扩大提交范围。

原 `README.md`、`README.en.md` 的逐版本验证段落，以及本指南中的历史构建数量和更名验证记录，归入本地 `materials/history/versions.md`。公开指南保留当前行为、必要验证结论与未验边界；历史材料由本地排除规则忽略。

着色器内部使用 `Jotabro/` 名称与 `jotabro-clock-` 资源标识，私有常量缓冲区为 `JotabroClockCB`；该绑定保持与原生名称等长，保留着色器程序偏移及指令。

## 专属战役

`_Mod/Jotabro's Vengeance.bfc` 是随角色发布的三关战役，地图署名 Airmongsity。`Jotabro.json` 的 `unlockConfig.method` 为 `UnlockLevel`，相对路径指向该文件；BroMaker 的角色详情页负责显示与启动地图，角色自身无需新增加载代码。

BroMaker 2.6.2 在解锁方式或地图相对路径变化时重新建立角色的解锁状态。从原先默认可用的旧版升级到地图解锁，会重新锁定角色并要求通关战役；已采用同一解锁方式与路径的版本会保留已完成的解锁记录。由旧名 Jotaro 迁移时，旧角色 ID 的记录也不会自动转入 Jotabro。

每关追加 `BroMaker - Force Custom Bro` 动作，指定 `ForcedBros=["Jotabro"]`、`EnableForced=true`、`RunAtLevelStart=true`。仅第三关追加 `LevelSuccess` 触发器，执行 `BroMaker - Play Custom Bro Cutscene`（`broName="Jotabro"`）及原生 `LevelEndSuccess`，兼顾首次解锁和已解锁后的重玩退出。前两关不含解锁动作。

自定义动作通过 RocketLib 的 `WeatherActionInfo` 编码保存；修改动作名称或角色 ID 时须同步地图。地形、敌人、机关、原有关卡设置及触发器沿用原地图；构建脚本将 `.bfc` 与其他运行文件一起打包，独立的原始地图不参与覆盖。

## 普通攻击、绳索与搬运

### 本体攻击与绳索

| 入口 | 实现要点 |
| --- | --- |
| `Jotabro.FireWeapon()` | 敌人承受 5 点基础拳击伤害；普通地形使用独立的 9 点命中，避免 Boss 或载具叠加地形伤害 |
| 小刀与 `TryMeleeTerrain()` | 敌人使用 4 点 `Knifed` 伤害，附近物件使用 3 点，地形沿用原生近战入口 |
| `ZiplineAttackState` | 绳索攻击绕过尼奥脱绳及空中冲刺，播放 6 帧，每帧 0.033 秒，总长 0.198 秒；重复起手不重置时钟 |

本体攻击保留墙体遮挡、原生护甲和无敌规则。绳索攻击在脱绳、近战、特殊技能、搬运或失能时结束；完整动作主稿第1帧映射身体槽119～124作为待机，第2～7帧映射身体槽256～261作为攻击。两者均包含身体、抓绳手、右手和金链，运行时关闭独立手臂，保留源稿图层遮挡。

绳索或挂顶的小刀近战使用身体槽262～268，来自肩位校正后的右臂、刀具与固定绳索身体合成稿。`AnimateKnifeMelee()` 继续调用原生方法处理伤害、帧间停顿、连击与投掷交互，再替换绳索画面；非绳索近战保持原生选帧。挂顶入口主动推进近战或投掷动画，小刀取消后恢复挂顶状态；近战显示偏移固定为滑索0、挂顶-2。此项仅完成静态验证，实机效果由用户验证。

本体拳击与小刀近战命中后，拥有端的 `TryPlayHitVoice()` 按 45% 概率通过 `PlayHitVoiceRPC()` 请求短促欧拉语音。各端的 `StandVoice.PlayHit()` 为每个角色独立维护 `nextHitTime`，使用 `Time.unscaledTime` 计时，并在每次调用 `PlayOneShot()` 开始播放后，将下一次允许播放的时间设为当前时间加 0.1 秒。间隔内的请求直接忽略，不排队，也不延长间隔。此项已完成编译、打包及部署文件一致性核对，实机试听仍待验证。

`JotabroCarry.SetGestureAnimation()` 先拦截搬运期间及组合键消耗的秀肌肉请求，再在 `doingMelee` 为真且新手势不是 `None` 时调用 `CancelMelee()`，最后进入原生手势入口。这沿用 MichaelBro 的处理顺序，避免手势重置共用动画帧后，近战状态未清理，原生近战移动分支持续压住下落速度。清除手势的 `None` 请求保留原有近战流程。此修复仅完成编译与静态核对，小刀后持续按秀肌肉及搬运组合键的实际表现仍待用户验证。

### 时停搬运

`JotabroCarry` 协调输入、RPC、目标和动作，三个辅助类分别负责：

| 类 | 职责 |
| --- | --- |
| `MookPickupInput` | 采样小刀与秀肌肉，两键不限顺序；小刀松开后再次按下才算新的放下输入 |
| `MookPickupTargets` | 先过滤非法目标，再按原版距离规则选最近对象 |
| `MookPickupState` | 前 6 帧按源稿比例压缩至 0.15 秒，第 7 帧保持；提供身体、手臂及敌人位移 |

`CheckInput` 在完成两键采样、具有时停行动许可时直接选取并抱起，无需等待原版长按丢兵，避免先按秀肌肉的手势锁阻断近战。抱起当帧不会把同一次小刀按下当成放下。只按小刀或非时停状态继续使用原版路径。

抱起前 0.15 秒内，`CalculateMovement()` 将水平速度 `xI` 设为 0，`CheckFacingDirection()` 保持起手朝向；进入第 7 帧托举后恢复原生移动和转向。这段起手不额外锁定纵向速度。

目标须存活、激活、敌方、未销毁且 `CanBeThrown()` 成立。查找沿用原版投掷的方向和距离规则：

- 原点为 `(X - Direction × 12, Y)`，先向角色朝向的反方向偏移 12 单位。
- 相对原点的横向距离不超过 30、纵向距离不超过 12，且横向方向须与角色朝向一致。
- 横纵绝对距离之和须小于 31，再按此距离选最近对象；范围并非以本体为中心的对称矩形。

先筛选后选最近对象，尸体、重型或被穿刺目标不会遮挡合法敌人；此查找不另做墙体视线检测。选中目标后，拥有端若发现它已被其他 Jotabro 搬运，会拒绝本次抱起，不在同次查找中改选其他目标。该占用检查发生在发送 RPC 前；接收搬运 RPC 时再次核对目标的基础资格。

当前角色背上的 Skinned Mook 优先，仅对该背部引用接受其原生阵营号 5；抱起时调用 `StopAllHangingStuff()` 清理附着并恢复敌方阵营。目标保持独立层级，继续受世界冻结，避免随本体层级获得行动许可。

搬运支持跑步、冲刺、蹲行和正面爬梯。小刀松开后再次按下会放下；若秀肌肉仍按住，两键组合会在后续帧继续尝试抱起附近合法目标，因此操作说明要求松开两键后再单独按小刀。

已有搬运状态持续到共享时停回收完成，或本体死亡、失能、敌人死亡等清理条件成立。多人中自身行动许可到期只会冻结搬运角色，不会立即放下。贴墙下滑、爬墙、翻身、倒挂和滑索会解除搬运并交回原生动作选帧。身体与前景手臂读取源稿映射，敌人按肩位偏移定位。释放时只恢复原深度并解除跟随，不重设敌人的横纵坐标或速度；共享时停未结束时，敌人继续冻结在释放位置。

已逐项测试以下 20 个 Utility Mod 菜单预设；此表是验证范围，代码没有按名单放行目标。

| 分组 | 菜单预设 |
| --- | --- |
| 常规武装 | Mook、Riot Shield Mook、Grenadier Mook、Bazooka Mook、Suicide Mook |
| 特殊士兵 | Strong Mook、Scientist Mook、Scout Mook、Treasure Mook、Ninja Mook |
| 飞行与指挥 | Jetpack Mook、Jetpack Bazooka Mook、Skinned Mook、Mook General、Alarmist |
| 狗类与地狱敌人 | Attack Dog、Hellhound、Undead Mook、Undead Suicide Mook、Warlock |

这些预设共用 Mook 继承链，仍沿用原生轻型、未被穿刺条件。大型变体不会因名称相近而放行，Xenomorph 及其脑控变体继续受原生不可投掷规则限制。

## 替身追击、伤害与载具

### 状态与命中

`StandAttackState` 控制长按门槛、连打帧和命中节奏，`StarPlatinum` 协调追击，`StandVisibilityState` 控制显隐。长按门槛 0.25 秒，渐入 0.1 秒，闲置 5 秒后渐隐 0.8 秒。搜敌原点为 `(owner.X, owner.Y + 8)`，半径 57.6 游戏单位，按目标受击范围内距原点最近的接触点判断，优先活敌人，其次完整尸体。对单位、受击代理和弹体的搜敌与命中忽略门墙；地形和普通物件仍保留遮挡检查，拳头须接触目标受击范围。

`UpdateHold()` 在采样到松键或 `allowed=false` 时清零计时，即使替身已经显现，每次重新连打仍需连续按满 0.25 秒。`Jotabro.Update()` 在本体存活、未使用特殊技能、未近战、未搬运且未失能时才允许连打。游戏暂停、`timeScale <= 0` 或时停中本体不能行动时不调用 `StarPlatinum.Step()`，长按、正常显隐及追击计时保留；恢复更新后再按当前输入推进或重置。渐隐中重新召唤时，`StandVisibilityState` 按剩余渐隐比例换算渐入进度，不从全透明重新播放。

连打循环源稿第 3～13 帧，每帧 0.02 秒，在第 3、6、9、12 帧各结算 2 点基础伤害。掉帧不补发跳过的命中。`StandBarrageTiming` 用 -50 dBFS 阈值确定每轮语音首个和最后一个有效采样，并将收手边界提前 0.2 秒。出拳请求在这个连续区间内有效，音节间的短暂静音不会单独停拳；当前约 4.023 秒一轮，首尾停顿合计约 266 毫秒。

`PunchCombat` 遍历原生单位、受击代理和 `Map.damageableProjectiles`，保留阵营、范围、无敌、激活状态、完整尸体及按拳去重。已碎尸的 `destroyed` 对象立即退出追击。导弹和锯齿只在时停中自动追击，结束后清除缓存；正常时间拳头接触仍可命中。

本体拳击和替身的每次 `Hit()` 结算最多伤害一个存活 `Unit`；小刀使用 `single` 分支，优先存活目标，再在同类中选最近的一个。尸体、弹体和没有 `Unit` 的独立受击部件按各自命中及去重规则处理，范围重叠不代表所有活体单位同时受伤。拳击与替身伤害经 `ValueOrchestrator.GetModifiedDamage()` 应用原生伤害倍率，小刀的 `Knifed` 路径直接提交基础 4 点，之后仍由原生受伤规则处理；本体拳击和小刀对完整尸体只提交 0 点伤害的击退，替身才提交碎尸伤害。

`CollisionDamageTarget` 将同一接收者及 `BossPiece.connectedPieces` 归入同拳去重。时停会跳过原生 `Update()` 中的重置，`FrozenDamageFrames` 因此在新渲染帧首次伤害调用时清除 `DamageRelay` 的上一帧记录，并按部件重置 `BossPiece.damagedThisFrame`；同帧去重仍然保留，不因每个碰撞体命中而重复重置。

`StandVoice` 在未获得行动许可时暂停角色语音；连打语音由 `StandVoiceEnvelope` 用 0.04 秒渐入、0.22 秒渐出。松键立即终止出拳请求，声音的淡出不继续造成伤害。

### 爆炸与伤害回传

`StandHitProjectileRPC()` 调用 `Map.DamageProjectile()` 时传入弹体自身 `playerNum`，零延迟执行原版死亡和爆炸。`Rocket.Damage()` 会据此设置爆炸阵营，须保留敌方编号才能按原生规则伤害本体或替身。

`StandDamageProxy` 将替身受伤转交本体，沿用本体无敌保护，不创建独立网络生命。其注册由 `StandVisibilityState.Visible` 控制：除 `Hidden` 外，`Appearing`、`Visible` 和正常的 `Disappearing` 阶段都参与受击，透明度不决定受击区域是否有效。死亡或进车调用 `StarPlatinumVisual.Die()` 时立即执行 `Refresh(false)`，剩余退场画面不再参与受击。

酸池接触通过代理的 `Update()` 单独检查：本机拥有端、本体存活且没有无敌保护、尚未中酸、未暂停并可行动时，在代理接触点 `(X, Y + 8)` 用 2 单位范围查找最近酸池；`fullness > 0.2` 时转交 `Damage(0, DamageType.Acid, ...)`。数值 0 不会取消酸液效果，原生 `TestVanDammeAnim.Damage()` 仍进入中酸分支，因此本体未接触酸池也可能中酸。

`JotabroKnockback` 在共享时停有效期间拦截 `Explosion`、`Fire`、`Plasma` 的 `Knock()`；`Damage()` 仍调用原生伤害逻辑，并在本体存活时恢复受击前的 `xI`、`xIBlast` 和 `yI`。它抑制新增冲量，保留原有速度，不提供额外伤害免疫。

### 死亡与载具

死亡或进车时停止连打、注销受击代理，并由独立 `StandDeathFade` 完成退场。退场沿用当时的显隐进度；完整渐隐为 0.8 秒，已经渐隐或尚未完全渐入时不保证再播放完整 0.8 秒。`StartPilotingUnit()` 同时解除搬运，驾驶员停用后退场动画仍可完成；`DischargePilotingUnit()` 创建新的隐藏替身。离车再召唤的实现尚未完成实机验收。

## 时停与联机接口

### 时序与世界冻结

`TimeStopController` 的 `HarmonyPrepare` 在 BroMaker 加载角色包并执行 `PatchAll()` 时安装时停帧回调与受击补丁，`HarmonyPrefix` 保留 TimeBro 的时停响应入口。批量安装不再由 `Jotabro.Awake()` 在首次选角时触发，避免把这部分同步开销放进随机选角或 Swap Bros 切换流程。当前依赖程序集中的扫描范围为游戏 889 个、BroMaker 4 个帧回调，后续时停世界扫描仍按实际角色类型补齐自定义回调。安装耗时提前到角色包加载阶段，贴图和音频仍沿用现有加载方式。此项仅完成编译与静态核对，尚未测量冷启动后的首次切换帧耗时。

`TimeStopController` 协调发动、行动与回收：`TimeStopWave.EffectDuration` 提供 1 秒发动时长，`TimeStopState` 管理阶段和行动许可（Jotabro 5 秒、TimeBro 2.3 秒），`TimeStopVisual` 计时回收画面，控制器收到 `RecoveryComplete` 后恢复世界。默认回收时长为 1 秒。

正常时间施放时，先由 `AnimateSpecial()` 播放 8 帧投掷起手，在第 5 帧（`frame == 4`）调用 `UseSpecial()`，此时才扣次数并开始 1 秒发动阶段。时停内的加入响应由控制器直接调用技能入口，不再等待这段投掷起手。拥有端发现两段发动语音或发动音效缺失时，不扣次数、不发动。

`beforeAwake.originalSpecialAmmo` 默认设为 3，后续仍执行继承链中的 `TestVanDammeAnim.Awake()` 和 `Start()`。原生逻辑在 `ProcGenGameMode.UseProcGenRules` 下可将默认容量改为 6；出生时还会按模式读取已有弹药，或按 `brosStartWithFullSpecials` 决定满次数／0 次出生。配置中的 3 不保证所有地图与模式都从 3 次开始。

松开特殊键后在自己的行动许可有效时再次按下，可提前进入共享回收，不消耗额外次数；持续按住同一次施放键不会取消。多人许可规则见[角色玩法](../README.md#主动结束与多人响应)。

`TimeStopState.Advance()` 在新的 Jotabro 发动阶段暂停扣减已有许可；TimeBro 经 `RespondAsTimeBro()` 直接加入，不触发新演出，也不调用原生 `TimeBroBoostHeroes()` 解冻普通队友。许可到期者可在共享行动阶段再次消耗次数加入。Jotabro 死亡或销毁时，`EndOwnedBy()` 撤销其许可；没有待完成的发动、也没有有效 Jotabro 许可时开始共享回收。控制器使用 `Time.unscaledDeltaTime` 计时，游戏暂停或 `timeScale <= 0` 时停止推进。

`TimeStopWorld` 判定需冻结帧回调的对象，控制器拦截这些回调并冻结动画、粒子和刚体，`TimeStopShaderClock` 冻结已接入材质的时钟，行动许可单独管理。`DisableWhenOffCamera` 仍可唤醒首次可见的 Mook，让原生 `Start()` 完成贴地，后续角色及 AI 更新继续冻结。旧 `ParticleEmitter` 的 CS0618 提示仅在兼容代码局部关闭。

`WallOfGuns` 本身不继承 `BroforceObject`，需将它及子层级控制器显式纳入冻结范围，暂停开门延迟、震动、升降与收回；世界恢复后继续原状态。GR666 的大手雷使用 `Grenade` → `Shrapnel` 的布尔返回值 `Update()`，现有帧拦截同时冻结其运动和引信。

画面使用尼奥原生扭曲，保留双白圈、黑白变色和行动角色原色。白圈扩大到屏幕外，再完成调色收束；需开启游戏屏幕特效。回收时长为 `TimeStopWave.EffectDuration / Clamp(releaseEffectSpeed, 0.25, 4)`，即 0.25～4 秒；全体在这段回收画面完成后解冻。该参数取最近一次施放者的 `beforeAwake.releaseEffectSpeed`，不改变 5 秒行动许可或音频速度。

进度线由 `TimeStopVisual.OnGUI()` 绘制在最近一次施放者的技能图标下，读取 `TimeStopState.Remaining`，即所有 Jotabro 许可中剩余时长的最大值，显示共享时停进度。TimeBro 的许可不延长该进度，其他玩家也没有各自独立的进度线。

`DeferredFinishTriggers` 在 `LateUpdate()` 中记录具有行动许可且存活的角色进入区域型触发器的行为，筛选条件是该触发器含有 `LevelEndSuccess`、`LevelEndSuccessSilent`、`GoToLevelSilent` 或 `SilentlyFinishWorldMapCampaign` 中至少一种动作。世界恢复后，若记录的角色仍存活、触发器仍有效且属于同一触发器管理器，则调用 `ExecuteTrigger_Networked()`，无需角色仍停留在该区域。这个入口处理整条触发器：所有通过原生主机权限及 Brotality 检查的动作进入原生队列，包括其中的非切关动作。上述四种动作只用于筛选触发器；其他普通触发器在时停期间冻结，恢复后照常判断条件，不补记时停中的区域经过。

### 同步入口

| 接口 | 职责 |
| --- | --- |
| `PublishStandPose()` → `StandPoseRPC()` | 同步替身显隐、连打请求、进度、偏移和朝向；伤害由拥有端提交 |
| `StandHitProjectileRPC()` | 各端执行原生弹体伤害和爆炸 |
| `StartTimeStopRPC()`、`EndTimeStopRPC()` | 同步时停行动许可和共享回收 |
| `MookPickupInputRPC()`、`BeginMookPickupRPC()`、`EndMookPickupRPC()` | 同步组合键状态、搬运目标和放下 |

这些是实现入口，不能据此认定真实双端、晚加入或异常网络已通过验收。

## 动画、头像与HUD

### 图集与动作映射

| 资源 | 格式 |
| --- | --- |
| `sprite-patch.png` | 按动作去重排列的244个逻辑身体槽 |
| `sprite-parts.txt` | 每行记录原槽、共享姿态槽、完整身体变体及 128 字节出拳遮罩 |
| `gun-patch.png` | 按20列紧凑保存普通拳击、搬运手臂与金链遮罩 |
| `gun-parts.txt` | 前 4 列为运行槽、共享格和敌人位移；可选第 5 列指定金链遮罩的原生手臂底图 |
| `mook-pickup.txt` | 抱起源稿各帧秒数，运行时按比例压缩前 6 帧 |

共享格编号仍按 32 列逻辑行距换算。逐动作槽位、部位分层及编辑约束由[本体素材指南](../aseprite-source/Readme.md)维护；替身图集由[白金之星素材指南](../aseprite-source/05_替身_白金之星/Readme.md)维护。导出进图集与运行时可触发须分别核对。

### 双头像与技能图标

`StandPortrait` 独立维护双头像，避免直升机入场延迟初始化。替身头像上排为正常和攻击，下排 RGB 为 20%、alpha 不变，完全隐藏时使用暗色行。双头像间距 24，生命数、玩家名及燃油条放在外侧；技能图标列以首个图标网格朝向头像一侧的边沿与 Lives 对齐，整体平移并保留间距。对齐使用网格局部边界转换到世界坐标，包含 BroMaker 图标偏移，弹药为零时也有效。布局处理父对象、缩放和左右镜像，换角色时恢复文字、燃油条及图标的原位置。此项完成编译与受控坐标测试，实机表现由用户验证。

本体与替身头像在源稿中统一下移 1 像素；生命数和玩家名与头像外缘留 2 像素。时停图标画布为 16×16，中心间距 15，横向偏移 16；暂停标记上移 1 像素，中心青蓝像素左移 1 像素。TestMod 的本机 HUD 缩放独立于角色默认配置。

### 登场立绘

源稿为 192×224、单帧前后两层，分别导出 `intro-portrait.png` 和 `intro-stand.png`。`IntroPortrait` 在原生贴图绑定后复制本体材质、创建独立网格；延迟 0.35 秒后，用 0.95 秒控制后景淡入并向左移动 24 源稿像素。

角色详情页从 `intro-portrait.png` 与 `intro-stand.png` 读取透明图层，在内存中按承太郎前景、白金之星后景合成临时菜单纹理；发布包不包含重复的合成 PNG。介绍仍使用独立网格播放分层动画。

本体始终在前，前后景使用相同排序号，后景世界 Z 固定为本体加 0.001，避免入场倾斜改变遮挡。渐入通过顶点 alpha 保留原版材质混合及退场淡出；跳过、播放结束或清理时只释放自有对象、材质和网格。

`HasHarmonyPatch=true` 使 BroMaker 加载程序集时安装钩子；介绍仅作用于 Jotabro 专用贴图，未生成角色也可菜单回放。首次生成时的介绍由下述兼容入口处理；升级时的解锁变化见[专属战役](#专属战役)。

`FirstSpawnIntro` 在 `StoredHero.LoadBro` 返回 Jotabro 且 `LoadHero.playCutscene` 已置位时，按当前变体调用原介绍入口并消费标记，避开 BroMaker 2.6.2 随后的 `CustomHero` 错误转型。兼容逻辑随角色包发布；普通重生及其他角色不接管。最低框架版本改为已使用 `ICustomHero` 读取此变体的版本后可移除。

## 着色器资源

普通构建直接使用 `_Mod/shaders/` 中 4 个资源包。需要重新生成时，安装 UnityPy 1.25.4 后执行：

```powershell
python .\tools\Build-WorldShaders.py '游戏StreamingAssets目录'
```

生成器将原生着色器时钟绑定改为私有名称，同步修改元数据和压缩程序中的等长标识，保留指令、属性及渲染状态。

## 验证范围

以下区分编译、静态检查、受控实机样本与完整验收，未通过的边界继续保留。

| 范围 | 已有覆盖 | 边界 |
| --- | --- | --- |
| 构建与发行 | 当前 1.0.7 已完成编译打包、版本属性及 29 个运行文件与发布包和部署目录的一致性核对 | 不代表玩法验收 |
| 专属战役 | 游戏原生 XML 解析与压缩往返通过；更新后的三关仅追加角色指定与最终解锁触发器，原内容一致 | 静态验证；选角、切关、通关解锁、重玩及升级流程需实测 |
| 菜单立绘 | 双人合图与前后景像素合成一致；已核对当前 BroMaker 菜单入口 | 静态验证；菜单实际显示待实测 |
| 墙体时停 | 既有离线检查与本机原生墙体受控样本确认，时停前后生成的墙体保持原高度，恢复后正常升起 | 未覆盖完整首领战或双端联机 |
| GR666 大手雷 | 既有 `MechGrenadeHole.bigGrenade` 原生预制体样本中，时停前生成及停时玩家近身生成的手雷引信、位置均不变，恢复后正常爆炸；未复现提前爆炸 | 用户报告的提前爆炸原因尚未确认；未验受攻击、链式爆炸或联机场景 |
| 首次介绍兼容 | 离线回归覆盖旧转型失败、当前变体播放、标记消费、普通重生与其他角色；本机离线临时首次使用标记经正常出生流程触发一次 Jotabro 介绍，普通重生未重复，角色存活且出生标记清理完成 | 未验全新存档解锁或联机；模拟跳过额外加入的 P2 已移除，不计为单人输入验收 |
| 搬运核心 | 本机 20 种真实 prefab，经游戏输入层逐项完成存活抱起、随行、主动放下及时间恢复 | 受控平台；未替代完整自然关卡或双端同步 |
| 搬运动作与筛选 | 两种按键顺序、跑步、冲刺、低顶蹲行、正面爬梯、自然结束释放；尸体及真实重型近邻未遮挡合法目标 | 动作和特殊状态使用代表样本，未覆盖所有组合；被穿刺筛选为离线检查 |
| 特殊敌人 | 盾兵和武器层、狗类托举；喷气兵原生起飞后冻结及释放恢复；两种自爆兵放下后死亡计时冻结、恢复爆炸；亡灵放下后死亡复活；Skinned Mook 原生附着预置后输入抱起及释放；术士已有召唤 portal 时搬运并恢复召唤 | Treasure Mook 使用真实 prefab 克隆并注册本机 ID；附着及飞行位置有脚本预置，不代表其自然关卡或联机流程完整验收 |
| 其他机制 | 既有静态及定向实机样本覆盖部分动画配对、立绘、导弹追击与爆炸伤害回传 | 不代表完整关卡、Boss 或所有角色状态验收 |

完整关卡、Boss、双端联机、晚加入、异常网络及离车再召唤仍需实测。救援重复播放立绘的反馈尚未确认原因。
