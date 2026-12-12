# Enemy AI Enhancement

> [English](README.en.md)

Broforce 敌人 AI 增强插件，版本 **0.23.2**。改善目标记忆、追击、攻击位置和威胁应对，并按敌人分别保存设置。恐怖直升机能在移动中完成原生机枪连射；Boss 血条可在本端单独配置。

## 安装

需要 Steam 版 Broforce 和 Unity Mod Manager（UMM）。在 r2modman 的 Broforce 配置中安装 UMM，通过 **Settings → Profile → Import local mod** 导入本 ZIP，然后使用 **Start modded** 启动。

手动安装时先退出游戏，再将 ZIP 中的 UMM/Mods/EnemyAIEnhancement 整个目录复制到当前配置的 UMM/Mods/ 目录。确保 DLL 与 Info.json 保持在同一目录。

## 更新与设置

更新时保留已有的 Settings.xml。从旧名称 EnemyAIMultiplayer 升级时，移除旧 DLL，并只启用一份 Id 为 EnemyAIEnhancement 的插件。

UMM 面板可逐个设置敌人，也可按分类批量调整适用数值；各敌人的开关仍然独立。Boss HUD 只影响本端显示。联机各端应安装相同版本并使用一致的 AI 设置。

## 范围

已检查的66项敌人菜单中，59项有 AI 增强、3项只有血量倍数、4项保留原生或外部控制。该数量代表实现范围，不代表每个项目都完成了所有地图、攻击阶段和联机组合的验收。

完整的[中文项目说明](https://github.com/GJKen/Broforce-Mods/blob/main/EnemyAIEnhancement/README.md)、[英文项目说明](https://github.com/GJKen/Broforce-Mods/blob/main/EnemyAIEnhancement/README.en.md)及[验证边界](https://github.com/GJKen/Broforce-Mods/blob/main/EnemyAIEnhancement/docs/VALIDATION.md)可在线查看。部分 Workshop 地图效果还依赖不包含在本 ZIP 中的 CustomMapMultiplayer 修复。
