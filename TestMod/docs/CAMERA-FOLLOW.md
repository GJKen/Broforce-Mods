# 镜头设置

入口：Test Mod →“镜头设置”。画面震动接管与角色跟随独立，默认均关闭。

## 画面震动

开启“由 Mod 接管画面震动”后，使用 Mod 保存的 0～100% 强度：0% 完全关闭关卡镜头震动，100% 为正常强度。强度默认 100%，拖动滑块立即保存；关闭接管时保留选择，镜头重新使用当前原生设置。停用 TestMod 也恢复原生行为。

接管覆盖 `SortOfFollow` 的全部四个 `Shake` 入口及镜头更新中的原生震动系数读取，0% 同时清除已有震动脉冲。原生暂停菜单会逐步提高低于 100% 的设置，主菜单退出时也会将它恢复到至少 100%；这些原生变化不再改变 Mod 接管时的镜头强度。设置通过 UMM 保存，场景切换、死亡／复活、暂停恢复和重新启动不需要重新设置。

此功能控制本机关卡镜头，包括爆炸、射击及关卡脚本调用的镜头震动；不控制菜单动画或单个 UI 元素抖动，也不单独接管手柄震动。保留原生的距离衰减与各重载的强度计算方式，因此 50% 表示原生震动系数为 0.5，不保证每种事件的最终位移恰好减半。不会修改原生设置或向队友发送震动设置。

## 角色跟随

开启“启用角色跟随”后生效。

## 离线与联机

离线可选择 `P1～P4`，使镜头只把指定角色纳入跟随范围；所有本地玩家仍共用一幅画面。

联机自动选择本机控制的第一名玩家，忽略离线玩家选择。队友不需要安装 TestMod 或开启此功能；本机跟随不应把未开启功能的队友画面拉走。同一端有多名本地玩家时保留该端的多人构图。

目标死亡时恢复原生多人镜头，复活或换人后重新聚焦。关闭功能、停用 Mod、关卡完成或脚本接管镜头时清理临时覆盖；本机遥控技能优先，队友使用原生遥控弹时保留弹体跟随。

## 兼容方式与限制

Mod 使用原版临时跟随目标 RPC，为各队友端调整本机角色的镜头贡献，角色真实坐标和存活状态保持不变。

原版 `CanLookForReposition()` 在存在临时跟随目标时会暂停寻找屏幕下方的自动回位位置，因此特殊玩法中的镜头行为仍需单独验证。

用户已实测一端开启、另一端关闭时各自画面正常；完全未加载 TestMod、特殊关卡和原生技能等场景未单独验收。详见[镜头问题记录](../issues/ISSUES-2026-11-10-TestMod镜头跟随本地玩家.md)。

## API

通用前提见[运行时 API](DEVELOPMENT.md#运行时-api)。

```csharp
TestMod.Plugin.SetFocusedCameraEnabled(true)
TestMod.Plugin.SetCameraFollowPlayer(1) // 离线选择 P2，范围 0～3
TestMod.Plugin.IsFocusedCameraEnabled
TestMod.Plugin.SetFocusedCameraEnabled(false)

TestMod.Plugin.SetScreenShakeAmount(0f) // 0～1；只保存强度，不自动开启接管
TestMod.Plugin.SetScreenShakeControlEnabled(true)
TestMod.Plugin.IsScreenShakeControlEnabled
TestMod.Plugin.ScreenShakeAmount
TestMod.Plugin.SetScreenShakeControlEnabled(false)
```
