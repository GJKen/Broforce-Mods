# Jotaro 机制与开发指南

[角色玩法](../README.md) · [安装说明](../Release/README.md) · [正式素材](../aseprite-source/Readme.md)

## 目录与依赖

| 位置 | 用途 |
| --- | --- |
| `src/Character/` | 尼奥模板、角色输入、语音、搬运和击退 |
| `src/Combat/` | 本体与替身的受击代理、遮挡、去重及伤害提交 |
| `src/Animation/` | 图集合成、身体与手臂配对、绳索、搬运及立绘 |
| `src/Stand/` | 连打、追敌、显隐、语音、受伤回传及双头像 |
| `src/TimeStop/` | 行动许可、世界冻结、材质时钟、伤害帧及过关触发 |
| `src/TimeStop/Visuals/` | 白圈、原生扭曲、调色、保色和回收 |
| `aseprite-source/` | 构建所需的正式分层源稿 |
| `_Mod/` | 完整运行资源，共28个文件 |
| `Release/` | 当前安装包与安装说明 |
| `tools/` | 构建、素材导出、版本生成及着色器生成 |

需要.NET Framework 3.5编译器、Aseprite、BroMakerLib 2.6.2、RocketLib 2.4.4、Harmony及Unity Mod Manager。游戏程序集与框架DLL由本机安装提供，不随角色发布。

## 构建与部署

