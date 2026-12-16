# 受控回归脚本

> [English](README.en.md)

`cr666-shot-window-live.cs` 在地图生成的真实 GR666 上检查当前玩家、换侧、遮挡和失效目标的原生发射入口，默认恢复位置、观察、脚下缓存与生成物。可选 `mode=scan` 只读检查地形，`mode=setup` 明确保留受控战斗位置供后续观察。`cr666-live-combat.cs` 在正常 Update 中统计实际火箭、玩家伤害、强制躲避与超级跳输入，`damage=true` 会经原生伤害入口注入四次轻伤以触发强制逃生。两者需离线、存活玩家和地图原生 GR666；场景入口、受控位置及未验证边界见验证说明，结束须卸载探针。

本目录公开可复用的定向脚本，需通过Unity Inspector的C#脚本执行入口加载。它们依赖正在运行的游戏、已加载的EnemyAIEnhancement与Harmony，以及执行环境提供的ScriptContext；不是可直接由dotnet test运行的单元测试。

`cr666-offline-regression.ps1` 是无需启动游戏的例外：它提取生产决策和部分原生输入，以物理替身检查连续掉血但威胁或观察暂缺、强制横移和超级跳期间保持开火、Fire/Wait 停滞、爆炸自伤预测移除后仍保留地形支撑检查、强制原生超级跳、未达到受伤阈值时的凸顶接近规划、先移到仍受威胁的空隙再跳、不同宽度与左右镜像、坐标偏移、最终输入和实际模拟位移，以及路线/危险变化、受阻、提前停止、未起飞、异常落地和无出口后限频重试。检查固定搜索预算，以及无安全超级跳时有效横移后恢复搜索。旧窄坑、凸顶和三个角色接口样本继续保留，Aquabro 技能效果几何使用替身；替身模拟不能代替 Unity 冻结碰撞、动态实机或用户整场验收。

settings-tuning-regression的mode=defaults检查 GR666 与恐怖直升机默认配置、其它敌人默认值隔离、已有 XML 配置及开关保留、恢复默认、GR666 追击标签及上下限不变。不创建场景对象，不保存用户配置。boss-health-display-regression的mode=localization检查机体与总血量的中英文文字，以及血量不变时往返切换语言的缓存刷新，仅使用托管血量字段。

kopter-regression的mode=stuck执行10项检查，覆盖机身嵌入墙角或其它地形碰撞体时的细步规划、原生移动及恢复攻击、受阻目标停止残余惯性，并确认路径不会加深原有重叠或进入新墙体。mode=stuck-natural在正常Update中引入受控地形重叠，10秒后检查位移脱困、原生实际发弹及机体与AI启用状态，mode=status读取结果。先使用mode=fixture建立空地图，加入玩家后等待其离开运输直升机并恢复角色组件启用；这两个模式会拒绝仍在运输或组件未启用的玩家，避免运输逻辑移动已禁用Update的角色。完成后恢复玩家与临时对象并卸载脚本。

直升机mode=tactics检查避让预热、原生子弹、有效投弹、机顶吸附、追击恢复及近距回撤开关。mode=evasion-natural在15秒正常Update中加入受控来袭弹体，以原生Projectile.Fire计数实际发射；mode=rider-natural检查正常Update中实际支撑面上的角色被吸向顶部桨叶并绞杀。设置、玩家和临时探针结束恢复；样本不代表双端联机或所有自定义角色验收。

mode=warmup检查0、0.25、0.8、2秒预热的原生实际首发、规划预测、后续子弹间隔、预热中改为0及关闭增强。mode=rotor的12项检查覆盖原生桨叶trigger、实际支撑面、边缘外不触发、上下吸附方向、无敌保护、原生Crush致死及同一角色窗口过期后重新吸附。mode=rider-natural临时以原生Mook代理玩家角色槽，保留IsHero=false；要求正常Update先观察到吸附，再由原生伤害入口确认直升机造成致命Crush，避免尸体后续受击覆盖死因。mode=rider-hero保留真实角色及英雄移动逻辑，从同一角色的过期窗口开始，检查正常Update重新吸附至桨叶接触，并以无敌保护真实角色；实际绞杀效果留给用户验收。结束恢复角色及无敌状态，代理已销毁时仍须完成清理。

mode=remote-rocket执行13项Bro Dredd遥控火箭检查：原生Fire未注册Map.projectiles、实际玩家遥控弹体识别、未发现远方操作者时的Idle避让、离屏休眠复现与唤醒、风险降低、提前重规划，以及友军、无伤害、禁用弹体和关闭避让的排除。使用真实预制体和受控调用，结束恢复原遥控弹体引用、角色及设置；实际移动另以正常Update样本确认，不能以Evading标志代替移动或实战躲过验收。

