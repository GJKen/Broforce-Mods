# HUD 调整与头像提示

入口：Test Mod →“HUD调整”。HUD 调整总开关默认关闭，各玩家设置分别保存，只影响本机显示。

## 缩放、位置和排列

选择 `P1～P4` 后，修改只作用于对应槽位；尚未加入的玩家也可提前设置。

| 设置 | 用法 |
| --- | --- |
| 缩放 | `0%～100%`，滑块精度为 `1%`；相邻 `− / +` 按钮每次微调 `1%`，预设为 `50%`。`0%` 隐藏对应 HUD。 |
| 水平／垂直位置 | 范围覆盖正负两个画面，可跨边换位或移出画面。方向按钮每次微调 1 个游戏 HUD 单位；默认偏移为 0，正值向右／向上。 |
| 排列方向 | 可选“原版”“向右展开（P1式）”“向左展开（P2式）”，使用原生文字对齐，文字不镜像。 |
| 重置位置 | 只清零所选玩家的位置偏移，保留缩放和排列方向。 |

启用后立即应用，切关、新玩家加入和游戏重新定位 HUD 后继续生效。关闭功能或停用 Mod 时恢复原大小、位置和排列。The Boondock Bros 等双头像按缩放比例保留原有间距。

功能参考 [Gorzontrok/SmallerHUD](https://github.com/Gorzontrok/Mods-Broforce/tree/main/SmallerHUD)，缩放和恢复逻辑由 TestMod 重新实现。

## 头像闲置闪烁

在“头像提示”中开启“启用头像闲置闪烁”可恢复原版闲置闪烁，默认关闭并保存设置。此开关独立于 HUD 调整总开关，作用于本机所有玩家，保留玩家标记、开火表情、复活和额外生命等其它通知。

```csharp
TestMod.Plugin.SetAvatarIdleFlashEnabled(true)
TestMod.Plugin.SetAvatarIdleFlashEnabled(false)
```

通用调用前提见[运行时 API](DEVELOPMENT.md#运行时-api)。
