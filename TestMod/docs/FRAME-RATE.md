# 帧率显示、限制与 VSync

入口：Test Mod →“帧率设置”。FPS 显示和帧率控制分别开关。

## FPS 显示

默认在画面顶部正中显示 FPS，每半秒按真实时间刷新，不受慢放和暂停影响。可关闭显示，或绑定显示／隐藏快捷键；快捷键默认未绑定。

该快捷键不能与暂停、下一帧重复，新绑定会清除同键的其它操作。隐藏数字不影响已经启用的帧率限制。

## 帧率限制

控制默认关闭，预设目标为 `60 FPS`。选择 `30`、`60`、`120`、`144`、`240 FPS`、自定义 `1～1000 FPS` 或“不限制”时，会立即启用控制。“不限制”使用 Unity 的无上限目标，实际帧率仍受硬件及显示设置影响。

启用控制时默认关闭 VSync；取消“关闭 VSync”则沿用接管前的 VSync 设置。VSync 可减少画面撕裂，但可能增加输入延迟并覆盖自定义上限。

设置会保存。关闭控制、停用或卸载 TestMod 时恢复接管前的帧率目标和 VSync。帧率限制已内置于 TestMod，无需另外安装独立插件。

## API

通用前提见[运行时 API](DEVELOPMENT.md#运行时-api)。

```csharp
TestMod.Plugin.SetFrameRateVisible(false)       // 只隐藏数字
TestMod.Plugin.IsFrameRateVisible
TestMod.Plugin.SetTargetFrameRate(120)          // 启用控制并设为 120 FPS
TestMod.Plugin.SetTargetFrameRate(-1)           // 不限制
TestMod.Plugin.SetVSyncDisabled(false)          // 沿用接管前的 VSync
TestMod.Plugin.SetFrameRateLimitEnabled(false)  // 关闭控制并恢复原设置
TestMod.Plugin.IsFrameRateLimitEnabled
```