mode=robocop执行12项原生Brobocop追踪弹检查：无Burt标记的弹体注册、转向前的锁定提前识别、8像素命中范围、朝锁定目标的路径预测、实际规划风险降低与提前重规划，以及未锁定、过远、友军、零伤害和关闭避让的排除。正常Update对照另外检查机体移动和失血，不能以检测或Evading标志证明躲过完整追踪过程。

settings-ui-regression默认检查中英文、970/810两种宽度的28个真实UMM视图，覆盖按钮、开关、标题和输入文字为白色，说明及范围标签为橙色；另查18像素段落间距、说明使用完整卡片宽度、移除重复敌人名、紧凑范围标签与每个滑块对应的数值输入框。测试还核对关闭直升机追击开关后其专属数值控件禁用、后续攻击控件状态不受影响，以及外层禁用期间GUI状态得到保留。另以真实GUILayout输入返回值和输入缓存执行13项检查，覆盖精细小数保留、百分比换算、清空、小数点编辑、上下限，以及非法字符和粘贴拒绝；不仅检查非法值没有保存，也检查非法文本没有留在输入框中，不写用户配置。mode=kopter只检查中英文直升机卡片并执行相同输入检查；全程读取控件和布局数据，不依赖截图。

| 脚本 | 范围 |
| --- | --- |
| [health-regression.cs](health-regression.cs) | 血量默认值、独立保存、XML兼容、真实预制体初始化、重复乘算拒绝、伤后不回血和玩家排除 |
| [skill-geometry-regression.cs](skill-geometry-regression.cs) | 默认检查公共伤害查询、危险装置、阵营、持续区域、冲刺、WhipUnits 和 Predabro 危险生命周期。`mode=custom` 使用空闲的近战角色检查接口绑定、范围和清理，未接入的角色检查通用辅助器发现。`mode=natural` 检查原生 Indiana 与 Predabro 的正常 Update 避让，`mode=status` 读取结果。使用离线空地图和存活玩家，不代表自由战斗验收 |
| [player-skill-threat-regression.cs](player-skill-threat-regression.cs) | mode=status读取当前技能；mode=audit仅列原生手雷字段类型（须对照实际UseSpecial，不能把预制体默认字段当作角色实际技能）；mode=skills在离线Aquabro现场检查四技能持续威胁、飞机避让与地面撤离 |
| [kopter-regression.cs](kopter-regression.cs) | 默认40条直升机定向检查；先mode=fixture建立内存空地图并加入玩家。mode=chase执行8项近身穿越、转身与移动目标跟随检查；mode=corner/platform各6项墙角/平台检查；mode=stuck/stuck-natural检查嵌入地形后的细步规划、脱离路径和正常Update移动；mode=cooldown执行23项冷却和站位距离检查，XML冷却上限为30秒。mode=natural/platform-natural分别运行24秒正常Update绕障样本，mode=chase-natural运行18秒正常Update移动追赶样本，mode=status读取结果。受控步进的移动目标速度由脚本提供，正常Update样本使用实际感知。结束卸载并返回普通关卡；不写用户设置或地图文件，不代表自由战斗和双端联机验收 |
| [aggression-opportunity-regression.cs](aggression-opportunity-regression.cs) | 远程与喷气兵立即攻击、近战可见预判和原生扑击输入、两类原生俯冲、五类武装载具及三类自爆，另检查反应/攻击/预判/追击/引爆分别关闭；mode=fixture创建内存地狱平台，需先关闭TestMod自动清场并用fire加入玩家；section支持ranged/melee/air/vehicles/explosives及queues分组。queues调用六个真实攻击计划入口，检查条件转向、FacePoint/Fire/Wait完整顺序、具体时长和冷却槽对末尾Wait的对象引用；临时原生计时字段只改测试克隆，finally清理并恢复设置/玩家，不写用户配置。默认all包含queues，各组以实际PASS输出计数，受控调用不代表自然联机战斗 |
| [reaction-detonation-regression.cs](reaction-detonation-regression.cs) | 32条断言：步兵发现即战斗、开火前无等待、原生冷却、两种自爆兵范围内外与背后停步、开关/拥有权/剧情/失效目标/遮挡，以及原生Update实际爆炸；末尾爆炸会破坏测试区域，完成后重开关卡 |
| [feature-switch-regression.cs](feature-switch-regression.cs) | 62个实际原生预制体身份、逐项独立关闭、全部关闭回退门槛、旧XML迁移、重复加载、内存XML保存及中英文功能说明；临时克隆检查可变名称、精确AI配对、空引用和Unity已销毁对象，finally清理，不写用户设置文件。mode=descriptions仅检查目录与中英文说明 |
| [settings-tuning-regression.cs](settings-tuning-regression.cs) | 检查全部适用滑块的默认值、上下限、跨敌人隔离、分类批量调整与旧设置/XML兼容；覆盖步兵速度倍率、每敌人响应时间、恐怖直升机距离及近距回撤配置。另检查反应等待与攻击预判上限；mode=movement执行115项定向检查，覆盖六个原生移动目标的单份补丁、方法体内倍率、返回恢复、关闭/1倍/拥有权门槛，以及Climber真实嵌套调用逐层恢复。使用离线已加载地图及临时原生预制体，finally恢复设置、补丁并删除对象，不写用户设置文件 |
| [settings-ui-regression.cs](settings-ui-regression.cs) | 观察真实UMM面板的中英文、置顶批量调整、六类批量页与单敌人页、语言页及两种窗口宽度；检查数值滑块、逐项恢复按钮、分类按钮、175像素左栏和长名称换行。启动后以mode=status读取结果，不用execute_code查询动态脚本类型；20秒未完成即失败并恢复，结束后卸载脚本 |
| [boss-health-display-regression.cs](boss-health-display-regression.cs) | 默认59项检查覆盖出生、伤害/回血显示计时、多 Boss 清理、触发独立开关、自动/常显/隐藏模式、即时调整延迟、数量上限及空位补入、三条并排布局与位置限位；另核对当前Boss预览与实际全部矩形一致、负垂直偏移停止、四方向阴影边界及20行超高整组缩放。使用独立设置，结束恢复。mode=style 的28项检查覆盖显示规则与外观的 XML 保存、旧配置默认值、四条2×2与末行铺满布局及 CSS 色码，不写用户配置。settings-ui 的 mode=hud 检查16种真实 UMM 视图，覆盖中英文、970/810宽度和四个子页，包含负数输入及缩放后主预览、屏幕示意图的实际屏幕坐标边界 |
| [boss-color-input-regression.cs](boss-color-input-regression.cs) | 在离线主菜单用独立设置观察真实鼠标事件，配合鼠标按住移动后调用 square-start/check、hue-start/check 核对两种色板连续改色；mode=status 显示区域、按住状态和鼠标捕获，松手后应为 held=False、hot=0。结束卸载恢复设置，不写用户配置。settings-ui 的 mode=hud 同时检查 CSS 字母保留、中文粘贴过滤与未完成色码编辑 |
| [scope-authority-regression.cs](scope-authority-regression.cs) | 真实支持碰撞与障碍、近身/指挥边界、拥有端和控制条件；mode=routes检查蛇/抱脸虫/两种异形的地面支撑、边界、起终点及中途障碍和身体高度差异；同模式传families=shared改查Dog/HellDog、Brute/Melter、抱脸虫/两种异形、两种Undead的共享路线。需7格平坦净空（大身体还需对应高度净空），结束恢复临时支撑并清理对象 |
| [transport-regression.cs](transport-regression.cs) | 初始化后的真实载具预制体、武器拥有权转换与运输阶段；mode=truckthink以真实MookTruck/DumpTruck和受控地面检查部署、追击、原生回退及翻斗车单次行驶，并断言每次TruckThink只评估一次Deployable及对应净空查询；mode=observations检查加农炮坦克与运兵卡车的可见/记忆、目标切换、速度采样窗口及镜像消费；mode=lifecycle检查载具观察生命周期。使用临时独立设置并恢复玩家和对象，不写用户设置 |
| [boss-fallback-regression.cs](boss-fallback-regression.cs) | 默认29项实际注入的原生查询签名、CR666专属动作、关闭/失去增强资格后的回退与Boss动作分支；mode=consumers执行31项瞄准/提交点、原生回退惰性、Satan火焰和坦克/火箭/投弹器真实消费入口检查。玩家槽和观察点为受控夹具，临时设置、补丁及生成物结束恢复；不代表自然战斗或双端联机验收 |
| [target-lifecycle-regression.cs](target-lifecycle-regression.cs) | 原有63条断言覆盖尸体选敌、复活空角色、NPC交还、声音警报与情报；mode=memory定向检查六个真实原生消费入口的可见记录、遮挡后记忆、严格到期边界、关闭/死亡/缺失目标及NaN，并区分地面计划与飞行队列的清理责任；mode=sensing的78项检查覆盖四类真实Tick的无目标不建记忆、查询顺序/次数、节流/force、NPC竖向范围与等距比较、到期/NaN/销毁引用，以及真实手雷撤离前不提交目标。mode=cooldowns的30项检查覆盖多Wait、Fire前Wait、失效缓存、hold-fire、独立家族槽、Forget/地图清理、Reset与真实Land，保留Facehugger/Undead/Suicide/Brute差异；两模式使用临时独立设置并在finally恢复 |
| [target-lifecycle-online.cs](target-lifecycle-online.cs) | 双端受控摆位后运行原生AI，读取发现、警觉、喊叫与气泡调用计数；卸载恢复自动清场设置并清理自建网络对象 |

