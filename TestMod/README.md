# Test Mod

Broforce 的测试辅助 UMM Mod，提供敌人清理、调速与逐帧查看、玩家作弊、显示调整和地图编辑器增强。

当前版本：**0.4.21**。

## 安装与开始使用

1. 安装 Unity Mod Manager，关闭 Broforce。
2. 解压 [TestMod.zip](Release/TestMod.zip)，将包内 `UMM/Mods/TestMod` 复制到当前游戏配置的 `UMM/Mods/` 下。
3. 启动游戏，在 UMM 中启用 Test Mod，按左侧分类调整功能。

自动清敌和顶部 FPS 默认开启，可在设置中关闭。其余默认设置与联机要求见各功能文档。完整安装步骤见[安装说明](Release/README.md)。

## 功能文档

| 功能 | 说明 |
| --- | --- |
| [敌人清理](docs/ENEMY-CLEANUP.md) | 自动／手动清除当前屏幕敌人、清理范围与 API。 |
| [调速与逐帧查看](docs/TIME-CONTROL.md) | 慢放、暂停、单帧／长按推进、快捷键与联机同步。 |
| [玩家作弊与复活](docs/PLAYER-CHEATS.md) | 按玩家设置无敌、无限技能和原地复活。 |
| Boss Rush | 从 Test Mod 设置页的 “Boss Rush” 分类，在离线主菜单启动内置 11 关演示战役。 |
| [镜头设置](docs/CAMERA-FOLLOW.md) | 持久接管画面震动强度、完全关闭震动、离线指定玩家与联机本机跟随。 |
| [帧率设置](docs/FRAME-RATE.md) | FPS 显示、快捷键、帧率上限与 VSync。 |
| [分辨率](docs/RESOLUTION.md) | 切换显示器支持的分辨率，保留窗口／全屏模式。 |
| [HUD 与头像提示](docs/HUD.md) | 各玩家 HUD 缩放、位置、排列和头像闲置闪烁。 |
| [编辑器剪贴板](docs/EDITOR-CLIPBOARD.md) | 多区域选取、复制／剪切／粘贴、收藏、历史与撤销。 |
| [语言与编辑器汉化](docs/LANGUAGE.md) | 中英文切换、中文搜索及翻译范围。 |
| [编辑器悬浮预览](docs/EDITOR-PREVIEWS.md) | 地形、物件和变体的静态预览。 |
| [实战地图对象名称](docs/MAP-OBJECT-NAMES.md) | 显示屏幕内地图物件的名称、变体及标签。 |
| [自动启用 smokinggun](docs/EDITOR-SMOKINGGUN.md) | 静默开放原版隐藏编辑器功能。 |

## 开发与问题记录

- [开发、构建与运行时调用](docs/DEVELOPMENT.md)：构建、打包、部署及 MCP 调用前提，各功能 API 见对应指南。
- [问题记录索引](issues/README.md)：已知问题、修复及验证范围，包括[通关后主菜单卡顿](issues/ISSUES-2026-12-08-通关后主菜单重复搜索导致卡顿.md)。
