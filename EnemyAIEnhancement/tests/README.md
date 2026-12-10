# 受控回归脚本

本目录公开可复用的定向脚本，需通过Unity Inspector的C#脚本执行入口加载。它们依赖正在运行的游戏、已加载的EnemyAIEnhancement与Harmony，以及执行环境提供的ScriptContext；不是可直接由dotnet test运行的单元测试。

kopter-regression的mode=stuck执行7项机身已有墙角重叠检查，包括小步脱离、原生移动及恢复攻击、拒绝深入原障碍与进入新墙体。mode=stuck-natural在正常Update中引入受控墙角重叠，10秒后检查脱离及原生实际发弹，mode=status读取结果；使用mode=fixture的空地图及存活玩家，完成后恢复玩家与临时对象并卸载脚本。

直升机mode=tactics检查避让预热、原生子弹、有效投弹、机顶吸附、追击恢复及近距回撤开关。mode=evasion-natural在15秒正常Update中加入受控来袭弹体，以原生Projectile.Fire计数实际发射；mode=rider-natural检查正常Update中实际支撑面上的角色被吸向顶部桨叶并绞杀。设置、玩家和临时探针结束恢复；样本不代表双端联机或所有自定义角色验收。

mode=warmup检查0、0.25、0.8、2秒预热的原生实际首发、规划预测、后续子弹间隔、预热中改为0及关闭增强。mode=rotor的12项检查覆盖原生桨叶trigger、实际支撑面、边缘外不触发、上下吸附方向、无敌保护、原生Crush致死及同一角色窗口过期后重新吸附。mode=rider-natural临时以原生Mook代理玩家角色槽，保留IsHero=false；要求正常Update先观察到吸附，再由原生伤害入口确认直升机造成致命Crush，避免尸体后续受击覆盖死因。mode=rider-hero保留真实角色及英雄移动逻辑，从同一角色的过期窗口开始，检查正常Update重新吸附至桨叶接触，并以无敌保护真实角色；实际绞杀效果留给用户验收。结束恢复角色及无敌状态，代理已销毁时仍须完成清理。

mode=remote-rocket执行13项Bro Dredd遥控火箭检查：原生Fire未注册Map.projectiles、实际玩家遥控弹体识别、未发现远方操作者时的Idle避让、离屏休眠复现与唤醒、风险降低、提前重规划，以及友军、无伤害、禁用弹体和关闭避让的排除。使用真实预制体和受控调用，结束恢复原遥控弹体引用、角色及设置；实际移动另以正常Update样本确认，不能以Evading标志代替移动或实战躲过验收。

mode=robocop执行12项原生Brobocop追踪弹检查：无Burt标记的弹体注册、转向前的锁定提前识别、8像素命中范围、朝锁定目标的路径预测、实际规划风险降低与提前重规划，以及未锁定、过远、友军、零伤害和关闭避让的排除。正常Update对照另外检查机体移动和失血，不能以检测或Evading标志证明躲过完整追踪过程。

settings-ui-regression默认检查中英文、970/810两种宽度的28个真实UMM视图，覆盖按钮、开关、说明和输入文字为白色、18像素段落间距、说明使用完整卡片宽度、移除重复敌人名、紧凑范围标签与每个滑块对应的数值输入框。另以真实GUILayout输入返回值和输入缓存执行13项检查，覆盖精细小数保留、百分比换算、清空、小数点编辑、上下限，以及非法字符和粘贴拒绝；不仅检查非法值没有保存，也检查非法文本没有留在输入框中，不写用户配置。mode=kopter只检查中英文直升机卡片并执行相同输入检查；全程读取控件和布局数据，不依赖截图。

