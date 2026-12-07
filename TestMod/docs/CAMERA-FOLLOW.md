# 镜头跟随

入口：Test Mod →“镜头跟随”→“启用角色跟随”，默认关闭。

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
```
