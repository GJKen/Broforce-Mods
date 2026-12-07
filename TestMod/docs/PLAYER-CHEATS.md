# 玩家作弊与复活

入口：Test Mod →“作弊”。先选择 `P1～P4`，再为对应槽位设置无敌、无限技能或自动原地复活，也可在玩家尚未加入前设置。

## 各项功能

| 功能 | 行为与限制 |
| --- | --- |
| 无敌 | 免疫常规伤害和粉碎，不消耗复活次数；坠出地图和脚本强制死亡仍可能发生。 |
| 无限技能 | 按当前角色的初始技能次数补充，至少一次；保留拾取的特殊弹药，不跳过技能动画或冷却。 |
| 自动原地复活 | 可独立于无敌开启。死亡不消耗复活次数，在下一次游戏更新中于死亡位置重新生成角色。 |
| 立即原地复活 | 不要求开启自动复活；仅在玩家已死亡、没有等待原生重生且关卡未结束时可用。 |

死亡位置按本关首次死亡记录保留，不随尸体移动而变化，尸体已销毁时仍可复活。复活经过原版及已安装角色 Mod 的生成流程；危险位置可能导致再次死亡，已结算的关卡不能用此按钮恢复。

## 设置与联机

作弊默认全部关闭，仅在本次运行中生效，不写入配置文件。关闭作弊恢复原版消耗规则，已经补充的次数保留。

联机各端均需安装并启用 TestMod。任意一端可以修改任意玩家的开关，请求交给房主同步；技能、生命次数及角色生成由玩家所属端处理。换人、重生和切关后继续作用于同一槽位。离开联机、房主变更或正常停用任意一端 Mod 时清除作弊开关。

## API

玩家编号为 `0～3`，对应 `P1～P4`。通用前提见[运行时 API](DEVELOPMENT.md#运行时-api)。

```csharp
TestMod.Plugin.SetPlayerInvincible(1, true)      // P2 无敌
TestMod.Plugin.SetPlayerInfiniteSpecial(1, true)
TestMod.Plugin.SetPlayerAutoRevive(1, true)
TestMod.Plugin.CanRevivePlayer(1)
TestMod.Plugin.RevivePlayer(1)                  // 返回请求是否接受
TestMod.Plugin.IsPlayerInvincibleEnabled(1)
TestMod.Plugin.IsPlayerInfiniteSpecialEnabled(1)
TestMod.Plugin.IsPlayerAutoReviveEnabled(1)
```

各设置方法传入 `false` 即可关闭。旧的 `SetPlayerInfiniteLives` 和 `IsPlayerInfiniteLivesEnabled` 保留为无敌的兼容入口。
