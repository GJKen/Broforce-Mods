# 开发与同步机制

本文描述0.19.4的实现职责。安装、构建和打包命令见 [项目说明](../README.md)，菜单覆盖和验收边界见 [验证说明](VALIDATION.md)，不在这里重复逐批记录。

## 拥有权和适用条件

普通地面增强要求精确支持的单位/AI组合，并且单位与AI均为本端拥有。角色控制、剧情触发、编辑器、死亡、关卡结束及对应原生保护阶段不接管；不能根据继承关系把未支持类型自动归入枪兵。

Boss和武装载具还核对当前会使用的武器组件所有权。组件拥有权失配时清除相应观察并回退原生查询，不假定所有敌人都属于房主。生成子物仍服从具体原生入口；不能将“AI拥有端决策”推广为所有召唤都由同一端生成。

原生网络预制体索引、资源名称和NID分别有不同职责。动态索引为-1不等于一个真实地图对象必定不能联网，也不能把未注册的测试克隆冒充合法来源；具体菜单变体以精确单位/AI和实际入口判断。

## 观察、记忆与动作

常规感知间隔约0.2秒，目标记忆上限6秒，追击边界为出生锚点左右16格。未重新看到目标时只使用原先观察，不追读隐藏英雄的新坐标。适用指挥组及精确Mook/Bazooka可在同拥有端分享直接观察的原位置与时间，转述不延长记忆，也不继续传播。

地面计划使用原生FacePoint、Wait、Move、FollowPath、Fire、UseSpecial等动作。提交队列时标记原生同步，由LateUpdate/Sync发送动作和相关状态。适用兵种复用实际PathAgent及能力集的完整路径，不动态增加组件，不接受partial path。

镜像不独立做增强感知、目标选择或站位规划，仍执行原生AI与收到的动作。没有本地增强计划不等于镜像绝不会产生任何原生攻击输入；实际弹体、命中和伤害应按各入口责任验证。

## 专用同步与CMM分工

| 路径 | EAI负责 | 保留的原生或外部职责 |
| --- | --- | --- |
| 普通地面动作 | 拥有端选择机会并提交原生队列 | 动画、武器、位置及伤害按原生流程执行 |
| Ninja揭示 | 在实际揭示并提交原生队列后发出确认，镜像核对会话、发送者及双方组件拥有权 | 只补揭示标志，不补播首次跳出，不复制位置或武器状态 |
| 蠕虫、载具与Boss | 在原生阶段允许时选择观察点或锁定周期目标，以窄范围RPC供镜像消费 | 原生阶段、武器生成、冷却、伤害与各自生成权限 |
| Jetpack、Lost Soul及Baneling | 各自使用原生飞行、悬停或俯冲入口，检查实际身体净空 | 不新增通用位置/高度协议，不保证原生轨迹逐帧一致 |
| 特殊召唤及最终效果 | EAI改善攻击机会 | 当前Workshop世界中的Warlock配置/门/召唤、Lost Soul接触及酸爆/继承榴弹效果由CMM相应修复负责 |

专用RPC不建立一个通用世界状态协议。联网各端应使用相同版本和一致设置；EAI没有房主统一下发配置或完整版本协商。Ninja等静态RPC及对应状态链不保证与未安装或旧版客户端混装兼容。

## 生命周期与原生阶段

UMM三个开关属于本端配置：RememberTargets、PursueTargets和AvoidGrenades。切换或卸载时清理增强记忆及相应本端计划，地图单位集合更换时清除旧图记忆；不清空镜像收到的队列。

已提交的连射、引信、跳扑、技能和完整冷却保留各自阶段责任，不能用周期感知、Reset或开关插件重新启动它们。忍者隐藏/首次跳出、机甲驾驶/起落、抱脸虫附着/攀爬、亡灵复活、Boss原生阶段等由专属入口处理。停用或失去适用条件时恢复临时调整的喷气悬停参数。

Boss查询按原始方法签名区分返回值、目标选择与ref参数语义；失去增强资格时调用对应原生查询。Mega只在原生榴弹开关与ShootAtBottom窗口共同成立时调整附属榴弹目标，不改主机枪及固定投弹扫射。

## 源码入口

| 文件 | 主要职责 |
| --- | --- |
| [Plugin.cs](../src/Plugin.cs)、[Patches.cs](../src/Patches.cs) | UMM设置/生命周期、Harmony入口与队列观察 |
| [Controller.cs](../src/Controller.cs)、[Aggressive.cs](../src/Aggressive.cs) | 精确分类、记忆、感知、地面追击与开火点 |
| [Specialists.cs](../src/Specialists.cs)、[ChargeAndBurst.cs](../src/ChargeAndBurst.cs) | 远程/盾牌、连射及自爆阶段 |
| [Scout.cs](../src/Scout.cs)、[Ninja.cs](../src/Ninja.cs)、[Jetpack.cs](../src/Jetpack.cs) | 逃跑目的地、揭示与专用空中行为 |
| [Facehugger.cs](../src/Facehugger.cs)、[Xenomorph.cs](../src/Xenomorph.cs)、[Dog.cs](../src/Dog.cs) | 贴附、异形及狗类近身机会 |
| [Undead.cs](../src/Undead.cs)、[Hell.cs](../src/Hell.cs)、[Interception.cs](../src/Interception.cs) | 复活保护、地狱技能及有限拦截 |
| [Command.cs](../src/Command.cs) | 精英/指挥、局部观察共享与协作站位 |
| [Vehicles.cs](../src/Vehicles.cs)、[Transports.cs](../src/Transports.cs) | 武装载具周期目标、运输行车与部署机会 |
| [Worms.cs](../src/Worms.cs)、[Bosses.cs](../src/Bosses.cs) | 蠕虫及Boss观察、原生查询和阶段边界 |

修改后按实际受影响入口做最小回归，复用未变化的有效证据。不要把受控调用、原生方法次数或一个共享类型样本写成完整自然联机覆盖；最新具体限制统一维护在VALIDATION.md。
