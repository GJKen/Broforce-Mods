# 受控回归脚本

> [English](README.en.md)

本目录脚本通过 Unity Inspector 的 C# 执行入口运行，依赖正在运行的游戏、已加载的 EnemyAIEnhancement 与 Harmony，以及执行环境提供的 ScriptContext。它们是针对具体入口的受控检查，不是可由 dotnet test 启动的单元测试。

## 脚本索引

| 范围 | 脚本 | 主要检查 |
| --- | --- | --- |
| 设置与血量 | [feature-switch-regression.cs](feature-switch-regression.cs)、[health-regression.cs](health-regression.cs)、[settings-tuning-regression.cs](settings-tuning-regression.cs) | 精确单位识别、独立开关、旧配置迁移、血量应用、数值默认值和范围 |
| 设置界面 | [settings-ui-regression.cs](settings-ui-regression.cs) | 中英文页面、批量调整、数值输入与 Boss HUD 布局 |
| Boss HUD | [boss-health-display-regression.cs](boss-health-display-regression.cs)、[boss-color-input-regression.cs](boss-color-input-regression.cs) | 显示计时、数量和位置、布局预览、色板与输入 |
| 恐怖直升机 | [kopter-regression.cs](kopter-regression.cs) | 追击、绕障、嵌入地形细步脱困、攻击、完整连射、预热、冷却、避让、旋翼与窄净空 |
| 技能威胁 | [skill-geometry-regression.cs](skill-geometry-regression.cs)、[player-skill-threat-regression.cs](player-skill-threat-regression.cs) | 真实伤害范围、持续效果、阵营过滤、冲刺、WhipUnits、Predabro 与 Aquabro 技能 |
| 攻击机会 | [aggression-opportunity-regression.cs](aggression-opportunity-regression.cs)、[reaction-detonation-regression.cs](reaction-detonation-regression.cs) | 远程、近战、喷气、载具和自爆单位的攻击入口及独立开关 |
| 目标与路线 | [scope-authority-regression.cs](scope-authority-regression.cs)、[target-lifecycle-regression.cs](target-lifecycle-regression.cs)、[target-lifecycle-online.cs](target-lifecycle-online.cs) | 支持范围、拥有权、路径、目标记忆、NPC交还和受控双端观察 |
| 载具与首领 | [transport-regression.cs](transport-regression.cs)、[boss-fallback-regression.cs](boss-fallback-regression.cs) | 载具观察和部署、首领原生查询回退与目标选择 |

## 运行前后

具体脚本的 mode、场景、对象和断言要求以脚本开头说明为准。部分检查要求空地图、存活玩家、特定单位或重新开关卡；运行前确认当前场景符合要求，并在测试期间不要操作设置界面。

脚本可能临时创建对象、修改玩家或拥有权状态、安装探针，并在特定自爆样本后要求重开关卡。运行结束后卸载脚本，检查设置、玩家、补丁和场景对象已恢复，再离开现场。不要把受控方法调用、单个共享类型样本或弹体计数描述为完整自然战斗或双端联机验收。

当前版本的样本与未验边界见[验证说明](../docs/VALIDATION.md)。