复制 `LocalBroforcePath.props.example` 为 `LocalBroforcePath.props`，填写游戏Managed、UMM Core、BroMakerLib和RocketLib路径。本机配置不提交。在项目目录执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build.ps1
```

流程为导出正式源稿、按 `Jotaro.csproj` 的文件清单编译，再打包为 `Release/Jotaro.zip`。脚本使用游戏自带的Unity模块，不重绘源稿，也不启动或部署游戏。DLL开启优化、关闭调试信息，文件对齐为512字节。

单独导出素材时可以指定Aseprite路径：

```powershell
.\tools\Export-Art.ps1 -AsepritePath '你的Aseprite.exe路径'
```

`_Mod/gz.jotaro.mod.json` 是版本来源。`tools/Update-AssemblyInfo.ps1` 生成本地 `bin/AssemblyInfo.g.cs`，普通构建与工程编译前均调用。1.0.1的程序集和文件版本为 `1.0.1.0`，产品版本为 `1.0.1`；生成文件不提交。

部署前终止Broforce并确认退出，直接复制整个 `_Mod/` 到当前游戏配置的 `UMM/BroMaker_Storage/GJKen-Jotaro/`。DLL、JSON、图像、映射、声音及着色器必须配套更新，见[安装清单](../Release/README.md#安装包内容)。只改文档不重建DLL或启动游戏；修改安装说明时同步ZIP中的README。

## 普通攻击、绳索与搬运

`Jotaro.FireWeapon()` 对敌人造成5点基础拳击伤害，普通地形使用独立的9点命中，避免Boss或载具额外吃到地形伤害。小刀对敌人使用4点 `Knifed` 伤害，对附近物件使用3点；地形近战走 `TryMeleeTerrain()`。本体攻击保留墙体遮挡、原生护甲和无敌规则。

绳索攻击直接使用角色拳击，绕过尼奥的脱绳与空中冲刺。`ZiplineAttackState` 播放专用6帧，每帧0.033秒，总长0.198秒；重复起手不重置时钟。脱绳、近战、特殊技能、搬运或失能时结束。身体槽119～124保留抓绳手，空闲手使用私有手臂槽54；出拳读取48～53槽。

`MookPickupInput` 在小刀与秀肌肉组合成立、角色具有时停行动许可且目标符合原生丢兵条件时抱起敌人。两键不限顺序；在 `CheckInput` 完成两键采样后直接选取并抱起，避免先按秀肌肉的原生手势锁阻止近战。该组合无需等待原版长按丢兵；抱起当帧不将同一次小刀按下作为放下。`MookPickupState` 按 `mook-pickup.txt` 的源稿帧长比例，将前6帧压缩到0.15秒，第7帧保持；敌人继续受世界时停冻结。

组合键成立后，`MookPickupTargets` 在原版横向30、纵向12的查找区域内先筛选存活、激活、敌方且 `CanBeThrown()` 成立的Mook，再按原版距离规则选最近对象；尸体、重型或被穿刺目标不会挡住合法对象。原版背上的Skinned Mook仍优先：仅对当前角色持有的背部引用接受其原生阵营号5，抱起时调用其 `StopAllHangingStuff` 清理附着并恢复敌方阵营，放下后交回独立敌人行为。只按小刀及非时停状态继续走原版选取。接收搬运RPC时也核对目标资格。

覆盖的Utility Mod菜单项共20项：Mook、Riot Shield Mook、Grenadier Mook、Bazooka Mook、Suicide Mook、Strong Mook、Scientist Mook、Scout Mook、Treasure Mook、Ninja Mook、Jetpack Mook、Jetpack Bazooka Mook、Skinned Mook、Mook General、Alarmist，以及Attack Dog、Hellhound、Undead Mook、Undead Suicide Mook、Warlock。这些预设共用Mook继承链，沿用原版轻型与未被穿刺条件；大型变体不会因名称相近而自动放行。Xenomorph及其脑控变体仍受原版不可投掷规则限制。

1.0.1已部署并在本机以真实prefab、游戏输入层逐项完成20种预设的存活抱起、随行、主动放下和时停恢复。跑步、冲刺、原生低顶通道蹲行和正面爬梯有代表样本；盾兵、火箭兵及狗类托举结构有截图检查。喷气兵补验原生起飞后的冻结及释放恢复飞行；两种自爆兵补验放下后死亡倒计时在时停中保持0.7秒、恢复后爆炸；Undead Mook补验放下后死亡复活。Skinned Mook用原生附着接口预置贴背，补验正常输入抱起后主动放下及自然结束释放；术士已有原生召唤portal时完成搬运并恢复召唤。上述为受控本机样本，未代替完整关卡、双端同步或所有特殊状态组合的验收。

搬运支持跑步、冲刺、蹲行和正面爬梯。再次按小刀、时停结束、失能、敌人死亡，以及贴墙下滑、爬墙、翻身、倒挂或滑索时解除搬运，再交回原生动作选帧。

## 替身追击、伤害与载具

`StandAttackState` 控制长按、追击及连打；`StandVisibilityState` 控制0.1秒渐入、5秒闲置和0.8秒渐隐。长按门槛0.25秒。搜敌范围57.6游戏单位，以本体为中心；目标优先活敌人，其次完整尸体。搜敌、缓存追击和拳头命中忽略门墙，拳头仍须真实接触目标且位于本体范围内。

连打使用替身出拳源稿第3～13帧，每帧0.02秒，第3、6、9、12帧各结算2点基础伤害。角色掉帧时不补发跳过的多次命中。语音有效采样区间决定出拳请求，收手边界提前0.2秒。

`PunchCombat` 遍历原生单位、受击代理及 `Map.damageableProjectiles`，保留阵营、范围、无敌、激活状态、完整尸体及按拳去重。已碎尸的 `destroyed` 对象立即退出搜敌与追击。导弹和锯齿只在时停中自动追击，结束时停立即取消缓存；正常时间拳头直接接触仍可命中。

`StandHitProjectileRPC()` 调用 `Map.DamageProjectile()` 时传入弹体自身 `playerNum`，零延迟执行原版死亡和爆炸。`Rocket.Damage()` 会据此设置爆炸阵营，保留敌方编号才能沿原生范围规则伤害本体或替身。`StandDamageProxy` 将替身受伤转交本体，不创建独立网络生命，并保留本体无敌保护。

死亡及进入载具时停止连打、注销受击代理，使用独立的 `StandDeathFade` 完成退场。`StartPilotingUnit()` 解除搬运并移交替身退场，驾驶员停用后动画仍可完成；`DischargePilotingUnit()` 创建新的隐藏替身。离车重新召唤尚未完成实机验收。

## 时停与联机接口

`TimeStopState` 默认1秒发动、5秒行动、1秒回收。施术者松开特殊键后在行动阶段再次按下，可进入共享回收，不再消耗次数；持续按住同一次施放键不会取消。

`TimeStopWorld` 冻结世界更新、动画、旧粒子及已接入材质时钟，行动许可单独管理。`DisableWhenOffCamera` 仍可唤醒首次可见的Mook，让原生 `Start()` 完成贴地，后续角色和AI更新继续冻结。旧 `ParticleEmitter` 兼容调用仅在对应代码局部关闭CS0618提示。

画面使用尼奥原生扭曲，保留双白圈、黑白变色及行动角色原色。白圈持续扩大到屏幕外，再完成调色收束；需开启游戏屏幕特效。`beforeAwake.releaseEffectSpeed` 控制回收画面速度，有效范围0.25～4，不改变5秒行动时长或音频播放速度。

| 接口 | 作用 |
| --- | --- |
| `PublishStandPose()` → `StandPoseRPC()` | 同步替身显隐、连打请求、进度、偏移与朝向，伤害由拥有端提交 |
| `StandHitProjectileRPC()` | 各端执行原生弹体伤害与爆炸 |
| `StartTimeStopRPC()`、`EndTimeStopRPC()` | 统一时停行动许可和共享回收 |
| `MookPickupInputRPC()`、`BeginMookPickupRPC()`、`EndMookPickupRPC()` | 同步组合键状态、目标及放下 |

这些是实现入口，完整双端流程、晚加入和异常网络尚未完成系统验收。

## 动画、头像与HUD

身体图集 `sprite-patch.png` 为704×352，231个逻辑身体槽共用196个姿态。`sprite-parts.txt` 每行包含原槽、共享姿态槽、完整身体变体及128字节出拳遮罩。手臂图集 `gun-patch.png` 为640×64，按20列紧凑保存40个去重格；`gun-parts.txt` 前4列是运行槽、共享格和敌人位移，可选第5列指定金链遮罩对应的原生手臂底图。共享格编号仍按32列逻辑行距换算。

双头像由独立 `StandPortrait` 组件维护，避免直升机入场延迟角色初始化。替身头像上排为正常与攻击，下排RGB为20%、alpha不变；完全隐藏时变暗。双头像间距24，生命数、玩家名和燃油条放到头像外侧；世界坐标与HUD变换处理不同父对象、缩放和左右镜像，换角色时恢复原位置。

立绘源稿是192×224的单帧前后两层，分别导出 `intro-portrait.png` 与 `intro-stand.png`。`IntroPortrait` 在原生贴图绑定后复制本体材质并创建独立网格，0.35秒后用0.95秒平滑控制后景透明度与向左24源稿像素的位移。本体固定在前，后景排序号保持一致，世界Z固定为本体Z加0.001，避免入场倾斜让后景跑到前方。

渐入将本体顶点alpha乘以进度，保留原版材质混合及退场淡出。跳过、播放结束或清理时仅释放自有对象、材质和网格。`HasHarmonyPatch=true` 使BroMaker加载程序集时安装钩子，未生成承太郎也可菜单回放；只对绑定Jotaro专用贴图的介绍生效。首次解锁生成自动播放，已有解锁记录不重置。

## 着色器资源

普通构建直接使用 `_Mod/shaders/` 中4个资源包。需要重新生成时，安装UnityPy 1.25.4并执行：

```powershell
python .\tools\Build-WorldShaders.py '游戏StreamingAssets目录'
```

生成器将原生着色器时钟绑定改为私有名称，并同步修改元数据和压缩程序中的等长标识，保留指令、属性及渲染状态。

## 验证边界

当前发行文件已完成编译打包、版本属性和完整文件一致性核对。既有静态检查及定向实机样本覆盖部分动画、立绘、导弹和伤害行为，不能视为完整玩法验收。完整关卡、Boss、双端联机、晚加入、异常网络及离车再召唤仍需实测；救援重复播放立绘的反馈尚未确认原因。