在离线关卡、存活玩家和满足脚本几何要求的场景运行。脚本会临时生成受控对象、修改玩家或拥有权状态、安装测试补丁，并在finally中恢复；执行后卸载脚本，核对现场已恢复，再退出游戏。不要把这些受控调用写成自然联机战斗验收。

transport-regression的mode=lifecycle检查11种真实载具共用的观察生命周期，覆盖速度采样窗口、固定运输偏好与可调目标优先、NPC优先和无AI钻机、严格记忆到期及NaN、死亡/缺失玩家、镜像与拥有权失配、销毁、缓存地图转换和Reset；保留原有两类RPC的NPC标识范围及独立状态计数。使用临时设置和玩家槽，结束恢复，不写用户配置；缓存转换为受控调用，不代表自然换图或双端网络传输验收。

kopter-regression的mode=corner执行6项墙角检查，复现整体包围盒误判、确认逐个机身碰撞体可通行及原生移动继续追击，并检查真实墙体仍阻挡机身和移动航段。使用mode=fixture的空地图及存活玩家运行。mode=join在重启后的空地图通过原生入口加入本地玩家。mode=attack执行15项连续预判、预热接近重叠、换向/跳跃、失准仍实际生成子弹及越侧保留连射检查；mode=attack-natural执行15秒正常Update受控轨迹，记录发现、预热和首发时刻、弹道交叉及高度接近计数。计数不是自由战斗命中率，也不是跨角色伤害对照。