| 脚本 | 范围 |
| --- | --- |
| [health-regression.cs](health-regression.cs) | 血量默认值、独立保存、XML兼容、真实预制体初始化、重复乘算拒绝、伤后不回血和玩家排除 |
| [skill-geometry-regression.cs](skill-geometry-regression.cs) | 默认36项公共伤害查询、危险装置、阵营、传播区域、反弹区和冲刺检查；mode=custom在Jotabro/MichaelBro现场检查自动发现及真实拳击/刀击查询。使用内存空地图和存活玩家；不改角色DLL，不代表技能自由战斗躲避验收 |
| [player-skill-threat-regression.cs](player-skill-threat-regression.cs) | mode=status读取当前技能；mode=audit仅列原生手雷字段类型（须对照实际UseSpecial，不能把预制体默认字段当作角色实际技能）；mode=skills在离线Aquabro现场检查四技能持续威胁、飞机避让与地面撤离 |
| [kopter-regression.cs](kopter-regression.cs) | 默认40条直升机定向检查；先mode=fixture建立内存空地图并加入玩家。mode=chase执行8项近身穿越、转身与移动目标跟随检查；mode=corner/platform各6项墙角/平台检查；mode=cooldown执行20项冷却和站位距离检查。mode=natural/platform-natural分别运行24秒正常Update绕障样本，mode=chase-natural运行18秒正常Update移动追赶样本，mode=status读取结果。受控步进的移动目标速度由脚本提供，正常Update样本使用实际感知。结束卸载并返回普通关卡；不写用户设置或地图文件，不代表自由战斗和双端联机验收 |
| [aggression-opportunity-regression.cs](aggression-opportunity-regression.cs) | 五组断言：远程与喷气兵立即攻击、近战可见预判和原生扑击输入、两类原生俯冲、五类武装载具及三类自爆，另检查反应/攻击/预判/追击/引爆分别关闭；mode=fixture创建内存地狱平台，需先关闭TestMod自动清场并用fire加入玩家；section支持ranged/melee/air/vehicles/explosives分组，各组以实际PASS输出计数 |
| [reaction-detonation-regression.cs](reaction-detonation-regression.cs) | 32条断言：步兵发现即战斗、开火前无等待、原生冷却、两种自爆兵范围内外与背后停步、开关/拥有权/剧情/失效目标/遮挡，以及原生Update实际爆炸；末尾爆炸会破坏测试区域，完成后重开关卡 |
| [feature-switch-regression.cs](feature-switch-regression.cs) | 1406条断言：59个实际原生预制体身份、逐项独立关闭、全部关闭回退门槛、旧XML迁移、重复加载、内存XML保存及中英文功能说明；不生成对象或写用户设置文件 |
| [settings-tuning-regression.cs](settings-tuning-regression.cs) | 检查全部适用滑块的默认值、上下限、跨敌人隔离、分类批量调整与旧设置/XML兼容；覆盖步兵速度倍率、每敌人响应时间、恐怖直升机距离及近距回撤配置。另检查反应等待与攻击预判上限，finally恢复设置并删除对象，不写用户设置文件 |
| [settings-ui-regression.cs](settings-ui-regression.cs) | 观察真实UMM面板的中英文、置顶批量调整、六类批量页与单敌人页、语言页及两种窗口宽度；检查数值滑块、逐项恢复按钮、分类按钮、175像素左栏和长名称换行。启动后以mode=status读取结果，不用execute_code查询动态脚本类型；20秒未完成即失败并恢复，结束后卸载脚本 |
| [scope-authority-regression.cs](scope-authority-regression.cs) | 真实支持碰撞与障碍、近身/指挥边界、拥有端和控制条件 |
| [transport-regression.cs](transport-regression.cs) | 初始化后的真实载具预制体、武器拥有权转换与运输阶段 |
| [boss-fallback-regression.cs](boss-fallback-regression.cs) | 实际注入的原生查询签名、关闭/失去增强资格后的回退与Boss动作分支 |
| [target-lifecycle-regression.cs](target-lifecycle-regression.cs) | 63条断言：尸体与存活玩家选敌、原生发现入口、复活空角色的四组观察、真实村民目标交还、声音警报与记忆过期及友军情报 |
| [target-lifecycle-online.cs](target-lifecycle-online.cs) | 双端受控摆位后运行原生AI，读取发现、警觉、喊叫与气泡调用计数；卸载恢复自动清场设置并清理自建网络对象 |

在离线关卡、存活玩家和满足脚本几何要求的场景运行。脚本会临时生成受控对象、修改玩家或拥有权状态、安装测试补丁，并在finally中恢复；执行后卸载脚本，核对现场已恢复，再退出游戏。不要把这些受控调用写成自然联机战斗验收。

kopter-regression的mode=corner执行6项墙角检查，复现整体包围盒误判、确认逐个机身碰撞体可通行及原生移动继续追击，并检查真实墙体仍阻挡机身和移动航段。使用mode=fixture的空地图及存活玩家运行。mode=join在重启后的空地图通过原生入口加入本地玩家。mode=attack执行14项连续预判、预热接近重叠、换向/跳跃、失准弹槽及越侧收枪检查；mode=attack-natural执行15秒正常Update受控轨迹，记录发现、预热和首发时刻、弹道交叉及高度接近计数。计数不是自由战斗命中率，也不是跨角色伤害对照。

mode=platform执行6项平台检查，按原生RunStanding刷新地面，验证平台边缘绕出后下降且不穿平台。mode=platform-natural进行约24秒正常Update的同类样本，mode=status读取结果；完成自动清理，结束卸载。受控Tick也已加入RunStanding，以覆盖原生地面高度随移动变化。

mode=loop-natural仅用于普通关卡campaignIndex=1、levelIndex=3的已知平台循环布局，运行20秒正常Update，要求绕出并进入攻击；玩家与直升机是受控摆位，不是重启前同一实例或自由战斗。首个仅接近未攻击的样本判为失败，炮口视线修复后的样本通过。结束自动清理并卸载脚本。

feature-switch仅需加载离线地图，不要求存活玩家。settings-ui可在主菜单运行，不生成战斗对象；绘制时临时使用独立设置，期间不要操作面板，完成或卸载会恢复设置、页面、滚动位置和窗口尺寸。

生命周期回归在0.19.5双端各运行一次，旧脚本的验证范围以原记录为准。近期精简的等价检查和双端验证范围见 [验证说明](../docs/VALIDATION.md)。其它观察脚本、逐批探针、基线DLL和地图副本仅本地保留，不作为本目录的公开依赖。
