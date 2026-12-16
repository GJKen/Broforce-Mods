# Test Mod 安装说明

当前版本：**0.4.21**。需要先安装 Unity Mod Manager。

## 安装或更新

1. 关闭 Broforce。
2. 解压安装包，将 `UMM/Mods/TestMod` 文件夹复制到当前游戏配置的 `UMM/Mods/` 下，更新时覆盖原文件。
3. 启动游戏，在 UMM 面板中启用 Test Mod。

安装后的目录应为：

```text
UMM/
└─ Mods/
   └─ TestMod/
      ├─ TestMod.dll
      └─ Info.json
```

不要与旧的 ScreenEnemyKiller 同时使用。`bin/`、`obj/` 不是安装目录，安装包不包含游戏或依赖程序集。

## 使用说明

在 Test Mod 设置中打开 “Boss Rush” 分类，可从离线主菜单启动内置的 11 关 `BossRushCampaign`。

1 倍速播放保留 Time Bro 等原版慢动作效果；主动设置其它倍率、暂停或逐帧查看时仍由 Test Mod 控制时间。

自动清敌和顶部 FPS 默认开启，可在 Test Mod 的“敌人清理”和“帧率设置”中关闭。功能设置按分类显示，详细操作、默认值、联机要求和 API 见仓库的[功能导航](https://github.com/GJKen/Broforce-Mods/blob/main/TestMod/README.md#功能文档)。

本版已修复 TestMod 的主菜单重复查询开销。同场测试发现的第三方 Mod 开销及反馈链接见[主菜单卡顿记录](https://github.com/GJKen/Broforce-Mods/blob/main/TestMod/issues/ISSUES-2026-12-08-通关后主菜单重复搜索导致卡顿.md)。

“镜头设置”新增画面震动接管（默认关闭）：开启后可保存 0～100% 强度，0% 完全关闭关卡镜头震动，原生设置自行恢复也不会覆盖 Mod 选择。关闭接管恢复原生行为。详见[镜头设置](https://github.com/GJKen/Broforce-Mods/blob/main/TestMod/docs/CAMERA-FOLLOW.md)。