mode=burst-natural运行三轮正常Update连射：目标偏高、下落并越侧、开火后暂时遮挡。以Projectile.Fire探针记录真实发弹数、间隔、首发、收枪后冷却及机体位移，每轮须等于该实例chainGunFireLimit；临时预热0.15秒、冷却0.35秒，最多20秒，完成恢复原设置。mode=narrow执行5项8像素可行而16像素受阻的升降、原生实际移动及已毁燃烧箱子不阻滞追击检查。

skill-geometry的mode=natural在临时关闭攻击、追击和发现增强后，用真实UseWhip查询及原生Predabro.Death登记源，检查正常Update中的位移与危险过期。Predabro克隆未登记网络对象，观察到原生倒计时警报后受控调用SelfDestructRPC完成最终爆炸；不能把这一段写成真实玩家完整网络引爆验收。玩家槽清空/重生、133像素伤害圆及普通尸体排除由默认受控检查覆盖。mode=cleanup或卸载恢复设置、玩家和对象。

mode=platform执行6项平台检查，按原生RunStanding刷新地面，验证平台边缘绕出后下降且不穿平台。mode=platform-natural进行约24秒正常Update的同类样本，mode=status读取结果；完成自动清理，结束卸载。受控Tick也已加入RunStanding，以覆盖原生地面高度随移动变化。

mode=loop-natural仅用于普通关卡campaignIndex=1、levelIndex=3的已知平台循环布局，运行20秒正常Update，要求绕出并进入攻击；玩家与直升机是受控摆位，不是重启前同一实例或自由战斗。首个仅接近未攻击的样本判为失败，炮口视线修复后的样本通过。结束自动清理并卸载脚本。

feature-switch仅需加载离线地图，不要求存活玩家。settings-ui可在主菜单运行，不生成战斗对象；绘制时临时使用独立设置，期间不要操作面板，完成或卸载会恢复设置、页面、滚动位置和窗口尺寸。

生命周期回归在0.19.5双端各运行一次，旧脚本的验证范围以原记录为准。近期精简的等价检查和双端验证范围见 [验证说明](../docs/VALIDATION.md)。其它观察脚本、逐批探针、基线DLL和地图副本仅本地保留，不作为本目录的公开依赖。本地脚本及优化材料已归入 `materials/code-optimization/`，旧路径与现路径见[文档索引](../docs/README.md#本地材料与路径映射)。
