# 受控回归脚本

本目录公开可复用的定向脚本，需通过Unity Inspector的C#脚本执行入口加载。它们依赖正在运行的游戏、已加载的EnemyAIEnhancement与Harmony，以及执行环境提供的ScriptContext；不是可直接由dotnet test运行的单元测试。

| 脚本 | 范围 |
| --- | --- |
| [scope-authority-regression.cs](scope-authority-regression.cs) | 真实支持碰撞与障碍、近身/指挥边界、拥有端和控制条件 |
| [transport-regression.cs](transport-regression.cs) | 初始化后的真实载具预制体、武器拥有权转换与运输阶段 |
| [boss-fallback-regression.cs](boss-fallback-regression.cs) | 实际注入的原生查询签名、关闭/失去增强资格后的回退与Boss动作分支 |
| [target-lifecycle-regression.cs](target-lifecycle-regression.cs) | 63条断言：尸体与存活玩家选敌、原生发现入口、复活空角色的四组观察、真实村民目标交还、声音警报与记忆过期及友军情报 |
| [target-lifecycle-online.cs](target-lifecycle-online.cs) | 双端受控摆位后运行原生AI，读取发现、警觉、喊叫与气泡调用计数；卸载恢复自动清场设置并清理自建网络对象 |

在离线关卡、存活玩家和满足脚本几何要求的场景运行。脚本会临时生成受控对象、修改玩家或拥有权状态、安装测试补丁，并在finally中恢复；执行后卸载脚本，核对现场已恢复，再退出游戏。不要把这些受控调用写成自然联机战斗验收。

生命周期回归在0.19.5双端各运行一次，旧脚本的验证范围以原记录为准。近期精简的等价检查和双端验证范围见 [验证说明](../docs/VALIDATION.md)。其它观察脚本、逐批探针、基线DLL和地图副本仅本地保留，不作为本目录的公开依赖。
