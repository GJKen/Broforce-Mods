# 敌人清理

在 UMM 的 Test Mod →“敌人清理”页控制自动清敌，也可点击按钮手动清除当前屏幕敌人。

## 自动与手动清理

“启用自动击杀”默认开启，并保存到下次启动。进入关卡后，Mod 自动检测可见敌人，成功击杀后停止本场景的自动清理。需要继续清理时，使用手动按钮或 API。

关闭该开关会同时禁用自动和手动清敌。没有地图时，自动清敌不搜索敌人。

## 清理范围

只处理同时满足以下条件的对象：

- 位于当前屏幕可见范围内。
- 属于当前游戏实例，即 `IsMine`。
- 是存活的敌方 `Mook`，且不是英雄。

清理调用原生 `Mook.Death()`，保留游戏自己的死亡流程和联机同步，不直接销毁 GameObject。

## API

调用前提和 MCP 用法见[开发与构建](DEVELOPMENT.md#运行时-api)。

```csharp
TestMod.Plugin.IsAutoKillEnabled
TestMod.Plugin.SetAutoKillEnabled(true)  // 启用并保存
TestMod.Plugin.SetAutoKillEnabled(false) // 禁用自动和手动清敌
TestMod.Plugin.KillVisibleEnemiesNow()   // 返回本次实际调用 Death 的数量
TestMod.Plugin.LastKillCount            // 最近一次清理的数量，进入新场景时重置
```

返回 `0` 可能表示功能关闭、Mod 未启用、没有符合条件的可见敌人，或地图尚未完成加载。

自动化测试时，可提前开启自动清敌，让清理在游戏帧内执行；进入地图后按需手动补杀，最后读取结果，无需连续查询敌人列表。
